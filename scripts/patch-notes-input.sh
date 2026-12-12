#!/usr/bin/env bash
# Collects the raw material for a build's patch notes: everything merged since the previous
# build-* release. Feature PRs merge into main, and main is released into production in one
# release PR, so this lists every PR merged in that range, except the release PRs themselves. Writes Markdown to stdout. Used by .github/workflows/deploy.yml; Claude turns
# this into readable patch notes, and if that step fails this output is published as-is.
#
# Usage: scripts/patch-notes-input.sh <new-tag>      (needs full git history + tags, and gh auth)
set -euo pipefail
NEW_TAG="${1:?usage: patch-notes-input.sh <new-tag>}"

PREV_TAG=$(git tag -l 'build-*' --sort=-v:refname | grep -vx "$NEW_TAG" | head -n 1 || true)
if [[ -n "$PREV_TAG" ]]; then
  RANGE="$PREV_TAG..HEAD"
  SINCE="since $PREV_TAG"
else
  RANGE="HEAD"
  SINCE="since the start of the project"
fi

echo "# Raw changes for $NEW_TAG ($SINCE)"
echo
echo "Commit range: \`$RANGE\` (head $(git rev-parse HEAD))"
echo

# --- Merged pull requests ---------------------------------------------------------------
# Merge commits say "Merge pull request #N"; squash merges end in "(#N)". All commits in the range,
# not only production's first parents, so the PRs merged into main are included.
mapfile -t PRS < <(git log "$RANGE" --format=%s \
  | grep -oE '^Merge pull request #[0-9]+|\(#[0-9]+\)$' | grep -oE '[0-9]+' | sort -n -u)

RELEASE_PRS=()
echo "## Merged pull requests"
echo
if [[ ${#PRS[@]} -eq 0 ]]; then
  echo "_None (direct commits only)._"
  echo
fi
for n in "${PRS[@]}"; do
  pr=$(gh pr view "$n" --json number,title,body,headRefName,author,url,labels 2>/dev/null) || continue
  title=$(jq -r .title <<<"$pr")
  branch=$(jq -r .headRefName <<<"$pr")
  if [[ "$branch" == main ]]; then
    RELEASE_PRS+=("#$n")              # a main -> production release PR: a wrapper, not a change
    continue
  fi
  url=$(jq -r .url <<<"$pr")
  body=$(jq -r '.body // ""' <<<"$pr")
  issue=$(grep -oiE '(closes|fixes|resolves) #[0-9]+' <<<"$body" | head -n 1 | grep -oE '[0-9]+' || true)
  echo "### PR #$n: $title"
  echo
  echo "- Link: $url"
  echo "- Branch: \`$branch\`$([[ $branch == agent/* ]] && echo ' (built by the AI pipeline)')"
  # product = a change to the game; pipeline = a change to how it's built (not player-facing).
  area=$(jq -r '[.labels[].name | select(. == "product" or . == "pipeline")][0] // empty' <<<"$pr")
  [[ -z "$area" ]] && area=$([[ $branch == agent/* ]] && echo product || echo pipeline)
  echo "- Area: $area$([[ $area == pipeline ]] && echo ' (how the game is built, not a game change)')"
  if [[ -n "$issue" ]]; then
    echo "- Closes issue #$issue: $(gh issue view "$issue" --json title -q .title 2>/dev/null || echo '?')"
    gh issue view "$issue" --json labels -q '[.labels[].name] | any(. == "bug")' 2>/dev/null | grep -q true \
      && echo "- Type: bug fix (goes under Improvements and fixes)"
    gh issue view "$issue" --json labels -q '[.labels[].name] | any(. == "improvement")' 2>/dev/null | grep -q true \
      && echo "- Type: improvement to an existing feature (goes under Improvements and fixes)"
  fi
  echo
  # The PR body: for agent PRs this is Claude's review summary (Overview, What changed, ...).
  # Capped so one huge PR can't crowd out the rest.
  printf '%s\n' "$body" | head -c 6000
  echo
  echo
done

[[ ${#RELEASE_PRS[@]} -gt 0 ]] && { echo "Released through ${RELEASE_PRS[*]} (main -> production)."; echo; }

# --- Code added --------------------------------------------------------------------------
echo "## C# files added"
echo
added=$(git diff --diff-filter=A --name-only "${PREV_TAG:-$(git hash-object -t tree /dev/null)}" HEAD -- 'Assets/**/*.cs' 2>/dev/null || true)
if [[ -n "$added" ]]; then
  while read -r f; do
    types=$(grep -hoE '^\s*(public|internal)\s+(static\s+|sealed\s+|abstract\s+|partial\s+)*(class|struct|interface|enum|record)\s+[A-Za-z_][A-Za-z0-9_]*' "$f" 2>/dev/null \
      | awk '{print $NF}' | paste -sd, - || true)
    echo "- \`$f\`${types:+ (defines: $types)}"
  done <<<"$added"
else
  echo "_None._"
fi
echo

echo "## C# files changed or removed"
echo
changed=$(git diff --diff-filter=MDR --name-status "${PREV_TAG:-$(git hash-object -t tree /dev/null)}" HEAD -- 'Assets/**/*.cs' 2>/dev/null || true)
[[ -n "$changed" ]] && sed -E 's/^([A-Z])[0-9]*\t/- \1 /' <<<"$changed" || echo "_None._"
echo

# --- Packages (software added to the build) ---------------------------------------------
echo "## Unity packages (Packages/manifest.json)"
echo
old_manifest=$( [[ -n "$PREV_TAG" ]] && git show "$PREV_TAG:Packages/manifest.json" 2>/dev/null || echo '{"dependencies":{}}')
new_manifest=$(cat Packages/manifest.json)
jq -rn --argjson a "$old_manifest" --argjson b "$new_manifest" '
  ($a.dependencies) as $o | ($b.dependencies) as $n |
  ([$n|keys[]|select($o[.]==null)|"- Added: `\(.)` \($n[.])"] +
   [$n|keys[]|select($o[.]!=null and $o[.]!=$n[.])|"- Updated: `\(.)` \($o[.]) -> \($n[.])"] +
   [$o|keys[]|select($n[.]==null)|"- Removed: `\(.)` \($o[.])"]) as $lines |
  if ($lines|length)==0 then "_No package changes._" else $lines[] end'
echo

# --- Other notable changes ---------------------------------------------------------------
echo "## Other files changed (outside Assets/*.cs)"
echo
git diff --stat=100 "${PREV_TAG:-$(git hash-object -t tree /dev/null)}" HEAD -- . ':(exclude)Assets/**/*.cs' ':(exclude)*.meta' 2>/dev/null | tail -n 25 || true
