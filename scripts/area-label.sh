#!/usr/bin/env bash
# Gives an issue or PR its area label: `product` (the game) or `pipeline` (how it's built).
# Usage: scripts/area-label.sh issue|pr NUMBER        (needs gh auth; used by area-label.yml)
#        DRY_RUN=1 scripts/area-label.sh ...           print the area without labeling
#
# Rules, first match wins (a label set by hand always wins):
#   PR from agent/issue-N         -> product   (the AI pipeline implementing a game issue)
#   PR from pipeline/...          -> pipeline
#   PR touching game files        -> product   (Assets/ except Editor tools, .meta/.asmdef and kit tests;
#                                                 a package added in Packages/manifest.json; or the game's
#                                                 look: art-src/ — palette, generated art and its scripts)
#   any other PR                  -> pipeline  (.github/, scripts/, art-src/README.md, README, Editor kits,
#                                                 ProjectSettings for builds, ...)
#   issue titled "Pipeline: ..."  -> pipeline
#   issue that is part of an epic -> the epic's area
#   any other issue               -> product   (the Idea form adds it itself)
set -euo pipefail
kind="${1:?issue|pr}"; n="${2:?number}"

has_area() { gh "$kind" view "$n" --json labels --jq '[.labels[].name] | any(. == "product" or . == "pipeline")'; }
[[ -z "${DRY_RUN:-}" && "$(has_area)" == true ]] && { echo "#$n already has an area label"; exit 0; }

if [[ "$kind" == pr ]]; then
  branch=$(gh pr view "$n" --json headRefName -q .headRefName)
  if [[ "$branch" == main ]]; then
    echo "#$n is a release PR (main -> production): no area label"; exit 0
  elif [[ "$branch" == agent/* ]]; then
    area=product
  elif [[ "$branch" == pipeline/* ]]; then
    area=pipeline
  else
    game=$(gh pr view "$n" --json files --jq '.files[].path' \
      | grep -E '^(Assets/|Packages/manifest\.json|art-src/)' \
      | grep -vE '^Assets/Editor/|^Assets/Editor\.meta$|^art-src/README\.md$|\.(meta|asmdef)$|^Assets/Tests/EditMode/[A-Za-z]*BuilderKit' || true)
    area=$([[ -n "$game" ]] && echo product || echo pipeline)
  fi
else
  title=$(gh issue view "$n" --json title -q .title)
  body=$(gh issue view "$n" --json body -q '.body // ""')
  epic=$(grep -oE '<!--[[:space:]]*epic:[[:space:]]*[0-9]+' <<<"$body" | grep -oE '[0-9]+$' | head -n 1 || true)
  if [[ "$title" =~ ^[Pp]ipeline: ]]; then
    area=pipeline
  elif [[ -n "$epic" ]] && gh issue view "$epic" --json labels --jq '[.labels[].name] | any(. == "pipeline")' | grep -q true; then
    area=pipeline
  else
    area=product
  fi
fi
[[ -z "${DRY_RUN:-}" ]] && gh "$kind" edit "$n" --add-label "$area" >/dev/null
echo "#$n -> $area"
