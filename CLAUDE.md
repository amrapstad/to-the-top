# Project rules for AI agents

Read by Claude (every workflow run) and pasted into every local-agent task. Keep it short:
it is read on every run and costs tokens each time.

## The game
2D indie game in Unity 6 (Universal 2D template). Simple animation, simple game logic.
Players log in with username + password, have their own cloud save, and share one high-score board.

## Folder map
- `Assets/Scripts/Core/`      plain C# game logic. No MonoBehaviour. Assembly: `Game.Core`
- `Assets/Scripts/Unity/`     thin MonoBehaviours that wire Core to scenes. Assembly: `Game.Unity`
- `Assets/Scripts/Services/`  Unity Gaming Services wrappers (auth, cloud save, leaderboard) behind interfaces
- `Assets/Tests/EditMode/`    NUnit tests for Core. Assembly: `Game.Tests.EditMode`
- `Assets/Editor/`            Editor-only tools, never in builds. Assembly: `Game.EditorTools`
  (namespace `Game.EditorTools.*`). Scene builders live in `Assets/Editor/SceneBuilders/`,
  asset builders (prefabs, animation, effects) in `Assets/Editor/AssetBuilders/`.
- `Assets/Art/<Category>/`     art (`.aseprite`, one tag per animation, or one untagged frame for a still
  image), drawn by the human or generated and approved in the art stage. Categories: Characters, Enemies,
  Pickups, Effects, Props, UI. Attached and generated art is stored here by the pipeline.
- `art-src/`                  generated art's sources: `style.json` (palette, style rules), `generators/<Name>.py`
  (draws one asset with `scripts/pixelart.py`). Only the art stage changes these.
- `Assets/Scenes/`, `Assets/Prefabs/`, `Assets/Animation/`  owned by the human; new ones may come from a builder
- `.agent/notes/`             implementation notes per issue (append, don't rewrite)
- `.agent/guides/`            the game's own layering and particle guidelines (below)

## Rules
- New logic goes in Core with an EditMode test. Keep MonoBehaviours under ~50 lines.
- Never write `.unity`, `.prefab`, `.asset`, `.controller`, `.anim` or `.meta` files as text. Only Unity writes them.
- New scenes come from **builder** scripts: `Assets/Editor/SceneBuilders/<Name>Builder.cs` with
  `public static void Build()`, using `SceneBuilderKit` (it knows this project's Input System, font
  and camera setup). The pipeline runs Build() in Unity batch mode. Builders only create scenes that
  don't exist yet (`BuildSceneIfMissing`); never change existing scenes. To apply a builder change to an
  existing scene, the owner uses Tools > Rebuild Scene (`RebuildSceneMenu`); agents never call it. A new
  builder adds one entry and menu item there. Other Editor work is a manual step.
- Animated prefabs come from **asset builder** scripts: `Assets/Editor/AssetBuilders/<Name>Builder.cs` with
  `public static void Build()`, using `AnimationBuilderKit` (Aseprite import, Animator Controller, prefab,
  particle effects). Clips are named exactly like the Aseprite tags. Builders only create assets that don't
  exist yet. Scripts drive animation through Animator parameters (`SetTrigger`, `SetFloat`), never by clip.
- Every visible element has a source in the spec's **Visuals** table: Built-in UI, Built-in tools
  (particles, shapes, colors), Your art / Generate (an `.aseprite` file in `Assets/Art`), or Needs art
  (`AnimationBuilderKit.AddPlaceholderVisual` / `PlaceholderSprite`, tinted). Follow it; never draw art in code
  outside the art stage. Still images use `ImportStaticSprite`.
- Login, saves and high scores use only Unity Gaming Services packages
  (`com.unity.services.authentication`, `com.unity.services.cloudsave`, `com.unity.services.leaderboards`).
  Never store or hash passwords yourself.
- Code against the interfaces in Services (`IAuthService`, `ISaveService`, `ILeaderboardService`);
  tests use fakes.
- C# style: PascalCase types and methods, `_camelCase` private fields, one class per file,
  file name = class name, namespace = `Game.<Folder>`.
- Use `UnityEngine.Random` only in Unity/; Core takes an injected `System.Random` or seed so tests are deterministic.
- No new packages without saying so in the notes.

## Layering and effects
Read `.agent/guides/layering.md` before placing art or scene objects, and `.agent/guides/particles.md`
before adding effects. Sorting orders come only from `Game.Core.SortingOrders`; floor-tier art is shown at
scale 1 with its pivot at the feet; effects reuse the `AtmosphereKit` presets, never rotate pixel sprites.

## Unity guides
`.agent/unity-guides/` holds Unity's official guidance (UGS login/cloud save/leaderboards, 2D physics, UI).
`.agent/unity-guides/README.md` says which file covers what. Read the matching guide before writing that
kind of code, and follow its C# API advice over your own memory. Skip its Editor/CLI steps.

## Current state
(Update this section as the game grows: main systems, scenes, what is done.)
- Nothing implemented yet.
