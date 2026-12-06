# To the top

A 2D game made in Unity 6, built with an AI-assisted pipeline: you describe features as GitHub
issues, AI agents write the spec, plan and code, and every merge to `main` is built and
deployed automatically.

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

Three places do the work, and you approve twice: once for the **spec**, once for the **merge**.

```mermaid
flowchart LR
    subgraph You
        A[Write an Idea issue]
        D[Approve the spec]
        H[Playtest and merge]
    end
    subgraph GH["GitHub Actions (Claude)"]
        B[Write the spec]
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
```

| Part | Runs on | Does |
|---|---|---|
| **You** | GitHub, Unity | Write ideas, approve specs, playtest, merge |
| **Claude (Sonnet)** | GitHub Actions | Specs, plans, PR summaries, patch notes |
| **Local model** (Qwen via OpenHands) | Your laptop, in Docker | Writes the code, one small subtask at a time |
| **Claude Code fallback** | Your laptop | Takes over a subtask the local model fails twice |
| **Unity** | Your laptop | Compiles and runs EditMode tests after every subtask |
| **GameCI** | GitHub Actions | Builds the WebGL version of the game on every merge |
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
    AssetBuilding/     AnimationBuilderKit: Aseprite import, Animator Controllers, prefabs, effects
    AssetBuilders/     builder scripts that create animated prefabs and effects
  Art/                 your art, e.g. .aseprite files with one tag per animation
  Scenes/ Prefabs/ Animation/  yours, edited in the Unity Editor; new ones can come from a builder
.agent/
  notes/               per-issue implementation notes written by the agents
  unity-guides/        Unity's official guidance the agents read (UGS, 2D physics, UI)
.github/
  ISSUE_TEMPLATE/idea.yml   the "Idea" issue form
  workflows/                refine, plan, pr-summary, claude (@claude), deploy
scripts/
  create-labels.sh          creates the pipeline labels (run once)
  patch-notes-input.sh      collects changes since the last build for the patch notes
  art-info.py               reads .aseprite art attached to issues (size, tags) and stores it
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
    needs_approval --> refining: You comment changes, then /refine
    needs_approval --> approved: You add the label
    approved --> planning: plan.yml starts
    planning --> backlog: Claude posts the plan
    backlog --> in_progress: Laptop picks it up
    in_progress --> in_review: All subtasks pass, PR opens
    in_progress --> needs_human: A subtask still fails
    needs_human --> backlog: You fix it and re-queue
    in_review --> [*]: You merge (issue closes, build deploys)
