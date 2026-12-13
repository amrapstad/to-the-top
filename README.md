# To the top

A 2D game made in Unity 6, built with an AI-assisted pipeline: you describe features as GitHub
issues, AI agents write the spec, plan and code, and PRs merge into `main`. When you decide to
release, one release PR from `main` to `production` builds the game, deploys it and writes the
release notes for everything in it.

**Play it:** <https://game.amrap.tech> &nbsp;·&nbsp; **Builds and patch notes:** [Releases](../../releases)

---

## Contents

1. [The big picture](#the-big-picture)
2. [Repository layout](#repository-layout)
3. [AI development workflow](#ai-development-workflow)
4. [Deployment workflow](#deployment-workflow)
5. [How to use it](#how-to-use-it)
6. [Configuration and secrets](#configuration-and-secrets)
7. [Troubleshooting](#troubleshooting)
8. [Maintenance](#maintenance)

---

## The big picture

Three places do the work, and you approve twice per feature: once for the **spec**, once for the
**merge** into `main`. Releasing to players is a separate, third decision: the **release PR** from
`main` to `production` (see [Branches and releases](#branches-and-releases)).
When an idea asks for generated art, there is a third approval in between: the **art**.
An idea too big for one PR is first **split** into parts (you approve the split), and each part
then goes through this flow on its own.

```mermaid
flowchart LR
    subgraph You
        A[Write an Idea issue]
        D[Approve the spec]
        R[Review the art]
        H[Playtest and merge]
    end
    subgraph GH["GitHub Actions (Claude)"]
        B[Write the spec]
        AR[Generate art]
        E[Plan subtasks]
        G[Write PR summary]
        J[Build WebGL + patch notes]
    end
    subgraph Laptop["Your laptop (local model)"]
        F[Implement subtasks<br/>Unity tests each one]
    end
    subgraph VPS["VPS (game.amrap.tech)"]
        K[Serve the new build]
    end
    A --> B --> D --> E --> F --> G --> H --> J --> K
    B -. "Size L: /split into parts" .-> B
    D -. "Visuals: Generate art" .-> AR --> R --> E
    R -. "/art-retry" .-> AR
```

| Part | Runs on | Does |
|---|---|---|
| **You** | GitHub, Unity | Write ideas, approve specs, playtest, merge |
| **Claude (Sonnet)** | GitHub Actions | Specs, plans, PR summaries, patch notes |
| **Claude (Opus)** | GitHub Actions | Generated pixel art, only for ideas that ask for it (the art stage) |
| **Local model** (Qwen via OpenHands) | Your laptop, in Docker | Writes the code, one small subtask at a time |
| **Claude Code fallback** | Your laptop | Takes over a subtask the local model fails twice |
| **Unity** | Your laptop | Compiles and runs EditMode tests after every subtask |
| **GameCI** | GitHub Actions | Builds the WebGL version of the game on every release (merge into `production`) |
| **Caddy + deploy listener** | Hostinger VPS | Serves the game over HTTPS and swaps in new builds |

Claude's work on GitHub counts against your Claude Pro limits. The local model does the long,
token-heavy coding, which is what saves that quota. Building and deploying use no Claude quota,
apart from the short patch notes step.

---

## Repository layout

```
Assets/
  Scripts/Core/        plain C# game logic, no MonoBehaviour      (assembly Game.Core)
  Scripts/Services/    Unity Gaming Services wrappers             (assembly Game.Services)
  Scripts/Unity/       thin MonoBehaviours wiring Core to scenes  (assembly Game.Unity)
  Tests/EditMode/      NUnit tests for Core                       (assembly Game.Tests.EditMode)
  Editor/              Editor-only tools, never in builds         (assembly Game.EditorTools)
    SceneBuilding/     SceneBuilderKit: helpers every scene builder uses
    SceneBuilders/     builder scripts that create new scenes (see Builder subtasks)
    AssetBuilding/     AnimationBuilderKit: Aseprite import, Animator Controllers, prefabs, effects,
                       still images and placeholders
    AssetBuilders/     builder scripts that create animated prefabs and effects
  Art/<Category>/      art as .aseprite files (one tag per animation): drawn by you or generated
  Art/Placeholders/    white square and circle sprites that stand in for art that doesn't exist yet
  Scenes/ Prefabs/ Animation/  yours, edited in the Unity Editor; new ones can come from a builder
.agent/
  notes/               per-issue implementation notes written by the agents
  unity-guides/        Unity's official guidance the agents read (UGS, 2D physics, UI)
  guides/              the game's own guidelines: layering.md (depth stack, tiers, grounding, sizes,
                       lighting) and particles.md (effects: crisp pixels, colour, budgets, presets)
.github/
  ISSUE_TEMPLATE/idea.yml   the "Idea" issue form (game features: label `product`)
  ISSUE_TEMPLATE/bug.yml    the "Bug report" form (labels `bug` + `product`: a fix spec, test first)
  ISSUE_TEMPLATE/improvement.yml  the "Improvement" form (labels `improvement` + `product`: a change spec)
  ISSUE_TEMPLATE/pipeline.yml  the "Pipeline change" form (label `pipeline`, not processed by the AI)
  workflows/                refine, epic (split), art, plan, pr-summary, area-label, claude (@claude),
                            release-pr (fills in main -> production PRs), deploy (on production)
scripts/
  create-labels.sh          creates the pipeline labels (run once)
  patch-notes-input.sh      collects changes since the last build for the patch notes
  release-summary.sh        what the next release contains (fills in the release PR; local preview)
  post-spec.sh              posts a spec with the "Your turn" options for its kind
  art-info.py               reads .aseprite art attached to issues or generated on a branch (size, tags)
  epic.py                   splits a big idea into part issues, unblocks parts, closes finished epics
  area-label.sh             labels an issue or PR `product` or `pipeline` (rules inside)
  pixelart.py               pixel-art library for generated art: drawing, .aseprite writer, previews
art-src/
  style.json                palette and style rules every generated asset follows (edit freely)
  generators/<Name>.py      the script that draws each generated asset; rerun it to rebuild the art
  issue-N.json              which assets an issue generated (art branches only, and copied to main)
ugs/high_scores.lb          the leaderboard's configuration (Unity Gaming Services)
CLAUDE.md                   rules every AI agent reads on every run
```

Files that live **outside** this repo, on the developer laptop:

| Path | What |
|---|---|
| `~/agent-kit/` | The pipeline kit: orchestrator, worker container, VPS deploy files |
| `~/agent-work/to-the-top/` | The agent's own clone of this repo. **Never open it in the Unity Editor.** |
| `~/.config/agent-kit/env` | Orchestrator settings and its GitHub token (private, `chmod 600`) |
| `~/.config/systemd/user/agent-orchestrator.*` | The 10-minute timer that runs the orchestrator |

---

## AI development workflow

### Issue lifecycle

Every feature is a GitHub issue that moves through **labels**. The label always tells you whose
turn it is.

```mermaid
stateDiagram-v2
    [*] --> idea: You open an Idea issue
    idea --> refining: refine.yml starts
    refining --> needs_approval: Claude posts the spec
    refining --> needs_split: Spec is Size L and proposes parts
    needs_split --> refining: You comment changes, then /refine
    needs_split --> epic: You comment /split (part issues are created)
    epic --> [*]: Closes by itself when every part is done
    needs_approval --> refining: You comment changes, then /refine
    needs_approval --> approved: You add the label
    approved --> planning: plan.yml starts (no art to generate)
    approved --> art_generating: art.yml starts (spec has Art to generate)
    art_generating --> art_review: Claude posts the art
    art_review --> art_generating: You comment /art-retry
    art_review --> art_approved: You add the label
    art_approved --> planning: plan.yml starts
    planning --> backlog: Claude posts the plan
    backlog --> in_progress: Laptop picks it up
    in_progress --> in_review: All subtasks pass, PR opens
    in_progress --> needs_human: A subtask still fails
    needs_human --> backlog: You fix it and re-queue
    in_review --> [*]: You merge into main (issue closes; players get it with the next release)
```

| Label | Meaning | Whose turn |
|---|---|---|
| `bug` | Type, not status: a fix for a feature that doesn't work as it should (Bug report form). Stays after closing | n/a |
| `improvement` | Type, not status: a change to a feature that works but should be better (Improvement form). Stays after closing | n/a |
| `product` / `pipeline` | Area, not status: the game, or how it's built (see [Product vs pipeline work](#product-vs-pipeline-work)). Stays after closing | n/a |
| `idea` | Rough idea, waiting for a spec | Claude |
| `refining` | Claude is writing the spec | Claude |
| `needs-approval` | Spec is ready | **You** |
| `needs-split` | Too big for one PR: the spec proposes parts | **You** |
| `epic` | Split into part issues; closes by itself when they're all done | nobody (the parts move) |
| `blocked` | A part waiting for another part to be merged; it gets its spec then | the other part |
| `approved` | You approved the spec | Claude |
| `art-generating` | Claude is drawing the spec's art (only when the spec has **Art to generate**) | Claude |
| `art-review` | Generated art is ready | **You** |
| `art-approved` | You approved the art | Claude |
| `planning` | Claude is splitting the work into subtasks | Claude |
| `backlog` | Planned, waiting for the laptop | Laptop |
| `in-progress` | The local model is implementing it | Laptop |
| `in-review` | PR is open with a summary | **You** |
| `needs-human` | The pipeline got stuck; a "Needs you" comment says why and what to do | **You** |

**Closed issues carry no status label.** When an issue closes (merging its PR closes it, through
the PR's `Closes #N`), `epic.yml` removes its status labels (`in-review`, `needs-human`, `backlog`, ...).
As a safety net, when a PR from an `agent/issue-N` branch is merged and issue N is somehow still open
(the description lost its `Closes #N`), `epic.yml` closes it and does the same cleanup. GitHub's closed icon already
says it's done, and a leftover `needs-human` on a closed issue would only confuse. `epic` stays, since
it says what kind of issue it was.

**Every `needs-human` comes with an explanation.** Whatever sets the label also posts a comment like:

```
### Needs you: subtask 5 (Add UgsAuthService) still fails
What happened: Subtask 5 failed after the local model and Claude Code. Earlier subtasks are
committed; the work so far is on branch agent/issue-15. Unity's errors: ...
What to do: Fix it on the branch yourself and open the PR, or change the plan (...), or remove
needs-human and add backlog to let the pipeline try again from scratch.
```

The reasons are: a subtask still fails, the run was interrupted (crash, reboot, sleep), the local
agent couldn't start, the orchestrator hit an error, the art stage failed, or the spec run failed. If you ever see
`needs-human` without such a comment, that's a bug.

Only one issue is ever `in-progress`. While it is, you can keep writing and approving ideas; they
queue as `backlog` and run one at a time, oldest first. A part of a split idea is skipped while a
part it depends on isn't merged yet.

Each part of a split idea is an ordinary issue that goes through the same lifecycle: it starts at
`refining` (when it's created, or when it's unblocked) instead of `idea`.

### Stage by stage

**1. Spec (`refine.yml`, Claude on GitHub).** Starts when *you* add `idea` (the Idea form adds it
for you), or when you comment `/refine`. Claude reads `CLAUDE.md`, the issue and its comments,
looks at the relevant code, and posts a spec comment marked `<!-- refined-spec -->`: user story,
scope, testable acceptance criteria, a **Visuals** table, technical approach, manual Unity steps,
size, and open questions with suggested defaults. Your latest comments always override earlier text.

Every spec ends with **Your turn**: the options you have next, matched to the kind of spec. A
feature: approve, change (comment and `/refine`), ask for a split, or drop it. With generated art,
approving starts the art stage first. A split proposal: `/split`, change the parts, keep it as
one, or drop it. A bug fix: approve, correct the cause, or close it. An updated epic: nothing to
do. Claude only writes the spec; `scripts/post-spec.sh` adds these options and posts it.

The **Visuals** table has one row per visible element and says where its look comes from, so you
see every choice before approving (see [Choosing visuals](#choosing-visuals)):

| Source | Meaning |
|---|---|
| Built-in UI | Unity UI: Canvas, text, buttons, colored images |
| Built-in tools | Particles, lines, plain shapes and colors |
| Your art | An `.aseprite` file you attached or that is already in `Assets/Art` |
| Generate | Drawn by Claude in the art stage, reviewed by you before any code |
| Needs art | A tinted square or circle placeholder for now; the spec names the file to draw later |

When there are **Generate** rows, the spec also has an **Art to generate** section with one brief
per asset: file path, size in pixels, tags (name, frame count, loops or once) and the look.

**Size** decides what comes next. S or M (one PR of up to about 8 small subtasks) goes to
approval. **L** means too big for one PR: the spec then describes the whole feature at design
level and proposes a **split** into parts instead (see 1b). Comment "don't split" and `/refine` if
you want it as one issue anyway.

**1b. Split (`epic.yml` and `scripts/epic.py`, only for Size L).** The spec ends with two extra
sections, and the issue gets `needs-split`:

- **Shared contracts:** the names every part must agree on: Core classes with their public
  members and events, interfaces, layers, Animator parameters, scene names, folders.
- **Split:** 2–8 parts in build order, each one PR you can playtest, with what each depends on.

You comment `/split`. The workflow creates one issue per part, labels the parent `epic`, and starts
the spec of every part without a dependency. Parts that need another part's code get `blocked`.
When a part's PR is merged, its issue closes, and every part that was waiting only for it is
unblocked and gets its spec. The epic closes by itself once every part is done.

How the agents know the parts belong together: nothing is remembered between runs, so it's all
stored on GitHub and re-read every time.

| Where | What | Read by |
|---|---|---|
| Hidden markers at the top of each part's body: `<!-- epic: 20 -->`, `<!-- depends-on: 21 -->` | Which epic it belongs to, which parts must be merged first | All workflows and the orchestrator |
| The epic's spec comment | The overall design, the Shared contracts, the split | Spec and plan for every part |
| The epic's "Split into N parts" comment (`<!-- epic-children -->`) | Which issue each part became | Unblocking, closing the epic, status in later specs |
| GitHub sub-issues | The parent/child view and progress bar | You |
| `main` | The code of every merged part | Specs and plans of later parts |

A part's spec reads the epic's spec and contracts and the code already merged, so it's planned
against real code, not guesses. If the merged code differs from a contract (say `Health` became
`HitPoints`), the code wins, and the part's spec lists it under **Contract changes** so later parts
follow the real names. The local model only learns that its issue is part of a bigger feature: its
plan already contains the exact names, and the rest would only fill its small context window.

A **bug report** gets a **fix spec** instead (see [Reporting bugs](#reporting-bugs)): which earlier
issue built the broken feature, what it promised, the likely cause in the code, the smallest fix,
and a regression test that reproduces the bug.

**2. Approval (you).** Read the spec. Add the label `approved` to accept it, or comment what to
change and then comment `/refine` for a new version.

**2b. Art stage (`art.yml`, Claude on GitHub, only for specs with Art to generate).** Starts when
you add `approved` to such a spec; planning waits. See [Generated art](#generated-art-the-art-stage).

1. Claude (Opus) writes one Python generator script per asset with `scripts/pixelart.py`, which
   places every pixel and saves a tagged `.aseprite` file plus previews. Claude looks at each preview
   and improves the script, at least twice per asset.
2. A check reruns every generator and compares the files with the briefs: size, tag names, frame
   counts, loop settings, no empty animations, palette colors.
3. The art is committed to the branch `art/issue-N`, and Claude posts a review comment with an
   animated preview of every animation, all frames, and a note per asset. The issue becomes `art-review`.
4. You either comment `/art-retry <what to change>` for another round, or add `art-approved`.

**3. Plan (`plan.yml`, Claude on GitHub).** Starts when *you* add `approved` (or `art-approved`
after the art stage). Claude acts as the
architect for a much smaller local model and posts a plan comment marked `<!-- agent-plan -->`
with a JSON block of **subtasks**. Each subtask:

- touches 1 to 3 files (plus tests), in dependency order;
- names exact paths, class names, method signatures and data shapes;
- says which test must pass (`acceptance`);
- spells out the test cases to write, with exact inputs and expected values (`tests`). Claude
  works the expected values out from the spec, so the local model only has to turn them into
  NUnit code. Without them, the local model's most common failure was correct code with wrong
  expected values in its own tests;
- lists up to 3 files from `.agent/unity-guides/` and `.agent/guides/` to read first (`guides`).

New scenes, and prefabs made from Aseprite art (yours or generated) or from placeholders, become
**builder subtasks** (see below), following the spec's Visuals table. The plan's `art` list says
which attached or generated file goes where. Other Editor work (changing existing scenes and
prefabs, drawing "Needs art" files, polish) goes into `manual_steps` for you. The issue moves to `backlog`.

**4. Implementation (the orchestrator, your laptop).** A systemd timer runs
`~/agent-kit/orchestrator/orchestrator.py` every 10 minutes. A run is skipped (not failed) if
Docker Desktop or Ollama isn't running. When it finds work:

1. Labels the oldest `backlog` issue `in-progress` and reads its latest spec and plan. A part of a
   split idea is skipped while a part it depends on isn't merged, because the agent branches from
   `main` and would miss that code.
2. Resets the agent clone to a fresh `agent/issue-N` branch off `main`.
3. For each subtask, writes a task file (project rules + spec + the one subtask + its guides +
   its planned test cases + rules for the run) and runs the **local model** in a sandboxed Docker container that can only
   see the agent clone. Limit: 2 hours per attempt.
4. Runs Unity's EditMode tests in batch mode. On failure, the compiler errors and failing tests
   go back to the local model for **one more try**. The retry tells it to check each failing test
   against the spec first: fix the test if its expected value is wrong, fix the code if the code
   is wrong, and leave working code alone. Planned test cases always count as right.
5. Still failing? **Claude Code** takes over that subtask (file edits only, no shell), and Unity
   checks again.
6. Still failing? It pushes the work in progress, labels the issue `needs-human`, and posts a
   "Needs you" comment with Unity's errors and your options.
7. Otherwise it commits each subtask, pushes the branch, opens a PR with `Closes #N`, and labels
   the issue `in-review`.

The agents append their reasoning to `.agent/notes/issue-N.md`, which feeds the "Decisions and
why" part of the PR summary.

#### Builder subtasks (new scenes and animated assets, done by Claude Code)

`.unity`, `.prefab`, `.asset`, `.controller`, `.anim` and `.meta` files are only ever written by Unity, never typed out by
an AI: hand-written scene files break easily and silently. Instead, a **builder subtask** has the AI
write a small C# Editor script that tells Unity what to build, and Unity saves the files.

```mermaid
flowchart LR
    P["Plan: subtask with kind: builder"] --> C["Claude Code writes<br/>Assets/Editor/SceneBuilders/XBuilder.cs"]
    C --> T["Unity: compile + EditMode tests"]
    T --> B["Unity batch mode runs<br/>XBuilder.Build()"]
    B --> S["Unity saves Assets/Scenes/X.unity<br/>(+ .meta, Build Settings)"]
    S --> T2["Unity: tests again"] --> K["Commit"]
```

- Builder subtasks skip the local model and go **straight to Claude Code** (Editor scripting is
  harder and rarer than game code). Up to 2 attempts, each given the previous errors.
- The plan names `build_method` (e.g. `Game.EditorTools.SceneBuilders.MainMenuBuilder.Build`) and
  `outputs` (the scenes it must create). The orchestrator fails the subtask if Unity reports an error
  or an output is missing.
- Builders use `SceneBuilderKit`, which knows this project's quirks: Input System only (so the
  EventSystem gets `InputSystemUIInputModule`), no TextMeshPro resources (legacy uGUI `Text`), a 2D
  orthographic camera, a 1920x1080 scaling canvas, saved OnClick listeners and private
  `[SerializeField]` fields.
- **Builders only create scenes that don't exist yet.** Once a scene exists it's yours: polish its
  layout and art in the Editor, and no builder will overwrite it. To regenerate a scene from
  scratch, close the Editor, delete the scene, and run from the project folder:
  `Unity -batchmode -quit -projectPath . -executeMethod <build_method>`.

**Asset builders** work the same way for animated things: characters, enemies, pickups and
effects. The art comes from you or from the art stage; the builder does the Unity setup.

```mermaid
flowchart LR
    A["You: Assets/Art/Slime.aseprite<br/>tags idle, hop, hurt, die"] --> I["Unity's Aseprite importer<br/>one clip per tag"]
    I --> B["SlimeBuilder.Build()<br/>(written by Claude Code)"]
    B --> C["Assets/Animation/Slime.controller<br/>states, triggers, transitions"]
    B --> P["Assets/Prefabs/Enemies/Slime.prefab<br/>Visual + Animator + physics + scripts"]
    B --> E["Assets/Prefabs/Effects/*.prefab<br/>particle bursts"]
```

- Asset builders live in `Assets/Editor/AssetBuilders/` and use `AnimationBuilderKit`:
  - `ImportAseprite` sets this project's import settings: 16 pixels per unit, point filtering, no
    compression, all layers merged per frame, and the pivot at the bottom center so feet stay put.
  - `LoadClips` / `Clip` get the clips Unity made from the tags, named exactly like the tags. A tag
    set to repeat forever in Aseprite loops; a tag with a repeat count plays once.
  - `CreateControllerIfMissing` builds the Animator Controller from a list of states, parameters
    and transitions, and checks it first, so a misspelled state or parameter fails with a clear error.
  - `BuildPrefabIfMissing` + `AddVisual` put the art in the prefab as a nested `Visual` child with
    the Animator, so redrawing the art in Aseprite updates the prefab. `AddBody2D` adds a
    Rigidbody2D and a collider fitted to the sprite.
  - `BuildBurstEffectIfMissing` makes one-shot particle effects (dust, splats, sparks).
  - `ImportStaticSprite` imports a single image (logo, UI frame, background, prop) with the same
    settings and returns its sprite: `AddStaticVisual` puts it in a prefab, or a scene builder sets
    it on a UI `Image`.
  - `AddPlaceholderVisual` stands in for art that doesn't exist yet ("Needs art"): a tinted square or
    circle of a given size. Swap in the real art later by rebuilding the prefab with `AddVisual`.
- Game scripts play animations through Animator parameters (`SetTrigger("Hop")`), and the plan
  spells out the same names in the script subtask and the builder subtask.
- Like scenes, **controllers and prefabs are only created if they don't exist yet**. After that,
  tweak them in the Editor freely; new art frames reach them automatically through the import.

**5. PR summary (`pr-summary.yml`, Claude on GitHub).** Starts when a PR from an `agent/` branch in
this repo opens. Claude checks the diff against the spec and plan and rewrites the PR description:
overview, what changed per subtask, decisions and why, **how to playtest in Unity**, and things to
check, including anything Claude had to take over. For a part of a split idea, the overview starts
with "Part of #N" and which parts are done. For a bug fix it starts with "Fixes a bug in #N" and
adds a **Root cause** section.

**6. Review and merge (you).** Playtest, then merge, ask for a fix, or reject. See
[How to use it](#how-to-use-it).

### Rules the agents follow

- **`CLAUDE.md`**: folder map, coding rules (logic in Core with tests, thin MonoBehaviours, never
  hand-edit `.unity` / `.prefab` / `.asset` / `.controller` / `.anim` / `.meta`, UGS only for login, saves and scores, never
  store passwords), C# style, and a **Current state** section. Keep that section up to date: it's
  how every agent learns what the game already has.
- **`.agent/unity-guides/`**: Unity's official guidance, copied from Unity's agent plugin. The
  local model can't use plugins, so the planner names the guides each subtask needs and the
  orchestrator tells the model to read them first. See `.agent/unity-guides/README.md`.
- **`.agent/guides/`**: the game's own layering and particle guidelines, so new art, scene objects
  and effects line up with what's there. Specs name each element's sorting slot
  (`Game.Core.SortingOrders`), tier and `AtmosphereKit` preset from them; plans pass them to
  subtasks as `guides`; the art stage draws at the shown size with the base in the art. Depth tints
  and effect colour limits are also in `art-src/style.json` (`depth`, `effect_limits`). When you
  approve a new look, add its slot or preset to the guide so the next issue reuses it.

### Safety rails

| Rail | Protects against |
|---|---|
| Spec and plan workflows only start for the repo owner | Strangers' issues spending your Claude quota (the repo is public) |
| `/split` only works for the owner and creates at most 8 parts; parts only unblock when their dependencies were closed as completed | A runaway split, or a rejected part releasing the parts built on it |
| PR summary only runs for this repo's own `agent/` branches | PRs from forks starting it |
| Rulesets "Protect main" and "Protect production": PRs only, no force-push, no deletion; `production` takes merge commits only | Anything, including an agent, pushing straight to `main`, or a release that doesn't match `main` |
| `pre-push` hook in the agent clone | The orchestrator pushing anything but `agent/*` |
| Fine-grained token for the orchestrator (this repo only; code, issues, PRs) | A leak exposing your other repos or account settings |
| Local model runs in Docker with only the agent clone mounted | The model touching the rest of the laptop |
| Claude fallback limited to Read/Edit/Write tools | Shell commands from the fallback |
| Scene files only written by Unity (builders), never as text; builders skip existing scenes | Broken scenes, and generated scenes overwriting your polish |
| Art stage: only you start it, the job has no stored git credentials while Claude runs Python, only `.aseprite` files and `art-src/` are committed, and only to `art/issue-N` | Generated art touching code, `main` or anything outside the art folders |

---

## Deployment workflow

### Branches and releases

```
agent/issue-N ──┐
pipeline/...  ──┼──► main ──(release PR, when you decide)──► production ──► build, deploy, release notes
art/issue-N   ──┘   (every feature PR)                       (deploy.yml)
```

| Branch | What lands there | What happens |
|---|---|---|
| `main` (default) | Every feature, bug fix and pipeline PR | Issues close, parts of a split idea unblock, the laptop branches from it. **No build.** |
| `production` | Only release PRs from `main` | Build WebGL, publish release `build-N` with patch notes for every PR since the last release, deploy to game.amrap.tech |

So you can merge several features into `main`, playtest them together in Unity, and release them
as one build with one set of release notes.

**To release:** on GitHub, **Pull requests → New pull request**, set **base: `production`** and
**compare: `main`**, and click **Create pull request** (leave the title and description as they
are). Within seconds `release-pr.yml` fills it in:

- **Title:** "Release: <date> (N PRs)", unless you typed your own title.
- **Description:** what merging does, and a table of every PR included (area, bug fix or not).
  Anything you write below the table is kept. While the PR is open, the table updates by itself
  whenever more PRs are merged into `main`.
- **Check "Releases come from main":** fails for a PR into `production` from any other branch, and
  the ruleset then blocks merging it.

Merge it with **Create a merge commit** (the only method `production` allows; squashing would make
`production` drift from `main`). About 20 minutes later the build is live. To see what the next
release would contain without opening a PR: `git fetch origin --tags && bash scripts/release-summary.sh`.

Never merge `production` back into `main`, and never change `production` any other way: it only
ever receives `main`.

Every merge into `production` becomes a new live build with patch notes, without any manual step.

```mermaid
sequenceDiagram
    participant You
    participant GH as GitHub Actions (deploy.yml)
    participant Rel as GitHub Releases
    participant VPS as VPS (Caddy + listener)
    participant P as Players

    You->>GH: Merge the release PR (main into production)
    GH->>GH: Build WebGL (GameCI, Unity 6000.3.29f1)
    GH->>GH: Collect changes since last build
    GH->>GH: Claude writes patch notes
    GH->>Rel: Publish release build-N (webgl.zip + notes)
    GH->>VPS: POST /hooks/deploy (HMAC-signed)
    VPS->>Rel: Download latest webgl.zip
    VPS->>VPS: Unzip, atomic switch to build-N
    P->>VPS: https://game.amrap.tech
```

### `deploy.yml`, step by step

| Step | What happens |
|---|---|
| Free disk space | Removes unused SDKs from the runner so the Unity image fits |
| Checkout | `production`, with full history and tags (needed for the patch notes) and Git LFS. A manual **Run workflow** also builds `production`, whichever branch the menu shows |
| Cache Unity Library | Restores Unity's import cache, which makes rebuilds much faster |
| Build WebGL | GameCI (`game-ci/unity-builder@v6`, image version 4, CLI pinned) activates a Unity Personal licence from the `UNITY_EMAIL` / `UNITY_PASSWORD` secrets, builds, and returns the seat |
| Zip the build | Packs `build/WebGL/to-the-top` into `webgl.zip` |
| Collect what changed | `scripts/patch-notes-input.sh` lists every PR merged into `main` since the previous `build-*` tag (skipping the release PR itself), the C# files and classes added, and package changes |
| Claude writes the patch notes | Turns that list into readable patch notes (see below). Never blocks a deploy |
| Publish release | Creates release `build-N` with `webgl.zip` and the patch notes, marked latest |
| Notify the VPS | Sends a signed request to `https://game.amrap.tech/hooks/deploy`, retrying up to 5 times |

A first build takes about 20–25 minutes; later builds are faster thanks to the cache. If you merge
another release while a build is running, the older build is cancelled and the newer one includes
both. The Actions minutes are free because the repo is public.

### Patch notes

Each release's description is its patch notes, covering **every PR merged into `main` since the
previous build**, combined into one set of notes:

| Section | Content |
|---|---|
| **Highlights** | What a player gets from this build, in 1–3 sentences |
| **New features** | Player-visible features in plain words |
| **Improvements and fixes** | Behaviour changes and bug fixes |
| **Under the hood** | Classes and systems added, refactors |
| **Pipeline** | PRs labeled `pipeline` (workflows, deploy, tooling): one bullet each, never in the highlights or features |
| **Software and packages** | Unity packages added, updated or removed, with versions |
| **Merged pull requests** | Every PR in the build with its link, marked (game) or (pipeline) |

The facts come from git, not from Claude's memory: PR titles and their Claude-written summaries,
the C# files added (with the classes they define), and a diff of `Packages/manifest.json`. Claude
(Sonnet, at most 8 turns) only writes them up. If that step fails, for example at your Pro limit,
the raw change list is published instead and the run shows a warning. Find them under
[Releases](../../releases).

### The server side

The VPS (Hostinger KVM 2, Ubuntu) runs two containers from `/opt/to-the-top`; a copy of these files
is in `~/agent-kit/deploy/vps/` on the laptop.

| Container | Role |
|---|---|
| **caddy** (`caddy:2.11.9-alpine`) | The only public service, on ports 80 and 443. Gets and renews the HTTPS certificate automatically, serves the live build, and passes `/hooks/*` to the listener |
| **deploy** (Alpine + `webhook`) | Checks each notification's HMAC signature, then runs `fetch.sh`. Not published to the internet: only Caddy reaches it |

`fetch.sh` asks GitHub for the **latest release**. If it's newer than what's live, it downloads
`webgl.zip`, unpacks it into `releases/<tag>`, and switches the `current` symlink in one atomic
step, so players get either the old build or the new one, never half of each. It keeps the newest
3 builds. It runs on:

- **every deploy notification**, within seconds of the release;
- **every container start**, which includes every server reboot, to catch anything missed;
- **once a day** (04:17 UTC), as a safety net.

The notification carries no data the server trusts: it only says "check now", and the server
always downloads from GitHub's official release.

Caddy also sets the headers Unity WebGL needs: the gzip-compressed build files (`*.wasm.gz`,
`*.data.gz`, `*.js.gz`) are sent with `Content-Encoding: gzip` and the right content types. Build
files have content-hashed names and are cached for a year; the page is always revalidated, so
players get new builds right away.

### Rolling back

1. On GitHub, delete the bad release (and its tag), so the previous build is "latest" again.
2. On the VPS: `cd /opt/to-the-top && docker compose exec deploy /app/fetch.sh`

To fix forward instead, revert the bad PR on GitHub (into `main`), then release (open a PR from
`main` into `production` and merge it).

### Server security

SSH accepts keys only (no passwords), and the `ufw` firewall allows only ports 22, 80 and 443.
The deploy listener's secret lives only in the server's `/opt/to-the-top/.env` and the GitHub
secret `DEPLOY_WEBHOOK_SECRET`.

---

## How to use it

### The daily loop

1. **Open an idea.** On GitHub: **Issues → New issue → Idea**. A few rough sentences are enough.
   Pick **Visuals** (see [Choosing visuals](#choosing-visuals)); "Decide for me" is fine.
   Something that already exists is broken? Use **Bug report** instead (see [Reporting bugs](#reporting-bugs)).
   It works but should be better or different? Use **Improvement** (see [Improving a feature](#improving-a-feature)).
2. **Wait for the spec** (a few minutes). You get a GitHub notification because the comment comes
   from the `github-actions` bot.
   - **Labeled `needs-split`?** The idea is too big for one PR. Check the proposed parts and the
     Shared contracts, then comment `/split`. See [Big ideas: splitting into parts](#big-ideas-splitting-into-parts).
3. **Approve or refine.** Add the label `approved`, or comment what to change and then `/refine`.
   Check the Visuals table too: comment "make the splat drawn art" or "use a placeholder for the
   coin" and `/refine` to change a row.
   - **With generated art:** wait for the art review comment (about 10–30 minutes), then
     `/art-retry <feedback>` or add `art-approved`. See [Generated art](#generated-art-the-art-stage).
4. **Skim the plan** when it's posted. Are the subtasks small? Are the manual steps ones you're
   willing to do? Do the planned `tests` expect what you want? A wrong expected value there is
   copied into the code, so this is the cheapest place to catch it. If the plan is wrong: remove `backlog`, comment what's wrong, and add
   `approved` again to re-plan.
5. **Let the laptop work.** Keep **Docker Desktop open**. Within 10 minutes the issue becomes
   `in-progress`. Follow it with `journalctl --user -u agent-orchestrator -f`.
6. **Review the PR** when the issue becomes `in-review`. Read Claude's summary, then playtest:
   ```
   cd ~/Projects/to-the-top
   git fetch && git switch agent/issue-N
   ```
   Open the project in Unity, do the summary's manual steps, and play.
7. **Decide:**
   - **Good:** merge the PR into `main`. The issue closes; nothing is built yet.
   - **Small fix needed:** comment `@claude <what to fix>` on the PR. Claude pushes to the same
     branch (this uses Pro quota).
   - **Wrong direction:** close the PR, comment on the issue what you want instead, and add
     `approved` to re-plan.
8. **After merging:** `git switch main && git pull` in your own copy. Now and then, update the
   **Current state** section of `CLAUDE.md` (through a PR).
9. **Release when `main` is ready:** playtest `main` in Unity, then open a PR on GitHub with base
   `production` and compare `main`, check the list of included PRs that appears in it, and merge
   it (merge commit). The build is live at <https://game.amrap.tech> about 20
   minutes later, with release notes for everything since the last release.

GitHub doesn't notify you about your own actions, and the orchestrator acts as you. So for
`in-review` and `needs-human`, check the issue labels or the orchestrator log rather than waiting
for a notification.

### Product vs pipeline work

Every issue and PR carries one **area** label, so game work and pipeline work are told apart at a
glance in the Issues and Pull requests tabs (filter with `label:product` or `label:pipeline`):

| | `product` (green) | `pipeline` (grey) |
|---|---|---|
| **What** | The game: features and fixes players see | How the game is built: AI workflows, orchestrator, local model, builder kits, art tooling, deploy, docs |
| **Issues** | **Idea**, **Improvement** and **Bug report** forms; idea titles are plain ("Login menu") | **Pipeline change** form; titles start with `Pipeline:` |
| **Who does it** | The AI pipeline: spec → plan → laptop | You with Claude Code on the laptop; the spec/art/plan workflows ignore these issues |
| **Branches** | `agent/issue-N` | `pipeline/<topic>` |
| **PR titles** | `#N: <issue title>` | `Pipeline: <what changes>` |
| **Patch notes** | Highlights, New features, Improvements | Only in the short **Pipeline** section |

The labels are added automatically (`area-label.yml`, rules in `scripts/area-label.sh`): Idea
issues and `agent/` PRs are `product`; Pipeline change issues, issues titled `Pipeline:` and
`pipeline/` PRs are `pipeline`; parts of a split idea get their epic's area. Any other PR is
`product` if it changes game files (`Assets/` outside the Editor tools, a package, or the game's
look in `art-src/`: the palette and style rules in `style.json`, generated art and its scripts) and
`pipeline` otherwise (workflows, `scripts/`, docs, Editor kits). A label you set by hand is never changed, so fix a wrong one by swapping it.
Unlike the status labels, the area label stays when an issue closes.

### Reporting bugs

When a feature that's already in the game misbehaves, use **Issues → New issue → Bug report**
rather than the Idea form. The difference: a bug is tied to the issue that built the feature, so
Claude starts from what was promised and what was built, not from scratch.

| Field | Example | What it's for |
|---|---|---|
| **Which feature?** | `#18` | The issue that built it (type `#` to search; the closed `product` issues and the patch notes list them). Claude reads its spec, plan, PR and implementation notes. "not sure" works too: Claude then finds it from the code. |
| **What happened?** | Deleting slot 2 also cleared slot 3 | The actual behaviour |
| **What should happen?** | Only slot 2 is cleared | Often the original spec already says so; Claude quotes it |
| **Steps to reproduce** | 1. Fill all 3 slots 2. Delete slot 2 3. Reopen the menu | They become the regression test |
| **Build** | Build 15 | Which changes are suspects |
| **Screenshots or errors** | a screenshot; red lines from the browser console (F12 → Console) | Error messages often name the class |

Then the normal flow, with a few differences:

- **Fix spec:** *Bug in* (#18, built in PR #19), *What happens / what should happen* (quoting the
  acceptance criterion it breaks), *Likely cause* (file, method, why, and how sure), *Fix* (the
  smallest change), *Regression test* (exact setup and expected values), *Acceptance criteria*,
  *Out of scope* (other problems noticed, suggested as separate bug reports). Bugs are never split
  and never generate art. Check the *Likely cause*: if it's wrong, the fix will be too.
- **Plan:** usually one subtask that holds both the regression test and the fix (Unity runs all
  tests after every subtask, so a test that reproduces the bug has to arrive together with its
  fix). The implementer writes the test first, then changes as little as possible.
- **PR summary:** starts with "Fixes a bug in #18 (Menu for Saved Runs): ..." and has a **Root cause**
  section. In the patch notes it lands under *Improvements and fixes*.
- **Afterwards:** the regression test stays in the project, so this bug can't come back unnoticed.
  The original issue shows a "mentioned in" link to the bug report, so its history stays in one place.

If the bug is in scene wiring that EditMode tests can't reach, the fix spec says so and gives a
playtest check instead, which ends up in the plan's manual steps.

### Improving a feature

When something in the game works as built but you want it different (tuning, feel, look, layout,
balance), use **Issues → New issue → Improvement**. Like a bug report, it's tied to the issue that
built the feature, so Claude starts from what's there and changes only that.

| | Idea | Improvement | Bug report |
|---|---|---|---|
| **For** | Something new | Something that works, but should be different | Something that doesn't work as built |
| **Spec** | Feature spec | Change spec | Fix spec |
| **Old tests** | Untouched | Updated to the new behaviour | Untouched; a regression test is added |
| **Art** | Can generate | Can generate (or redraw an existing file) | Never |
| **Split** | If Size L | If Size L | Never |
| **Patch notes** | New features | Improvements and fixes | Improvements and fixes |

| Field | Example | What it's for |
|---|---|---|
| **Which feature?** | `#18` | The issue that built it. Claude reads its spec, plan, PR, notes and tests. "not sure" works too |
| **How is it now?** | The jump feels floaty | What the player sees today |
| **How should it be?** | Jump 3 tiles high, fall faster | The change; numbers help |
| **Why** (optional) | It's hard to time jumps | Helps Claude choose when the request is vague |
| **Visuals** | Keep the current look | As for an idea; "Keep the current look" leaves existing art alone |
| **Art** (optional) | a .zip of .aseprite files | A file with the same name as one in `Assets/Art` replaces it |

What's different from an idea:

- **Change spec:** *Improves* (#18, built in PR #19), a **Now / after** table with the real values
  from the code (e.g. jump height 2.1 → 3 units), *Scope* (what stays as it is), *Acceptance
  criteria* (quoting each original criterion it replaces), **Tests to update** (each existing test
  that expects the old behaviour, old → new value), and Visuals/Art only if the look changes.
  Check the *Now / after* values: they are what gets built.
- **Plan:** each code change goes in the same subtask as the updates to the tests that expect the
  old behaviour (Unity runs all tests after every subtask, so an old test would fail on its own).
- **PR summary:** starts with "Improves #18 (Menu for Saved Runs): ..." and has a **Before and
  after** table. In the patch notes it lands under *Improvements and fixes*.

### Writing good ideas

Small, concrete ideas work best: the local model is small and the plan has to fit in subtasks of
1–3 files. Say what the player sees or can do, plus anything you definitely don't want.

> **Good:** "A high-score table in Core: keep the top 10 scores with player names, highest first,
> ties go to the earlier score."
>
> **Too big:** "Add multiplayer and a shop."

Numbers and edge cases help most: "the multiplier caps at x4", "the combo breaks after 2 seconds;
a hit at exactly 2 seconds still counts". They become acceptance criteria in the spec and exact
test cases in the plan.

Big ideas are fine to write: if Claude marks a spec **Size: L**, it proposes a split into parts
for you (next section). Start new kinds of work with pure logic (Core plus tests) before Unity
wiring and services.

### Big ideas: splitting into parts

One PR should be something you can playtest in about 15 minutes: usually 3–8 subtasks. A bigger
idea works worse as one issue: one failing subtask blocks all of it, late subtasks are planned
against code that doesn't exist yet, the local model's context fills up, and a 40-file PR is hard
to review. So a Size L idea is split into parts, each its own issue and PR.

**What you see.** The spec ends with a split proposal and the issue is labeled `needs-split`:

```
Size: L. Too big for one PR. Proposed split:

| # | Part                         | Scope                                    | Depends on |
|---|------------------------------|------------------------------------------|------------|
| 1 | Player health and damage     | Health model, damage, death event, tests | none       |
| 2 | Player attack                | Attack input, hitbox, cooldown           | 1          |
| 3 | Slime enemy                  | Hop AI, 2 HP, animations                 | 1          |
| 4 | Death effects                | Green splat burst, slime removal         | 3          |

Your turn: comment /split to create these issues, or comment changes and /refine.
```

Check two things: that the parts are each something you'd want to playtest on their own, and that
the **Shared contracts** use names you're happy with (every part follows them). To change either,
comment ("merge 4 into 3", "call it HitPoints") and `/refine`. When it's right, comment `/split`.

**After `/split`**, the Issues tab looks like this:

```
○ Slime enemies with combat   #20              [epic]        0 of 4
○ Player health and damage    #21  part of #20 [needs-approval]
○ Player attack               #22  part of #20 [blocked]
○ Slime enemy                 #23  part of #20 [blocked]
○ Death effects               #24  part of #20 [blocked]
```

From here each part is a normal issue: approve its spec (and its art, if it generates any), skim its
plan, review and merge its PR. Merging #21 unblocks #22 and #23, which get their specs within a
minute; merging #23 unblocks #24. The epic closes when the last part is merged.

**Tips:**
- Parts without dependencies can be approved and built back to back. A chain of dependent parts
  moves as fast as you merge their PRs: merge one, and the next can be specced right away.
- To change the design midway, comment on the **epic** and `/refine` it: you get an updated epic spec
  with new Shared contracts, which the parts that haven't got their spec yet follow. Merged parts
  keep their code.
- Art attached to the epic counts for all its parts.
- Rejected a part's PR? Close its issue as **not planned** and the parts that depend on it stay
  blocked (the epic gets a comment). Edit their `<!-- depends-on: ... -->` line or close them too.
- Want a big idea as a single issue anyway? Comment "don't split" and `/refine`.

**A part that is still too big.** Every part already gets the normal plan with its own subtasks;
that's expected. But if a part's spec comes out Size L as well, it can be split **once more**, the
same way: it proposes parts (with Shared contracts that extend the epic's), it's labeled
`needs-split`, and you comment `/split` on the part. The part then becomes a small epic itself:

```
Epic #20  Slime enemies with combat
 ├─ #21  Player health and damage
 ├─ #22  Slime enemy               [epic]   ← was too big, split again
 │    ├─ #26  Slime model and hop timing
 │    └─ #27  Slime view and animations   (depends on #26)
 └─ #23  Death effects                      (depends on #22: waits for #26 and #27)
```

Parts that depended on the split part wait until all its new parts are merged; then it closes
itself and they're unblocked. A part of a split part can't be split again: if that's still too
big, the idea needs rethinking, not more levels. Shrink its scope ("leave X out, it becomes its own
idea" and `/refine`), or approve it as one bigger PR.

### Choosing visuals

The Idea form's **Visuals** field says where the look comes from:

| Option | What happens |
|---|---|
| **Decide for me** (default) | Built-in Unity for UI and effects. Things the player must recognize (hero, enemies, pickups, logo) use art from `Assets/Art` if it exists, otherwise a placeholder marked **Needs art**. Never generates art. |
| **Built-in only** | No art files: Unity UI, shapes, colors, particles; placeholders where something needs a shape. |
| **I'm attaching art** | Your attached `.aseprite` files for what they cover, built-in for the rest. See [Adding animated art](#adding-animated-art-aseprite). |
| **Generate art** | Everything that should be drawn and isn't in `Assets/Art` yet is drawn by Claude in the art stage. You review it before any code is written. See [Generated art](#generated-art-the-art-stage). |

Whatever you pick, the spec's Visuals table shows the result per element, and you can change any
row before approving. Placeholders keep a feature playable without art: draw the file later, open
an idea like "slime art" with it attached, and the prefab is rebuilt with the real art.

### Generated art (the art stage)

With **Visuals: Generate art**, art is made and approved before the code, as its own step:

```mermaid
flowchart LR
    S["Spec with Art to generate<br/>(one brief per asset)"] -->|you add approved| G["art.yml: Claude writes a<br/>generator per asset, checks<br/>its previews, improves it"]
    G --> C["Check: size, tags,<br/>frames, palette"] --> P["Branch art/issue-N<br/>+ review comment"]
    P -->|/art-retry feedback| G
    P -->|you add art-approved| L["Plan + laptop:<br/>art copied into the PR,<br/>asset builders use it"]
```

**Reviewing.** The review comment shows each asset with an animated preview per animation (every
animation loops in the preview; the ones marked *once* play a single time in the game), all frames
under **All frames**, and Claude's note on what it drew. Then:

| You want | Do |
|---|---|
| The art as it is | Add the label `art-approved`. Planning starts. |
| Changes | Comment `/art-retry` plus what to change. |
| Changes to one asset only | Start with its name: `/art-retry Slime: rounder body, darker outline, slower idle`. The other assets stay exactly as they are. |
| Your own file for one asset | Attach a zip with an `.aseprite` file of the same name (`Slime.aseprite`), then add `art-approved`. Your file is used instead. |
| Different assets, sizes or animations | That's the spec: comment what to change and `/refine`, then approve again. The art stage starts over from the earlier scripts. |

Every round is a new comment, so earlier rounds stay visible for comparison. There is no limit on
rounds, but each one is a Claude run on Opus.

**Writing good feedback.** Be concrete and visual: "eyes 1 px higher", "body two shades darker",
"the hop needs a squash frame before it leaves the ground", "die should end in a flat puddle, not
nothing", "idle is too fast". "Make it better" gives Claude nothing to aim at.

**What it's good at.** Small, simple subjects at 16–32 px: slimes, blobs, pickups, projectiles,
particles and effects, icons, tiles, simple props and UI frames. Detailed characters with smooth
walk cycles are much harder to get right in code: for your hero, draw it yourself or start from a
generated draft and touch it up in Aseprite.

**Where things end up.** On approval, the plan's `art` list points at `art/issue-N`. The laptop
copies each `.aseprite` file plus its generator script into the feature's PR, so the art reaches
`main` together with the code. The previews stay on the art branch; delete the branch after
merging if you like (`git push origin --delete art/issue-N`).

**The look.** `art-src/style.json` holds the palette (16 named colors) and the style rules (outline,
light from the top-left, sizes, no stray pixels). Change it and every asset generated afterwards
follows. To tweak one asset by hand, either edit `art-src/generators/<Name>.py` and run it
(`python3 art-src/generators/<Name>.py` from the project folder), or open the `.aseprite` file
in Aseprite and paint over it; after that, don't rerun its generator.

### Adding animated art (Aseprite)

You can always draw art yourself. You draw the frames; the pipeline does the rest: storing the file,
import, animation clips, Animator, prefab, physics, effects, and the code that plays the right
animation. Pick **Visuals: I'm attaching art** on the Idea form.

1. **Draw it in Aseprite.** Keep the game's scale: **16 pixels = 1 Unity unit**. Leave enough
   empty canvas for the biggest frame (a hop needs room above the character). Layers are fine;
   they're merged per frame on import.
2. **Tag each animation** (Frame → Tags): one tag per animation, with a short lowercase name such
   as `idle`, `walk`, `hop`, `attack`, `hurt` or `die`. In the tag's properties, set **Repeat** to
   ∞ for animations that loop (idle, walk) and to 1 for ones that play once (attack, hurt, die).
   Frame durations become the animation's timing.
3. **Zip it and attach it to the idea.** GitHub doesn't accept `.aseprite` attachments, so put the
   file (or several) in a `.zip` and drag it into the Idea form's **Art** field. Then describe what
   the thing does:
   > "A slime enemy. It hops toward the player every 2 seconds, has 2 HP, plays its hurt animation
   > when hit and dies at 0 HP, then disappears with a green splat."

What happens to the file:

- **Spec:** a workflow step reads the attachment (`scripts/art-info.py`) and gives Claude its size
  and tags. The spec gets an **Art** section saying where each file will be stored (for example
  `Assets/Art/Enemies/Slime.aseprite`; folders are Characters, Enemies, Pickups, Effects, Props,
  UI) and whether the tags cover what the idea needs. Missing tags show up under open questions:
  fix the file, attach the new zip in a comment, and comment `/refine`.
- **Plan:** an `art` list says which attachment goes where, and the asset builder subtask uses
  those paths and tags.
- **Laptop:** before the first subtask, the orchestrator downloads the zip, checks that each file
  really is an Aseprite file, stores it under `Assets/Art/`, and commits it on the issue's branch.
  The art reaches `main` in the same PR as the code and prefabs.

To change art later, open an idea like "new slime frames" with the new zip attached. The file is
replaced, and existing prefabs pick up the new frames through the import. You can also put art on
`main` yourself (Add file → Upload files on GitHub, as a PR) and name the path in the idea.

To see the whole flow before drawing your own, `~/agent-kit/examples/Slime.aseprite` is a tiny
test slime with exactly those four tags.

For a still image (logo, button frame, background, sign), draw one frame without tags. It's
imported as a single sprite.

### Cheat sheet

| Task | Command |
|---|---|
| What is the agent doing right now? | `bash ~/agent-kit/status.sh`: current issue, subtask N of M with its title and attempt, commits so far, uncommitted files, latest notes |
| Watch the laptop work | `journalctl --user -u agent-orchestrator -f` (only the progress lines: add `-o cat \| grep --line-buffered -E '^--- #'`) |
| Run the orchestrator now | `systemctl --user start agent-orchestrator.service` |
| Pause the laptop side | `systemctl --user stop agent-orchestrator.timer` |
| Resume it | `systemctl --user start agent-orchestrator.timer` |
| When is the next check? | `systemctl --user list-timers agent-orchestrator.timer` |
| Run the tests yourself | `~/Unity/Hub/Editor/6000.3.29f1/Editor/Unity -batchmode -nographics -projectPath ~/Projects/to-the-top -runTests -testPlatform EditMode -testResults /tmp/results.xml -logFile -` (Editor closed) |
| Release `main` to players | New pull request: base `production`, compare `main`; merge it with **Create a merge commit** |
| What would the next release contain? | `git fetch origin --tags && bash scripts/release-summary.sh` |
| Rebuild and redeploy `production` without a release | Actions → **Build and deploy WebGL** → **Run workflow** |
| Watch deploys on the server | `ssh root@game.amrap.tech 'cd /opt/to-the-top && docker compose logs -f deploy'` |
| Fetch the latest build by hand | `ssh root@game.amrap.tech 'cd /opt/to-the-top && docker compose exec deploy /app/fetch.sh'` |
| Pause the GitHub side | Actions tab → disable the workflows |
| Report a bug in an existing feature | **Issues → New issue → Bug report**, with the feature's issue number |
| Change a feature that works | **Issues → New issue → Improvement**, with the feature's issue number |
| Split a Size L idea into parts | Comment `/split` on it (label `needs-split`) |
| Change an epic's design midway | Comment what to change on the epic, then `/refine` |
| Generated art: another round | Comment `/art-retry <what to change>` (or `/art-retry Name: ...` for one asset) |
| Generated art: accept it | Add the label `art-approved` |
| Rebuild a generated asset by hand | `python3 art-src/generators/<Name>.py` (project folder; writes the `.aseprite` and `art-src/previews/<Name>/`) |
| Preview any file `pixelart.py` wrote | `python3 scripts/pixelart.py preview Assets/Art/<Category>/<Name>.aseprite` |

---

## Configuration and secrets

**GitHub repository secrets** (Settings → Secrets and variables → Actions):

| Secret | Used by | What |
|---|---|---|
| `CLAUDE_CODE_OAUTH_TOKEN` | refine, art, plan, pr-summary, claude, deploy | Claude subscription token (from `/install-github-app`) |
| `UNITY_EMAIL`, `UNITY_PASSWORD` | deploy | A **CI-only** Unity account with email + password login and no 2FA, used for the build's Personal licence |
| `DEPLOY_WEBHOOK_SECRET` | deploy | Shared secret for signing deploy notifications; must match the VPS's `.env` |

**GitHub repository variables** (same page, **Variables** tab), optional:

| Variable | Used by | What |
|---|---|---|
| `ART_MODEL` | art | Model for the art stage. Default `opus` (best at judging its own previews); `sonnet` is cheaper and faster |

**Orchestrator settings** (`~/.config/agent-kit/env` on the laptop). Keep comments on their own
lines: systemd doesn't strip comments at the end of a line.

| Setting | Current value | Meaning |
|---|---|---|
| `AGENT_REPO` | `amrapstad/to-the-top` | Repo to work on |
| `GH_TOKEN` | fine-grained token | This repo only; Contents, Issues, Pull requests: read and write |
| `AGENT_WORKTREE` | `~/agent-work/to-the-top` | The agent's clone |
| `UNITY_PATH` | `~/Unity/Hub/Editor/6000.3.29f1/Editor/Unity` | Editor used for tests |
| `LLM_MODEL` | `openai/qwen4:35b-a3b` | Local model (served by Ollama) |
| `LOCAL_ATTEMPTS` | `2` | Local tries per subtask before Claude takes over |
| `AGENT_TIMEOUT_MIN` | `120` | Time limit per local attempt |
| `CLAUDE_FALLBACK` | `1` | `0` never hands a subtask to Claude |

**Unity Gaming Services**: Unity Cloud project `to-the-top`; Username & Password sign-in enabled;
leaderboard `high_scores` (highest first, keeps each player's best, never resets), defined in
`ugs/high_scores.lb`. To change it: edit the file, then `unity ugs deploy ugs/high_scores.lb`.

---

## Troubleshooting

Check `journalctl --user -u agent-orchestrator` and the repo's **Actions** tab first.

| Symptom | Likely cause | Fix |
|---|---|---|
| No spec after adding `idea` | Label added by someone other than the owner, or the run failed | Add the label yourself; check Actions |
| Workflow didn't start after a label change | A label set by a workflow never starts another workflow | Labels you set by hand always work |
| Claude step fails near your usage limit | Pro 5-hour or weekly limit reached | Wait for the reset, then **Re-run jobs** |
| Laptop never picks up `backlog` issues | Docker Desktop or Ollama not running (runs are skipped), or the timer is off | Open Docker Desktop; `systemctl --user status ollama agent-orchestrator.timer` |
| Agent chats but never edits files | Context too small, or the model fails tool calls | Check `ollama ps`; try another model (see Maintenance) |
| Every subtask escalates to Claude | Subtasks too big or too slow for the local model | Ask for smaller subtasks when approving; raise `AGENT_TIMEOUT_MIN` |
| Builder: "Art file not found" | The art wasn't attached (or the plan's `art` list is empty) and isn't on `main` | Attach the zip in a comment and re-plan (`approved`), or put the file on `main` |
| "Could not store attached art" | The attachment isn't a readable `.aseprite` (or zip of one), or it was deleted | Attach a new zip in a comment, comment `/refine`, then approve again |
| Builder: "No Aseprite tag 'hop'" | The tag is spelled differently in the file (the error lists the real tags) | Rename the tag in Aseprite and merge, or comment the right name and re-plan |
| No art stage after `approved` with Visuals "Generate art" | The spec has no **Art to generate** section (everything got a built-in source or already exists) | Comment which elements to generate, `/refine`, approve again |
| `/art-retry` answers "past that stage" | The art was already approved or planned | To redo the art, comment the change and `/refine`, then approve again |
| Art stage: `needs-human` with "The art stage failed" | Claude's run hit an error or the usage limit, or the check found errors it couldn't fix (listed in the comment) | Comment `/art-retry` (with a hint if the check found something), or wait for the usage reset |
| Previews don't show in the review comment | The images live on `art/issue-N`; the branch was deleted or the run didn't push | Comment `/art-retry` to regenerate |
| `art-approved` answers "no generated art" | There's no `art/issue-N` branch yet | Add `approved` to the spec to start the art stage |
| A PR or issue has the wrong area label | The automatic rule guessed from its branch or files | Swap `product`/`pipeline` by hand; it's never changed back |
| A fix spec blames the wrong code | The report didn't give Claude enough to go on, or the cause is somewhere unexpected | Comment what you know (e.g. "it only happens after signing out") and `/refine` |
| `needs-human` with "the spec run failed" | Claude stopped without writing a spec, hit an error, or the usage limit | Comment `/refine`; the run log shows Claude's messages |
| A pipeline issue got no spec | On purpose: issues labeled `pipeline` skip the spec, art and plan workflows | Do it with Claude Code on the laptop; for a game feature use the Idea form |
| Comment "PR #X was merged, but it didn't close the issue" | The PR description had no `Closes #N`; the safety net closed the issue | Nothing to do; labels are cleared and waiting parts unblocked |
| `/split` answers "can't be split again" | It's a part of a split part (two levels is the limit) | Shrink its scope (comment what to leave out, `/refine`), or approve it as one bigger PR |
| `/split` answers "already split" | The parts exist (listed in the epic's "Split into N parts" comment) | Change the design with `/refine` on the epic; edit or close parts directly |
| "Could not read the split proposal" | The spec's split JSON is missing or invalid | Comment `/refine` for a new spec |
| A part stays `blocked` after its dependency was merged | The dependency was closed as **not planned**, or another dependency is still open (the part has a comment saying which) | Merge the other part, or edit the `depends-on` line; then comment `/refine` on the part |
| Laptop log: "waits for #N to be merged; skipped" | A part reached `backlog` before a part it depends on was merged | Merge #N; the part is picked up on the next run |
| A part's spec uses different names than the code | The code changed after the epic was split | Expected: the code wins; check the part's **Contract changes**, or `/refine` the epic |
| A subtask fails although the code looks right | A planned test case expects the wrong value (the agent is told never to change one) | Fix the case in the plan: comment the right value and add `approved` to re-plan |
| Unity log: "another Unity instance is running" | The agent clone is open in the Editor | Close it; only ever open your own copy |
| Issue stuck on `needs-human` after a reboot | The run was interrupted | Read the "Needs you" comment, remove `needs-human`, add `backlog` |
| `needs-human` right after a PR opened, no comment | Fixed: a run starting seconds after another saw GitHub's stale issue list and thought the issue was interrupted. The orchestrator now checks the issue itself first | Remove the label; closing the issue clears it too |
| Every GitHub call fails under systemd | A comment at the end of a line in the env file | Put comments on their own lines |
| Deploy: activation "Invalid Credential" | Wrong CI password, a social (Google) login, 2FA on, or a new-device email waiting | Check the CI Unity account; update the secrets; rerun |
| Deploy: image "not found" | GameCI image version mismatch | Check `containerRegistryImageVersion` against Docker Hub's `unityci/editor` tags |
| Release published but the site didn't change | Notification failed, or the browser cached the page | Check the "Notify the VPS" step; fetch by hand (cheat sheet); hard-refresh |
| Merged a PR but game.amrap.tech didn't change | Expected: PRs into `main` aren't built; only releases are | Open a PR from `main` into `production` and merge it |
| The release PR's merge button says the method isn't allowed | `production` only accepts **Create a merge commit** | Pick "Create a merge commit" in the merge button's menu |
| GitHub says "production is up to date with main" when opening the release PR | `production` already has everything on `main` | Merge some PRs into `main` first |
| The release PR has no table after a minute | `release-pr.yml` didn't run or failed (a GitHub hiccup, or the PR doesn't come from `main`) | Check the PR's checks; close and reopen the PR to run it again |
| Check "Releases come from main" failed | The PR merges another branch into `production` | Close it; merge that work into `main`, then open the release PR from `main` |
| Patch notes are a raw list | Claude's notes step failed: often the Pro limit; before build 16, always, because the Unity step left `~/.local` owned by root (`EACCES` in the step log), now fixed by the "Give the runner its home folder back" step | Edit the release text by hand if you want; the build itself is fine |

---

## Maintenance

- **Token expiry:** the orchestrator's fine-grained token expires on the date you chose. Make a
  new one (same settings) and replace `GH_TOKEN` in the env file.
- **Local model:** `qwen4:35b-a3b` (MoE, about 3B active parameters) since 2026-12-08, with a
  64K context (`OLLAMA_CONTEXT_LENGTH=65536` in the Ollama service). It writes about 25 tokens/s
  on this laptop. The 36 GB model doesn't fit in the GPU's 8 GB: a few GB run on the GPU and the
  rest is served from RAM, which works because only ~3B parameters are used per token.
  `ollama ps` under-reports this; check `nvidia-smi` and `ps -o rss= -C llama-server` instead.
  It replaced `qwen3.6:35b` after a benchmark on 2026-12-08 (prompt v2, 64K context): it passed
  all 6 C# agent tasks on the first try with every hidden test green (16 min), where `qwen3.6`
  passed 4 of 6 and often forgot `using` lines. `qwen3.6` writes faster (41 tokens/s) but needed
  retries. That early comparison is gone; models are now compared with
  [model-bench](https://github.com/amrapstad/model-bench), which runs the same OpenHands agent
  on C# game tasks, bug fixing, instructions and tool use (Git, SQLite, Unity) and reports
  quality and speed side by side. Benchmark a new model there before switching to it.
  To try another model, `ollama pull <model>`, run it through model-bench, then change `LLM_MODEL`.
- **Pinned versions:** GameCI's CLI (`cliVersion`), image version, Caddy and Alpine are pinned on
  purpose. Bump them deliberately, one at a time, and watch the next build.
- **Unity guides:** `.agent/unity-guides/` is a snapshot of Unity's agent plugin. Refresh it by
  hand when the plugin updates.
- **Unity editor upgrades:** update the project, `UNITY_PATH`, the cheat-sheet paths, and check
  that GameCI publishes an image for the new version.
- **`CLAUDE.md` Current state:** update it as features land, so agents plan against what exists.
