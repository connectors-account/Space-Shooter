### Space Shooter — Unity desktop source

A minimal 2D Windows game: cyan player, yellow shots, red falling enemies, score, game-over and restart. Only flat rectangles made from Unity's built-in white texture; no imported sprite art, sound, prefabs, third-party packages or extra game systems.

#### Requirements

- Unity **6.0 LTS, 6000.0.65f1** (the version pinned in this project), installed through Unity Hub with an activated Unity license.
- For the simplest build workflow, use the **Windows Unity Editor** on a supported Windows computer. This project builds **Windows x86-64 with Mono**, not IL2CPP; Visual Studio's C++ toolchain is not required for this Mono build. If Windows support is unavailable, install the editor's Windows build support through Hub.
- Built-in render pipeline and **Input Manager (Old)**. These settings are supplied/configured by this project. Do not convert it to URP or enable only the new Input System. No input axes need configuring: keys are read directly.

#### Open and play — on your Windows computer

1. Download/copy the whole `space_shooter` folder. Add that existing project in Unity Hub and open it with the version above. Do not create a template project or copy only the scripts.
2. Wait for import and compilation. The editor script automatically creates `Assets/Scenes/Game.unity` on first import. If necessary, run **Space Shooter > Set Up Game**.
3. Open `Assets/Scenes/Game.unity` in the Project window and press **Play**. Click the Game view to give it keyboard focus. The scene is intentionally empty in edit mode; the camera, shapes and UI are created when play starts.

#### Controls and rules

- **WASD / arrow keys:** move within the lower half of the playfield.
- **Hold Space:** shoot upward. Destroying an enemy awards **10 points**.
- An enemy touching your ship **or escaping below the bottom** ends the game. Survive and score as long as possible; there is no separate win screen.
- **R / Enter**, or the on-screen **Restart** button: restart after game-over.
- **Escape:** quit the built desktop app (does not exit Editor Play mode).

#### Build the Windows executable — on your Windows computer

1. Leave Play mode, then choose **Space Shooter > Build Windows (64-bit)**.
2. The action sets Mono, selects the generated scene, targets Windows x86-64 and writes `Builds/Windows/SpaceShooter.exe` relative to the project folder. A successful build is explicitly reported in the Unity Console; errors are reported there too.
3. Run `SpaceShooter.exe` on Windows. When sharing it, copy/zip the **entire `Builds/Windows` folder**, including the `_Data` folder and Unity DLLs, not just the `.exe`.

If a platform switch interrupts the first build, let Unity finish switching/compiling and invoke the build action again. Unity 6's normal build window is **File > Build Profiles**; the custom menu above avoids manually configuring a profile.

#### Source map

- `Assets/Scripts/ShooterModel.cs`: plain-C# fixed-step gameplay, swept AABB collision detection, score and reset. Sweeps account for both objects' motion and resolve hits chronologically; no physics layers or trigger wiring are needed.
- `Assets/Scripts/ShooterGame.cs`: runtime bootstrap, keyboard input, rectangle rendering, score/game-over UI and restart.
- `Assets/Editor/ShooterProject.cs`: automatic empty-scene creation and Windows build menu.
- `Tests/ModelTests.cs`: standalone gameplay tests, outside `Assets` so they are not shipped in the game.

#### Verification and remaining checks

On the Linux authoring machine, the actual `ShooterModel.cs` compiled with Mono's C# compiler with warnings treated as errors, and **18 model tests passed**. These cover movement/normalization/bounds, stopping, firing cadence, spawning/falling, swept/edge/overlap collisions, nearest-hit ordering, scoring without duplicate awards, both loss conditions, frozen game-over, offscreen cleanup, 100 resets and timestep limits. JSON and shell syntax checks also passed.

**Unity is not installed on that machine. The Unity-dependent scripts, project import, rendering, keyboard/UI integration, Windows build and executable have NOT been compiled or run in Unity/Windows. No `.exe` is included.** The main remaining integration risks are Unity's first-import settings/scene generation and actual player rendering/input; the model tests do not validate those APIs.

Before distributing a build, check in Unity and then Windows: move with both key sets, hold Space, confirm ten-point kills, collide with an enemy, let one escape, restart using both the button and keys, resize the window, and quit with Escape. Confirm the Console contains no errors.

To rerun the model checks on a Linux/macOS machine with `mcs` and `mono` installed, run `bash Tests/run-model-tests.sh` from the project folder. This tests the model, not Unity integration.

Official references: [pinned editor release](https://unity.com/releases/editor/whats-new/6000.0.65f1), [Build Profiles](https://docs.unity.com/en-us/engine/6000.0/manual/building-and-publishing/build-settings/build-profiles-reference), [BuildPipeline.BuildPlayer](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/BuildPipeline.BuildPlayer.html), [scripting backend API](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/PlayerSettings.SetScriptingBackend.html), [legacy input module](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/UnityEngine.InputLegacyModule.html).
