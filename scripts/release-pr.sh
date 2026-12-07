#!/usr/bin/env bash
# Opens the release PR: main -> production. Merging it builds the game, deploys it to
# game.amrap.tech and publishes release build-N, with patch notes for every PR listed here.
#
# Usage, from the project folder:  bash scripts/release-pr.sh        (needs gh auth)
#        DRY_RUN=1 bash scripts/release-pr.sh                       print the PR text only
#
# Run on the laptop with your own gh login: GitHub Actions in this repo may not open PRs.
# Merge the PR with "Create a merge commit" (the only method production allows).
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"
git fetch -q origin main production --tags

if [[ -z "$(git log --oneline origin/production..origin/main)" ]]; then
  echo "production already has everything on main: nothing to release."
  exit 0
fi
existing=$(gh pr list --base production --head main --state open --json url -q '.[0].url')
if [[ -n "$existing" && -z "${DRY_RUN:-}" ]]; then
  echo "A release PR is already open: $existing"
  exit 0
fi

last=$(git tag -l 'build-*' --sort=-v:refname | head -n 1)
mapfile -t prs < <(git log origin/production..origin/main --format=%s \
  | grep -oE '^Merge pull request #[0-9]+|\(#[0-9]+\)$' | grep -oE '[0-9]+' | sort -n -u)

body=$(mktemp)
{
  echo "Releases everything merged into \`main\` since ${last:-the start} to \`production\`."
  echo "Merging this PR builds the game, deploys it to https://game.amrap.tech and publishes the"
  echo "next release with patch notes. **Merge with \"Create a merge commit\".**"
  echo
  echo "## Included (${#prs[@]} PRs)"
  echo
  echo "| PR | Area | Title |"
  echo "|---|---|---|"
  for n in "${prs[@]}"; do
    gh pr view "$n" --json number,title,labels,headRefName \
      -q '"| #\(.number) | \([.labels[].name | select(. == "product" or . == "pipeline")][0] // "?")\(if ([.labels[].name] | index("bug")) then ", bug" else "" end) | \(.title) |"' 2>/dev/null \
      || echo "| #$n | ? | (not found) |"
  done
  echo
  echo "Playtest \`main\` in Unity before merging: this is what players get."
} > "$body"

title="Release: $(date +%Y-%m-%d) (${#prs[@]} PRs)"
if [[ -n "${DRY_RUN:-}" ]]; then
  echo "$title"; echo; cat "$body"
else
  gh pr create --base production --head main --title "$title" --body-file "$body"
fi
rm -f "$body"
