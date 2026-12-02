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
- `Assets/Scenes/`, `Assets/Prefabs/`, `Assets/Art/`  human-edited in the Editor only
- `.agent/notes/`             implementation notes per issue (append, don't rewrite)

## Rules
- New logic goes in Core with an EditMode test. Keep MonoBehaviours under ~50 lines.
- Never hand-edit `.unity`, `.prefab`, `.asset` or `.meta` files. Describe Editor work as manual steps.
- Login, saves and high scores use only Unity Gaming Services packages
  (`com.unity.services.authentication`, `com.unity.services.cloudsave`, `com.unity.services.leaderboards`).
  Never store or hash passwords yourself.
- Code against the interfaces in Services (`IAuthService`, `ISaveService`, `ILeaderboardService`);
  tests use fakes.
- C# style: PascalCase types and methods, `_camelCase` private fields, one class per file,
  file name = class name, namespace = `Game.<Folder>`.
- Use `UnityEngine.Random` only in Unity/; Core takes an injected `System.Random` or seed so tests are deterministic.
- No new packages without saying so in the notes.

## Unity guides
`.agent/unity-guides/` holds Unity's official guidance (UGS login/cloud save/leaderboards, 2D physics, UI).
`.agent/unity-guides/README.md` says which file covers what. Read the matching guide before writing that
kind of code, and follow its C# API advice over your own memory. Skip its Editor/CLI steps.

## Current state
(Update this section as the game grows: main systems, scenes, what is done.)
- Nothing implemented yet.
