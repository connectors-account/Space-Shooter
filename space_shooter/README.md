### Space Shooter — Unity Windows desktop project

A tiny 2D game targeting **Unity 2022.3.62f1 LTS**, the built-in render pipeline, legacy keyboard input and the **Windows x86_64 / Mono** player. No external art, sound, plugins or scene wiring. Not a web app.

#### Open and play

1. On your Windows computer, install Unity Hub and **Unity 2022.3.62f1** from the [official release page](https://unity.com/releases/editor/whats-new/2022.3.62f1). Include Windows Build Support (Mono) if Hub offers it separately; it is normally included with the Windows editor. IL2CPP support is not needed.
2. Extract/download the complete `space_shooter` folder. In Hub choose **Add / Add project from disk** and select that folder (the one containing `Assets`, `Packages` and `ProjectSettings`), not an individual script. Open it with the stated editor version and wait for import/compilation.
3. Open `Assets/Scenes/Main.unity`, press **Play**, then click the **Game** view for keyboard focus. The camera, coloured rectangles and HUD appear at runtime. The edit-mode scene intentionally contains only the game controller.

| Control | Action |
| --- | --- |
| WASD or arrow keys | Move in four directions; diagonals have equal speed |
| Hold Space | Fire repeatedly |
| R / Enter, or Restart button | Start a fresh game after game over |
| Escape | Quit the built desktop application (does not stop Editor Play mode) |

Destroy red enemies for **10 points each**. An enemy touching the cyan player **or reaching the bottom** ends the game. There is one descending enemy type, no sound and no win screen: survive and improve your score. Restart resets score, enemies, bullets and spawn timing. Losing window focus suspends gameplay; returning does not catch up elapsed background time.

#### Build a Windows executable

Do these steps **in Unity on your Windows computer**:

1. Open **File > Build Settings**. Select **PC, Mac & Linux Standalone**, set **Target Platform: Windows** and **Architecture: Intel 64-bit** (x86_64), then click **Switch Platform** if available.
2. Choose **Space Shooter > Build Windows x86_64**. This included menu sets the Mono backend, uses `Main.unity`, and builds a resizable 960 × 600 windowed player into **`Builds/Windows/SpaceShooter.exe`**. Wait for the Console success message; errors are reported, not silently ignored.
3. Run that executable on Windows. Distribute the **entire `Builds/Windows` folder**, including `SpaceShooter_Data`, `UnityPlayer.dll`, Mono runtime files and any other generated files — not the `.exe` alone.

Manual alternative: the Main scene is already enabled in **Scenes In Build**. In **Player Settings > Other Settings > Configuration**, select **Scripting Backend: Mono** and keep **Active Input Handling: Input Manager (Old)**. Under **Resolution and Presentation**, use Windowed mode. Click **Build**, choose a Windows output folder and name the executable `SpaceShooter.exe`. Do not select WebGL or Create Visual Studio Solution. Building the normal Mono player in Unity does not require a separate Visual Studio C++ build.

#### Small source layout

- `Assets/Scripts/SpaceShooter.cs`: complete game, runtime sprites/camera, input, movement, spawning, AABB collisions, score, HUD and restart.
- `Assets/Editor/WindowsBuild.cs`: optional Windows build menu; editor-only, not shipped in the game.
- `Assets/Scenes/Main.unity`: initial scene with the controller already attached.
- `Packages/manifest.json`: only the built-in IMGUI and legacy input modules.
- `ProjectSettings`: editor version, initial player settings and enabled build scene. Unity generates remaining default settings and its local Library on first import.

Collision uses axis-aligned rectangles in the game script, not Rigidbody2D callbacks. Movement is split into steps of at most 1/120 second; this keeps the stated speeds below the distance needed to pass through a hitbox. Small decorative markings are not separate hitboxes. Frame catch-up is capped at 0.1 second to avoid a large jump after a stall. There are no inspector fields to fill in.

#### Verification and limits

Checked on the Linux authoring machine: C# syntax parsing, JSON/YAML parsing, scene/component/script GUID links, enabled build scene, editor version, input/module settings, build target consistency and collision-step bounds. **These are static checks, not a C# compile or Unity test.**

**Not verified:** Unity import, Unity API compilation, rendering, play mode, keyboard behavior in a running player, or a Windows executable build. No Unity editor or Windows runtime was installed or run here, and no `.exe` is included. The project is source ready for import, not a claimed tested binary.

After import, confirm the Console has no errors; test movement, held fire, score increments, both game-over conditions and repeated restarts. Build on Windows and repeat those checks in the executable, including Escape and window focus. This remains the final runtime acceptance step.

Version-specific instructions and API choices were checked against Unity's [2022.3 Windows build manual](https://docs.unity3d.com/2022.3/Documentation/Manual/WindowsStandaloneBinaries.html), [BuildPipeline.BuildPlayer API](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/BuildPipeline.BuildPlayer.html) and [PlayerSettings.SetScriptingBackend API](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/PlayerSettings.SetScriptingBackend.html). Documentation verification does not substitute for running the editor.
