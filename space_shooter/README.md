# Space Shooter

A small **Windows desktop Unity game**, not a web app. Cyan ship, red enemies, yellow shots; built-in rectangular shapes and colors only. **No sound**, audio components, external art, prefabs, or third-party packages.

### Open and play on your Windows PC

1. Install **Unity Hub** and **Unity 6.0 LTS, editor 6000.0.62f1**. This is the project's pinned baseline, not a claim that it is the newest patch. Use the [official release page](https://unity.com/releases/editor/whats-new/6000.0.62f1) to install this exact version via Hub. Complete Unity's license activation if requested.
2. Copy the complete `space_shooter` folder from this deliverable to your PC. Keep `Assets`, `Packages`, and `ProjectSettings` together. Do **not** create a new template project or copy only the scripts.
3. In Hub, select **Projects → Add → Add project from disk**, then choose the `space_shooter` root folder (not `Assets`). Open it with **6000.0.62f1** and let Unity finish importing. Unity generates its normal local cache and any omitted default settings on first open.
4. In Unity's Project window, double-click **Assets/Scenes/Main.unity**. Press the editor's **Play** button, then click the **Game** tab to give it keyboard focus. The game starts immediately. No Inspector wiring is required.

### Controls and rules

| Action | Control |
| --- | --- |
| Move | WASD or arrow keys |
| Fire repeatedly | Hold Space |
| Restart after game over | R, Enter, or the Restart button |
| Quit executable / stop editor play mode | Escape |

Destroy each enemy for **10 points**. There is one enemy type: it spawns above the screen and moves straight down. Contact with an enemy, **or allowing an enemy to escape through the bottom**, ends the run. There are no lives, levels, upgrades, or win screen; survive and increase your score. Restart resets everything. Losing window focus pauses gameplay until you return. The playfield stays 4:3 with letterboxing when resized; the default window is 960 × 720.

### Build a Windows executable on your Windows PC

1. Exit Play mode. Select the project's custom menu **Space Shooter → Build Windows EXE**.
2. Choose a separate, empty output folder, such as `SpaceShooterBuild` outside the project. The helper builds the included Main scene for **Windows x86-64**, using **Mono**, in windowed mode. No Visual Studio/IL2CPP setup is required for this Mono build. If the helper reports missing Windows build support, install the matching support component for this editor through **Hub → Installs → editor menu → Add modules**, then reopen the project and retry.
3. Wait for **Build succeeded**, then run `SpaceShooter.exe` from that output folder. Share the **entire output folder**, including `UnityPlayer.dll`, `SpaceShooter_Data`, and any other generated runtime files—not just the EXE.

The custom menu avoids manual platform/profile and scene-list setup. Unity 6's standard build window is called **Build Profiles**, not the older **Build Settings**. This project already includes Main in its build scene list.

### Code map

- `Assets/Scripts/GameSimulation.cs` — engine-independent movement, spawn/fire timers, substepped rectangle collisions, scoring, loss, and restart.
- `Assets/Scripts/GameController.cs` — keyboard controls, camera, colored shape rendering, score/game-over UI, focus handling, and view cleanup.
- `Assets/Editor/WindowsBuild.cs` — Windows executable build menu (editor-only).
- `Assets/Scenes/Main.unity` — ready-to-open scene containing the controller; all visuals and UI are created at runtime.
- `Tests/SimulationTests.cs` — standalone C# checks; outside Assets and excluded from the game.

### Verification and limits

**Verified here:** the gameplay simulation and its test harness compiled under Mono with warnings treated as errors; **15 checks passed**. They cover initial state, movement/stop, normalized diagonal speed, all four boundaries, shot timing, bullet cleanup, spawn/motion, scoring/removal, single-hit behavior, fast-shot collision, collision loss/freeze, escape loss, restart, time-input handling, and repeatable spawn reset. Asset GUID references, scene/build wiring, package JSON, and project structure are checked separately.

**Not verified:** Unity import/compilation, actual rendering, keyboard/UI behavior in Play mode, or Windows build/runtime. The Unity Editor and Windows runtime are unavailable on this Linux VM. Mono simulation tests are **not** Unity compilation or playtesting. The remaining risk is Unity-specific import/API/settings behavior; open the project and check the Console before building.

Optional simulation-only rerun from the project root on a machine with Mono installed:

```sh
mcs -warnaserror -out:/tmp/space-shooter-tests.exe Assets/Scripts/GameSimulation.cs Tests/SimulationTests.cs
mono /tmp/space-shooter-tests.exe
```

For the first Unity check: move in every direction, hold Space, shoot an enemy and confirm +10, deliberately collide or let an enemy escape, then restart with both the button and R. Resize the window and switch focus away/back. Finally repeat in the built Windows executable.

### Official references

- [Unity 6000.0.62f1 release](https://unity.com/releases/editor/whats-new/6000.0.62f1)
- [Hub: manage existing projects](https://docs.unity.com/en-us/hub/project-manage)
- [Unity 6 build profiles](https://docs.unity3d.com/6000.0/Documentation/Manual/BuildSettings.html)
- [Windows build output and required files](https://docs.unity3d.com/6000.0/Documentation/Manual/WindowsStandaloneBinaries.html)
