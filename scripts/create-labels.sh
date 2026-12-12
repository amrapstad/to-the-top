#!/usr/bin/env bash
# Creates the pipeline labels. Run once from inside the repo: bash scripts/create-labels.sh
set -euo pipefail
gh label create product        --color "1d9a6c" --description "The game: features and fixes players see" --force
gh label create pipeline       --color "57606a" --description "How the game is built: AI pipeline, workflows, deploy, tooling (not the game)" --force
gh label create bug            --color "d73a4a" --description "A fix for a feature that doesn't work as it should (Bug report form)" --force
gh label create improvement    --color "a2eeef" --description "A change to a feature that works but should be better (Improvement form)" --force
gh label create idea           --color "c5def5" --description "Rough idea, Claude will write a spec" --force
gh label create refining       --color "fbca04" --description "Claude is writing the spec" --force
gh label create needs-approval --color "d93f0b" --description "Spec ready: your turn" --force
gh label create needs-split    --color "d93f0b" --description "Too big for one PR: review the proposed split, then /split" --force
gh label create epic           --color "3e4b9e" --description "Split into parts; closes when all parts are done" --force
gh label create blocked        --color "bfdadc" --description "A part waiting for another part to be merged" --force
gh label create approved       --color "0e8a16" --description "You approved the spec" --force
gh label create art-generating --color "fbca04" --description "Claude is generating the art" --force
gh label create art-review     --color "d93f0b" --description "Generated art ready: your turn" --force
gh label create art-approved   --color "0e8a16" --description "You approved the generated art" --force
gh label create planning       --color "fbca04" --description "Claude is planning subtasks" --force
gh label create backlog        --color "5319e7" --description "Planned, waiting for the laptop" --force
gh label create in-progress    --color "1d76db" --description "Local agent is implementing" --force
gh label create in-review      --color "d93f0b" --description "PR ready: your turn" --force
gh label create needs-human    --color "b60205" --description "Pipeline got stuck: your turn" --force
