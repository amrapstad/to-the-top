#!/usr/bin/env bash
# What a release contains: every PR merged into main that production doesn't have yet.
# Used by .github/workflows/release-pr.yml to fill in the release PR (main -> production), and
# handy on the laptop to preview the next release.
#
# Usage:  bash scripts/release-summary.sh            preview: title, then the PR description
#         bash scripts/release-summary.sh --title    only the title
#         bash scripts/release-summary.sh --body     only the description
#         ... [BASE] [HEAD]                          refs to compare (default origin/production origin/main)
# Needs git history with tags and gh auth. Run `git fetch origin --tags` first for an up-to-date preview.
set -euo pipefail
mode=both
case "${1:-}" in --title|--body) mode="${1#--}"; shift ;; esac
base="${1:-origin/production}"
head="${2:-origin/main}"

mapfile -t prs < <(git log "$base..$head" --format=%s \
  | grep -oE '^Merge pull request #[0-9]+|\(#[0-9]+\)$' | grep -oE '[0-9]+' | sort -n -u || true)
last=$(git tag -l 'build-*' --sort=-v:refname | head -n 1)
title="Release: $(date -u +%Y-%m-%d) (${#prs[@]} PR$([[ ${#prs[@]} -eq 1 ]] || echo s))"

body() {
  echo "Releases everything merged into \`main\` since ${last:-the start} to \`production\`. Merging this"
  echo "PR builds the game, deploys it to https://game.amrap.tech and publishes the next release with"
  echo "patch notes for these PRs. **Merge with \"Create a merge commit\"** (the only method \`production\` allows)."
  echo
  if [[ ${#prs[@]} -eq 0 ]]; then
    echo "_No merged PRs found between \`production\` and \`main\` (direct commits only)._"
  else
    echo "## Included (${#prs[@]} PRs)"
    echo
    echo "| PR | Area | Title |"
    echo "|---|---|---|"
    for n in "${prs[@]}"; do
      gh pr view "$n" --json number,title,labels,headRefName \
        -q 'select(.headRefName != "main") | "| #\(.number) | \([.labels[].name | select(. == "product" or . == "pipeline")][0] // "?")\(if ([.labels[].name] | index("bug")) then ", bug" elif ([.labels[].name] | index("improvement")) then ", improvement" else "" end) | \(.title) |"' \
        2>/dev/null || echo "| #$n | ? | (not found) |"
    done
  fi
  echo
  echo "Playtest \`main\` in Unity before merging: this is what players get. This list updates by itself"
  echo "when more PRs are merged into \`main\` while this PR is open."
}

case "$mode" in
  title) echo "$title" ;;
  body)  body ;;
  both)  echo "$title"; echo; body ;;
esac
