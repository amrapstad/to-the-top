#!/usr/bin/env bash
# Posts the spec Claude wrote (spec.md) on the issue, ending with "Your turn": the options the
# owner has next, chosen for the kind of spec (new feature, improvement, generated art, split proposal, bug fix,
# part of a split idea, updated epic). Used by .github/workflows/refine.yml.
# Usage: scripts/post-spec.sh ISSUE [spec.md]          (needs gh auth)
#        DRY_RUN=1 scripts/post-spec.sh ISSUE          print the comment instead of posting it
set -euo pipefail
issue="${1:?issue number}"
spec="${2:-spec.md}"
[[ -s "$spec" ]] || { echo "::error::Claude did not write $spec, so there is no spec to post."; exit 1; }

info=$(gh issue view "$issue" --json labels,body)
labels=" $(jq -r '[.labels[].name] | join(" ")' <<<"$info") "
epic=$(jq -r '.body // ""' <<<"$info" | grep -oE '<!--[[:space:]]*epic:[[:space:]]*[0-9]+' | grep -oE '[0-9]+$' | head -n 1 || true)
has() { grep -q -- "$1" "$spec"; }

footer() {
  echo
  echo "---"
  echo "### Your turn"
  echo
  if [[ "$labels" == *" epic "* ]]; then
    # Already split: the updated spec still shows the split table, but there is nothing to /split.
    echo "This epic is already split, so this updated spec needs no approval."
    echo
    echo "- **Nothing to do:** parts that haven't got their spec yet follow these Shared contracts; merged parts keep their code."
    echo "- **Change it again:** comment what to change, then \`/refine\`."
  elif has '<!-- split-proposal -->'; then
    echo "This is too big for one PR, so it's proposed as separate parts."
    echo
    echo "- **Create the parts:** comment \`/split\`. Parts without a dependency get their spec right away."
    echo "- **Change the parts or the Shared contracts:** comment what to change (\"merge 3 into 2\", \"call it HitPoints\"), then \`/refine\`."
    echo "- **Keep it as one issue:** comment \"don't split\", then \`/refine\`."
    echo "- **Drop it:** close the issue as *not planned*."
  elif [[ "$labels" == *" bug "* ]]; then
    echo "- **Approve the fix:** add the label \`approved\`. Claude plans it (regression test plus fix) and the laptop builds it."
    echo "- **Wrong cause, or more to tell:** comment what you know (\"it only happens after signing out\"), then \`/refine\`."
    echo "- **Not a bug after all:** close the issue as *not planned*."
  else
    if has '<!-- generate-art -->'; then
      echo "- **Approve:** add the label \`approved\`. Claude first draws the art in **Art to generate** and posts it for your review (\`/art-retry\` or \`art-approved\`); planning starts after you approve the art."
    else
      echo "- **Approve:** add the label \`approved\`. Claude plans the subtasks and the laptop builds it; you review the PR."
    fi
    if [[ "$labels" == *" improvement "* ]]; then
      echo "- **Change something:** check the **Now / after** values, then comment what to change (\"3.5 units, not 3\", \"keep the old sound\") and \`/refine\` for a new version."
    else
      echo "- **Change something:** comment what to change, then \`/refine\` for a new version. That includes a Visuals row (\"make the coin drawn art\", \"use a placeholder for the splat\")."
    fi
    if [[ -z "$epic" ]]; then
      echo "- **Too big for one PR?** comment \"split this\", then \`/refine\`."
    fi
    echo "- **Drop it:** close the issue as *not planned*."
    if [[ -n "$epic" ]]; then
      echo
      echo "This is one part of #$epic. Parts that depend on it get their spec once this one is merged."
    fi
  fi
}

comment=$(mktemp)
{ cat "$spec"; footer; } > "$comment"
if [[ -n "${DRY_RUN:-}" ]]; then
  cat "$comment"
else
  gh issue comment "$issue" --body-file "$comment"
fi
rm -f "$comment"
