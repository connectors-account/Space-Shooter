### Space Shooter — Windows desktop Unity source

A small, silent top-down shooter made entirely from coloured geometric shapes. This is a Unity desktop project, not a website. **Source only: Unity compilation, scene import, rendering and Windows executable/runtime behaviour have not been verified here. No executable is included.**

### Open and run on your Windows PC

1. Install **Unity Hub** and **Unity 6.0 LTS, editor 6000.0.62f1**. This project pins a known published version, not a claim of the latest release. The [official release page](https://unity.com/releases/editor/whats-new/6000.0.62f1) offers installation through Hub. The build uses **Mono**, not IL2CPP; Visual Studio's C++/IL2CPP toolchain is not required for this configuration.
2. Download the project directory, extract it if packaged, then add the existing **space_shooter** folder in Unity Hub's Projects screen. Select the folder containing `Assets`, `Packages` and `ProjectSettings`; do not create a new URP project or select only `Assets`.
3. Open it using that editor version and wait for Unity to import and compile. Unity will generate its Library, package lock and any additional default settings files.
4. In the Project window, open **Assets/Scenes/Main.unity**. Press **Play** and click the Game view to give it keyboard focus. The camera, ship, bullets, enemies and interface are created automatically when the scene starts. No Inspector wiring, prefabs, tags, layers or colliders are needed.

Defaults: built-in render pipeline, legacy keyboard input, orthographic camera, a 960 × 720 window, Windows x64 and Mono. If changing templates/settings later, keep **Edit > Project Settings > Player > Other Settings > Active Input Handling** at **Input Manager (Old)** or **Both**; allow an editor restart if Unity requests it. Keep the built-in render pipeline for the included shader.

### Controls and rules

- **WASD / arrow keys:** move the cyan triangle, including diagonally.
- **Hold Space:** fire yellow bullets upward.
- **Red rectangles:** one enemy type, spawning at the top and moving straight down.
- **Score:** 10 points per enemy destroyed by a bullet.
- **Game over:** an enemy touches your ship or escapes through the bottom. The game freezes and displays the final score.
- **R / Enter / Restart button:** start a fresh run after game over.
- **Esc:** quit the built executable. In the Unity Editor, stop with the Play button instead.
- Losing window focus suspends movement and spawning until you return.

This is an endless score-chasing game, with no win screen, audio, sprite assets or extra systems. Collision is computed in code using swept rectangles, including relative movement; no Unity physics configuration is required. The ship uses a rectangular collision envelope around its triangle.

### Build the Windows executable on your Windows PC

**Shortest route:** with the project open and no Console errors, select **Space Shooter > Build Windows x64** from the Editor's menu bar. Choose an empty output folder outside `Assets`, such as a `SpaceShooterBuild` folder on your Desktop. The script registers Main.unity, selects Windows x64, sets Mono and windowed mode, and calls Unity's build pipeline. On success it reveals **SpaceShooter.exe**. On failure it reports the result in the Console; compilation/build errors must be resolved there before a working build can be claimed.

**Standard Unity 6 UI (alternative):**

1. Open **File > Build Profiles** (not the older Build Settings window).
2. Click **Add Build Profile**, select **Windows**, then **Add Build Profile**. If the platform is unavailable, select **Install with Unity Hub**, install the requested support, and return to the Editor.
3. Select the Windows profile and click **Switch Profile** if it is not active.
4. In **Scene List**, keep `Assets/Scenes/Main.unity` enabled. It is already registered in this project; if you enable a profile-specific scene-list override, include Main there too.
5. Set **Architecture = Intel 64-bit**. In **Player Settings > Other Settings > Configuration**, set **Scripting Backend = Mono**. Leave **Create Visual Studio Solution** disabled to produce the player directly.
6. Click **Build** and choose an empty output folder outside `Assets`.

Open `SpaceShooter.exe` on Windows. **Distribute the entire output folder**, including `SpaceShooter_Data`, `UnityPlayer.dll`, `MonoBleedingEdge` and any other generated support files, not just the `.exe`.

An optional **Space Shooter > Recreate Main Scene** command replaces Main.unity with a fresh minimal scene after confirmation. It is not required for initial setup and will overwrite scene edits if confirmed.

### Exact source/configuration files

- `Assets/Scripts/SpaceShooterGame.cs` — complete runtime game, shapes, camera, controls, swept collision, score, UI and restart.
- `Assets/Editor/SpaceShooterSetup.cs` — scene recreation and Windows x64 build menu commands; excluded from the player by its Editor folder.
- `Assets/Resources/Shape.shader` — unlit colour shader, explicitly loaded from Resources so it is included in the build.
- `Assets/Scenes/Main.unity` — scene containing the game component with its script reference already assigned.
- `Assets/Editor.meta`, `Assets/Resources.meta`, `Assets/Scenes.meta`, `Assets/Scripts.meta` — folder metadata.
- `Assets/Editor/SpaceShooterSetup.cs.meta`, `Assets/Resources/Shape.shader.meta`, `Assets/Scenes/Main.unity.meta`, `Assets/Scripts/SpaceShooterGame.cs.meta` — asset metadata and stable GUIDs.
- `Packages/manifest.json` — only built-in IMGUI, legacy input and text-rendering module dependencies.
- `ProjectSettings/ProjectVersion.txt` — pinned editor version.
- `ProjectSettings/ProjectSettings.asset` — minimal player defaults, including legacy input and Mono.
- `ProjectSettings/EditorBuildSettings.asset` — enabled Main scene.
- `checks/check_source.py`, `checks/requirements.txt` — optional source-only checks; not needed to open or build the game.
- `VALIDATION.md` — exact check results and outstanding Unity/Windows verification.
- `.gitignore` — excludes Unity caches and build outputs.
- `README.md` — this guide.

### Verification boundary

Only targeted source checks were run on the Linux authoring machine. A C# syntax parser is **not** the Unity compiler; it does not resolve Unity APIs, import scenes, compile shaders or execute gameplay. See **VALIDATION.md** for the checks actually run. Unity was not installed or launched and no Windows runtime was attempted.

When opening the project on Windows, check the Console, then exercise movement at all edges, holding Space, a bullet hit (+10), a ship hit, an enemy escaping, keyboard/button restart (score 0 and cleared enemies/bullets), focus loss/return and exiting the built executable. These are checks still to perform, not reported passes.

### Official version/UI references

- [Unity 6000.0.62f1 release](https://unity.com/releases/editor/whats-new/6000.0.62f1)
- [Unity 6: Create a build from the Editor / Build Profiles](https://docs.unity3d.com/6000.0/Documentation/Manual/BuildSettings.html)
- [Unity 6: Create and manage build profiles](https://docs.unity.com/en-us/engine/6000.0/manual/building-and-publishing/build-settings/create-build-profile)
- [Unity 6: Windows build settings reference](https://docs.unity3d.com/6000.0/Documentation/Manual/WindowsStandaloneBinaries.html)
- [Unity 6: PlayerSettings.SetScriptingBackend](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/PlayerSettings.SetScriptingBackend.html)