```

| Label | Meaning | Whose turn |
|---|---|---|
| `idea` | Rough idea, waiting for a spec | Claude |
| `refining` | Claude is writing the spec | Claude |
| `needs-approval` | Spec is ready | **You** |
| `approved` | You approved the spec | Claude |
| `planning` | Claude is splitting the work into subtasks | Claude |
| `backlog` | Planned, waiting for the laptop | Laptop |
| `in-progress` | The local model is implementing it | Laptop |
| `in-review` | PR is open with a summary | **You** |
| `needs-human` | The pipeline got stuck | **You** |

Only one issue is ever `in-progress`. While it is, you can keep writing and approving ideas; they
queue as `backlog` and run one at a time, oldest first.

### Stage by stage

**1. Spec (`refine.yml`, Claude on GitHub).** Starts when *you* add `idea` (the Idea form adds it
for you), or when you comment `/refine`. Claude reads `CLAUDE.md`, the issue and its comments,
looks at the relevant code, and posts a spec comment marked `<!-- refined-spec -->`: user story,
scope, testable acceptance criteria, technical approach, manual Unity steps, size, and open
questions with suggested defaults. Your latest comments always override earlier text.

**2. Approval (you).** Read the spec. Add the label `approved` to accept it, or comment what to
change and then comment `/refine` for a new version.

**3. Plan (`plan.yml`, Claude on GitHub).** Starts when *you* add `approved`. Claude acts as the
architect for a much smaller local model and posts a plan comment marked `<!-- agent-plan -->`
with a JSON block of **subtasks**. Each subtask:

- touches 1 to 3 files (plus tests), in dependency order;
- names exact paths, class names, method signatures and data shapes;
- says which test must pass (`acceptance`);
- spells out the test cases to write, with exact inputs and expected values (`tests`). Claude
  works the expected values out from the spec, so the local model only has to turn them into
  NUnit code. Without them, the local model's most common failure was correct code with wrong
  expected values in its own tests;
- lists up to 2 files from `.agent/unity-guides/` to read first (`guides`).

New scenes, and animated prefabs made from your Aseprite art, become **builder subtasks** (see
below). Other Editor work (changing existing scenes and prefabs, drawing art, polish) goes into
`manual_steps` for you. The issue moves to `backlog`.

**4. Implementation (the orchestrator, your laptop).** A systemd timer runs
`~/agent-kit/orchestrator/orchestrator.py` every 10 minutes. A run is skipped (not failed) if
Docker Desktop or Ollama isn't running. When it finds work:

1. Labels the oldest `backlog` issue `in-progress` and reads its latest spec and plan.
2. Resets the agent clone to a fresh `agent/issue-N` branch off `main`.
3. For each subtask, writes a task file (project rules + spec + the one subtask + its guides +
   its planned test cases + rules for the run) and runs the **local model** in a sandboxed Docker container that can only
   see the agent clone. Limit: 45 minutes.
4. Runs Unity's EditMode tests in batch mode. On failure, the compiler errors and failing tests
   go back to the local model for **one more try**. The retry tells it to check each failing test
   against the spec first: fix the test if its expected value is wrong, fix the code if the code
   is wrong, and leave working code alone. Planned test cases always count as right.
5. Still failing? **Claude Code** takes over that subtask (file edits only, no shell), and Unity
   checks again.
6. Still failing? It pushes the work in progress, labels the issue `needs-human`, and comments the
   errors.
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
effects. You draw the art; the builder does the Unity setup.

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
- Game scripts play animations through Animator parameters (`SetTrigger("Hop")`), and the plan
  spells out the same names in the script subtask and the builder subtask.
- Like scenes, **controllers and prefabs are only created if they don't exist yet**. After that,
  tweak them in the Editor freely; new art frames reach them automatically through the import.

**5. PR summary (`pr-summary.yml`, Claude on GitHub).** Starts when a PR from an `agent/` branch in
this repo opens. Claude checks the diff against the spec and plan and rewrites the PR description:
overview, what changed per subtask, decisions and why, **how to playtest in Unity**, and things to
check, including anything Claude had to take over.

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

### Safety rails

| Rail | Protects against |
|---|---|
| Spec and plan workflows only start for the repo owner | Strangers' issues spending your Claude quota (the repo is public) |
| PR summary only runs for this repo's own `agent/` branches | PRs from forks starting it |
| Ruleset "Protect main": PRs only, no force-push, no deletion | Anything, including an agent, pushing straight to `main` |
| `pre-push` hook in the agent clone | The orchestrator pushing anything but `agent/*` |
| Fine-grained token for the orchestrator (this repo only; code, issues, PRs) | A leak exposing your other repos or account settings |
| Local model runs in Docker with only the agent clone mounted | The model touching the rest of the laptop |
| Claude fallback limited to Read/Edit/Write tools | Shell commands from the fallback |
| Scene files only written by Unity (builders), never as text; builders skip existing scenes | Broken scenes, and generated scenes overwriting your polish |

---

## Deployment workflow

Every merge to `main` (an approved merge request) becomes a new live build with patch notes,
without any manual step.

```mermaid
sequenceDiagram
    participant You
    participant GH as GitHub Actions (deploy.yml)
    participant Rel as GitHub Releases
    participant VPS as VPS (Caddy + listener)
    participant P as Players

    You->>GH: Merge a PR into main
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
| Checkout | Full history and tags (needed for the patch notes), with Git LFS |
| Cache Unity Library | Restores Unity's import cache, which makes rebuilds much faster |
| Build WebGL | GameCI (`game-ci/unity-builder@v6`, image version 4, CLI pinned) activates a Unity Personal licence from the `UNITY_EMAIL` / `UNITY_PASSWORD` secrets, builds, and returns the seat |
| Zip the build | Packs `build/WebGL/to-the-top` into `webgl.zip` |
| Collect what changed | `scripts/patch-notes-input.sh` lists merged PRs, C# files and classes added, and package changes since the previous `build-*` tag |
| Claude writes the patch notes | Turns that list into readable patch notes (see below). Never blocks a deploy |
| Publish release | Creates release `build-N` with `webgl.zip` and the patch notes, marked latest |
| Notify the VPS | Sends a signed request to `https://game.amrap.tech/hooks/deploy`, retrying up to 5 times |

A first build takes about 20–25 minutes; later builds are faster thanks to the cache. If you merge
again while a build is running, the older build is cancelled and the newer one includes both
changes. The Actions minutes are free because the repo is public.

### Patch notes

Each release's description is its patch notes, covering **everything merged since the previous
build**:

| Section | Content |
|---|---|
| **Highlights** | What a player gets from this build, in 1–3 sentences |
| **New features** | Player-visible features in plain words |
| **Improvements and fixes** | Behaviour changes and bug fixes |
| **Under the hood** | Classes and systems added, refactors, pipeline and tooling changes |
| **Software and packages** | Unity packages added, updated or removed, with versions |
| **Merged pull requests** | Every PR in the build with its link, AI-built ones marked |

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

To fix forward instead, revert the bad PR on GitHub and merge the revert; that deploys like any
other merge.

### Server security

SSH accepts keys only (no passwords), and the `ufw` firewall allows only ports 22, 80 and 443.
The deploy listener's secret lives only in the server's `/opt/to-the-top/.env` and the GitHub
secret `DEPLOY_WEBHOOK_SECRET`.

---

## How to use it

### The daily loop

1. **Open an idea.** On GitHub: **Issues → New issue → Idea**. A few rough sentences are enough.
2. **Wait for the spec** (a few minutes). You get a GitHub notification because the comment comes
   from the `github-actions` bot.
3. **Approve or refine.** Add the label `approved`, or comment what to change and then `/refine`.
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
   - **Good:** merge the PR. The issue closes, and the new build is live at
     <https://game.amrap.tech> about 20 minutes later, with patch notes on the release.
   - **Small fix needed:** comment `@claude <what to fix>` on the PR. Claude pushes to the same
     branch (this uses Pro quota).
   - **Wrong direction:** close the PR, comment on the issue what you want instead, and add
     `approved` to re-plan.
8. **After merging:** `git switch main && git pull` in your own copy. Now and then, update the
   **Current state** section of `CLAUDE.md` (through a PR).

GitHub doesn't notify you about your own actions, and the orchestrator acts as you. So for
`in-review` and `needs-human`, check the issue labels or the orchestrator log rather than waiting
for a notification.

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

If Claude marks a spec **Size: L**, it suggests a split; open the parts as separate ideas.
Start new kinds of work with pure logic (Core plus tests) before Unity wiring and services.

### Adding animated art (Aseprite)

Nothing in the pipeline draws. You draw the frames; the pipeline does the rest: storing the file,
import, animation clips, Animator, prefab, physics, effects, and the code that plays the right
animation.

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

### Cheat sheet

| Task | Command |
|---|---|
| Watch the laptop work | `journalctl --user -u agent-orchestrator -f` |
| Run the orchestrator now | `systemctl --user start agent-orchestrator.service` |
| Pause the laptop side | `systemctl --user stop agent-orchestrator.timer` |
| Resume it | `systemctl --user start agent-orchestrator.timer` |
| When is the next check? | `systemctl --user list-timers agent-orchestrator.timer` |
| Run the tests yourself | `~/Unity/Hub/Editor/6000.3.29f1/Editor/Unity -batchmode -nographics -projectPath ~/Projects/to-the-top -runTests -testPlatform EditMode -testResults /tmp/results.xml -logFile -` (Editor closed) |
| Rebuild and redeploy without a merge | Actions → **Build and deploy WebGL** → **Run workflow** |
| Watch deploys on the server | `ssh root@game.amrap.tech 'cd /opt/to-the-top && docker compose logs -f deploy'` |
| Fetch the latest build by hand | `ssh root@game.amrap.tech 'cd /opt/to-the-top && docker compose exec deploy /app/fetch.sh'` |
| Pause the GitHub side | Actions tab → disable the workflows |

---

## Configuration and secrets

**GitHub repository secrets** (Settings → Secrets and variables → Actions):

| Secret | Used by | What |
|---|---|---|
| `CLAUDE_CODE_OAUTH_TOKEN` | refine, plan, pr-summary, claude, deploy | Claude subscription token (from `/install-github-app`) |
| `UNITY_EMAIL`, `UNITY_PASSWORD` | deploy | A **CI-only** Unity account with email + password login and no 2FA, used for the build's Personal licence |
| `DEPLOY_WEBHOOK_SECRET` | deploy | Shared secret for signing deploy notifications; must match the VPS's `.env` |

**Orchestrator settings** (`~/.config/agent-kit/env` on the laptop). Keep comments on their own
lines: systemd doesn't strip comments at the end of a line.

| Setting | Current value | Meaning |
|---|---|---|
| `AGENT_REPO` | `amrapstad/to-the-top` | Repo to work on |
| `GH_TOKEN` | fine-grained token | This repo only; Contents, Issues, Pull requests: read and write |
| `AGENT_WORKTREE` | `~/agent-work/to-the-top` | The agent's clone |
| `UNITY_PATH` | `~/Unity/Hub/Editor/6000.3.29f1/Editor/Unity` | Editor used for tests |
| `LLM_MODEL` | `openai/qwen3.6:35b` | Local model (served by Ollama) |
| `LOCAL_ATTEMPTS` | `2` | Local tries per subtask before Claude takes over |
| `AGENT_TIMEOUT_MIN` | `45` | Time limit per local attempt |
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
| A subtask fails although the code looks right | A planned test case expects the wrong value (the agent is told never to change one) | Fix the case in the plan: comment the right value and add `approved` to re-plan |
| Unity log: "another Unity instance is running" | The agent clone is open in the Editor | Close it; only ever open your own copy |
| Issue stuck on `needs-human` after a reboot | The run was interrupted | Read the comment, remove `needs-human`, add `backlog` |
| Every GitHub call fails under systemd | A comment at the end of a line in the env file | Put comments on their own lines |
| Deploy: activation "Invalid Credential" | Wrong CI password, a social (Google) login, 2FA on, or a new-device email waiting | Check the CI Unity account; update the secrets; rerun |
| Deploy: image "not found" | GameCI image version mismatch | Check `containerRegistryImageVersion` against Docker Hub's `unityci/editor` tags |
| Release published but the site didn't change | Notification failed, or the browser cached the page | Check the "Notify the VPS" step; fetch by hand (cheat sheet); hard-refresh |
| Patch notes are a raw list | Claude's notes step failed (often the Pro limit) | Edit the release text by hand if you want; the build itself is fine |

---

## Maintenance

- **Token expiry:** the orchestrator's fine-grained token expires on the date you chose. Make a
  new one (same settings) and replace `GH_TOKEN` in the env file.
- **Local model:** `qwen3.6:35b` (MoE, about 3B active parameters) runs at about 42 tokens/s on
  this laptop, almost all on the GPU. It was chosen in a benchmark on 2026-12-05 against
  `qwen3-coder:30b`, `qwen3.8:27b` and `qwen3-coder-next`: 6 C# tasks with hidden tests, where it
  was the only model to pass all 6 without the Claude fallback, and the fastest (28 min).
  To try another model, `ollama pull <model>` and change `LLM_MODEL`.
- **Pinned versions:** GameCI's CLI (`cliVersion`), image version, Caddy and Alpine are pinned on
  purpose. Bump them deliberately, one at a time, and watch the next build.
- **Unity guides:** `.agent/unity-guides/` is a snapshot of Unity's agent plugin. Refresh it by
  hand when the plugin updates.
- **Unity editor upgrades:** update the project, `UNITY_PATH`, the cheat-sheet paths, and check
  that GameCI publishes an image for the new version.
- **`CLAUDE.md` Current state:** update it as features land, so agents plan against what exists.
