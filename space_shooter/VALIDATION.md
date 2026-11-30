### Source validation

**Result: 15/15 source checks passed.**

These checks ran on the Linux authoring machine. They are not Unity compilation, scene import, shader compilation, a Windows build or gameplay verification.

| Check | Result | Scope |
|---|---|---|
| C# syntax: Assets/Editor/SpaceShooterSetup.cs | PASS | Tree-sitter syntax parse only; no Unity API/type resolution. |
| C# syntax: Assets/Scripts/SpaceShooterGame.cs | PASS | Tree-sitter syntax parse only; no Unity API/type resolution. |
| C# source inventory | PASS | One runtime script and one editor-only setup/build script. |
| Package manifest | PASS | Valid JSON; only the three intended built-in modules. |
| Editor version | PASS | Pinned to 6000.0.62f1. |
| Asset metadata | PASS | 8 metadata files; valid unique GUIDs; missing metadata: []. |
| Scene script wiring | PASS | Main scene references the actual runtime script GUID. |
| Scene local references | PASS | All local file IDs resolve; GameObject, Transform, game component and SceneRoots exist. Not a Unity import test. |
| Enabled build scene | PASS | Build settings contain the enabled Main scene and matching asset GUID. |
| Desktop player defaults | PASS | Source specifies legacy input, Mono and a 960 x 720 window. |
| Shader resource wiring | PASS | Shader resource path, colour property, entry points and brace count checked; shader NOT compiled. |
| Windows build command | PASS | Explicit Windows host guard, x64 target, Mono backend and build-result handling present. |
| Requested gameplay source paths | PASS | Movement, shooting, downward enemies, collision, scoring, both loss paths, restart and dt clamp present; not behavioural execution. |
| No unfinished implementation markers | PASS | No TODO/FIXME/NotImplementedException markers in shipped code. |
| No sound or web implementation | PASS | No audio components/assets, HTTP client or WebGL target in shipped source. |

### Not verified

- Unity C# compiler/API compatibility and asset/scene import.
- Shader compilation and rendered appearance.
- Movement, collision, score, game-over, focus handling and restart in a running player.
- Windows executable build, launch and exit.

Unity was not installed or launched. No Windows runtime, web deployment or GPU game test was attempted. This deliverable is source, not a verified executable.

### Reproduce the source checks

```text
python -m pip install -r checks/requirements.txt
python checks/check_source.py
```

See README.md for Windows Unity setup/build steps and the manual smoke-test checklist.
