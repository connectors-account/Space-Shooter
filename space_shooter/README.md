### Space Shooter — Unity Windows desktop game

A minimal, silent arcade shooter in C#. Cyan player ship, red descending enemies, yellow bullets, an orthographic camera, score, and game over with restart. All visuals use Unity cubes and solid-colour materials. No downloaded assets, packages, sound, browser, or web server.

**Delivery:** import-ready `Assets`, not an already-generated Unity project or Windows executable. Target: **Unity 6.0 LTS (6000.0), Built-In Render Pipeline**, Windows x86_64. Use a new project so setup does not change another game's settings.

### Open and play

1. On your **Windows machine**, use Unity Hub to create a Unity 6.0 project using **3D (Built-In Render Pipeline)**, not Universal 3D or HDRP.
2. Copy this download's `Assets/SpaceShooter` folder into that project's `Assets` folder. Wait for Unity to import the scripts. Unity generates the `.meta` files automatically.
3. In **Edit > Project Settings > Player > Other Settings > Configuration**, set **Active Input Handling** to **Input Manager (Old)** or **Both**. Restart the Editor if prompted.
4. Select **Tools > Space Shooter > Create Game Scene**. Then press **Play** and click the Game view to give it keyboard focus.

No dragging components or Inspector wiring is required. The menu creates and saves `Assets/SpaceShooter/SpaceShooter.unity` and three materials, assigns references, sets a resizable 960 × 600 window, and makes this the only build scene. Re-running it asks before replacing the generated scene. The source folder alone is not something to open directly through Unity Hub.

### Controls and rules

- **WASD / arrow keys:** move. **Hold Space:** shoot.
- Each destroyed enemy scores **10 points**.
- Touching an enemy **or letting one pass the bottom edge** ends the game.
- **R** or the **Restart** button starts a fresh run after game over.
- **Esc:** quit the desktop executable (does not exit Unity Editor Play mode).
- Losing window focus freezes gameplay; click back to continue.

This is an endless score game, with one enemy type and no separate win condition, upgrades, levels, or sound. Collision is handled by the C# simulation, not Rigidbody components.

### Build Windows x86_64

On your **Windows machine**, after creating the scene:

1. Open **File > Build Profiles**. **Add Build Profile > Windows > Add Build Profile**, then **Switch Profile** if it is not already active. If Windows support is unavailable, use the offered **Install with Unity Hub** action.
2. Set **Architecture: Intel 64-bit** (x86_64, not Arm64). In **Player Settings > Other Settings > Configuration**, use **Scripting Backend: Mono** for the simplest build; IL2CPP is not required.
3. In the profile's scene list, confirm the generated `SpaceShooter` scene is enabled and is the only included scene. Setup populates the global build scene list; also check the active profile if it uses its own scene list.
4. Click **Build**, choose a separate folder such as `Builds/Windows`, and run the resulting `.exe`. Share the **entire build output folder**, including the matching `_Data` folder, Unity DLLs and any runtime folders, not the `.exe` alone.

### Complete source

- `Assets/SpaceShooter/ShooterSimulation.cs` — movement, spawning, shooting, swept bullet collisions, score, loss and reset. No Unity dependency.
- `Assets/SpaceShooter/SpaceShooter.cs` — keyboard input, fixed-step driver, cube visuals, camera viewport and on-screen UI.
- `Assets/SpaceShooter/Editor/SpaceShooterSetup.cs` — one-click scene and material creation; excluded from player builds by its `Editor` folder.
- `Tests/SimulationTests.cs` — standalone checks; keep this outside Unity's `Assets` folder.

### What was tested

On the **Linux development machine**, the real `ShooterSimulation.cs` and its test harness compiled with Mono C# (`mcs -warnaserror`). **23 simulation checks passed**, covering movement speed, immediate stopping, diagonal normalization, four bounds, firing cooldown, bullet cleanup, spawning/descent, bullet hits/misses, single-hit scoring, ship collision, escaped-enemy loss, frozen game-over state, reset/re-fire, idle loss, and invalid/large time steps.

**Not tested:** Unity import or Unity compilation of the two engine/editor scripts, the scene-generation menu, rendering/UI, actual keyboard/window interaction, or a Windows build/executable. Unity is not installed on this Linux machine. Logic-test success is not a substitute for Unity Play mode or Windows runtime testing. No executable is included.

To repeat the logic checks on a Linux machine with Mono installed, from the download root:

```sh
mcs -warnaserror -out:/tmp/SpaceShooterTests.exe Assets/SpaceShooter/ShooterSimulation.cs Tests/SimulationTests.cs
mono /tmp/SpaceShooterTests.exe
```

Before sharing a Windows build, check Play mode for compile errors, move and shoot, verify both loss conditions, restart via R and the button, resize the window, and repeat in the executable. The main configuration dependencies are Built-In rendering and legacy input being enabled as described above.

### Official Unity 6.0 references

Setup/build instructions were checked against these version-specific Unity pages:

- [Create and manage build profiles](https://docs.unity3d.com/6000.0/Documentation/Manual/create-build-profile.html) — File > Build Profiles, adding and switching profiles.
- [Build from the Editor](https://docs.unity3d.com/6000.0/Documentation/Manual/BuildSettings.html) — scene management and build configurations.
- [Windows build settings](https://docs.unity3d.com/6000.0/Documentation/Manual/WindowsStandaloneBinaries.html) — Intel 64-bit architecture and Windows build outputs.
- [Windows Player settings](https://docs.unity3d.com/6000.0/Documentation/Manual/playersettings-windows.html) — Active Input Handling and Mono/IL2CPP.
- [GraphicsSettings.defaultRenderPipeline](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Rendering.GraphicsSettings-defaultRenderPipeline.html) — Built-In pipeline detection used by setup.
