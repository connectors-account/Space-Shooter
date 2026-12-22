### Space Shooter — Unity desktop project

A tiny, silent 2D Windows desktop game. A cyan triangle is the player, red squares are enemies, and yellow rectangles are shots. Built-in render pipeline; no imported art, sound, prefabs, packages from third parties, or web version.

#### Open and play (on your Windows computer)

1. Install **Unity 2022.3.62f1 LTS** through Unity Hub (the Unity download archive can add this version to Hub). A newer **2022.3 LTS** patch should also work, but has not been tested. Include Windows Build Support if Hub offers it for your installation. The project uses **Mono**, not IL2CPP.
2. In Unity Hub, choose **Add → Add project from disk**, select the `space_shooter` folder, and open it with that editor. Let Unity finish importing. Unity generates its normal settings, metadata and Library files on first open; they are intentionally not bundled.
3. Select **Space Shooter → Create or Open Game Scene**. This creates and saves one empty scene, adds it to Build Settings, configures a 960×540 resizable window, and includes the built-in shape shader in builds.
4. Press **Play**. Click the Game view if it does not have keyboard focus. No objects, references, scripts or colliders need to be attached by hand: the runtime creates everything.

The project uses Unity's built-in legacy keyboard API. The default is suitable. If you change Player Settings, keep **Other Settings → Active Input Handling** on **Input Manager (Old)** or **Both**. Do not switch to a URP/HDRP template.

#### Controls and rules

- **WASD / arrow keys:** move in any direction; diagonal movement is normalized.
- **Hold Space:** shoot upward.
- **R / Enter / Restart button:** restart after game over.
- **Esc:** quit the desktop executable (does not stop Unity Editor Play mode).
- Losing window focus pauses the simulation; returning resumes it.

Each destroyed enemy earns **10 points**. Enemies spawn above the screen and move straight down. Touching an enemy **or letting an enemy pass completely below the screen** ends the game. This is an endless score chase, with no win screen. Restart clears enemies, shots and score. The fixed 16:9 playfield is letterboxed when the window has another aspect ratio. Collision uses axis-aligned bounds, including the triangle ship's bounding rectangle, rather than pixel-perfect triangle collision.

#### Build the Windows x86-64 executable (on your Windows computer)

1. Exit Play mode, then choose **Space Shooter → Build Windows x86-64**.
2. Choose an empty output folder **outside `Assets`**, preferably outside the project. The command builds `StandaloneWindows64` using Mono and opens the resulting `SpaceShooter.exe` in Explorer. If Unity reports missing Windows platform support, install that support for this editor through Unity Hub and retry.
3. Run `SpaceShooter.exe`. Distribute the **whole output folder**, not just the EXE: retain its `_Data` folder, `UnityPlayer.dll`, Mono runtime folder and other generated dependencies.

Manual alternative after scene setup: **File → Build Settings → PC, Mac & Linux Standalone → Target Platform: Windows → Architecture: x86_64**, Switch Platform if necessary, then Build. Ensure `Assets/Scenes/Game.unity` is checked. Under Player Settings, the scripting backend should be **Mono**. These are Unity 2022.3 menu names.

#### Complete source

- `Assets/Scripts/GameModel.cs`: movement, spawning, shooting, collision, scoring, game-over and restart. No Unity dependency.
- `Assets/Scripts/SpaceShooterGame.cs`: automatic startup, camera, plain generated meshes, keyboard input, fixed-step simulation, HUD and restart button.
- `Assets/Editor/SpaceShooterSetup.cs`: empty-scene setup and Windows build menu. Editor-only code is excluded from players.
- `Tests/GameModelTests.cs`: standalone targeted tests for the gameplay rules; outside Assets so they do not ship with the game.

#### Validation scope

Unity Editor and a Windows runtime are not installed on the Linux authoring machine. **Unity compilation, visual rendering, input/UI play-testing and the Windows build have NOT been verified.** Likely integration points to check in Unity are shader inclusion, the editor-only serialized graphics setting, and legacy input configuration. No Windows executable is supplied.

The engine-independent gameplay rules were compiled with Mono with warnings treated as errors, and **all 16 targeted checks passed** on the Linux authoring machine. These checks cover movement, normalization, boundaries, shot timing, spawning, collision, scoring, game-over freezing, cleanup and repeated restarts. They do not validate Unity APIs. To rerun them from the project root on a machine with Mono:

```sh
mcs -warnaserror -out:/tmp/space-shooter-tests.exe Assets/Scripts/GameModel.cs Tests/GameModelTests.cs
mono /tmp/space-shooter-tests.exe
```

Before distributing your Windows build, check in Unity and then in the EXE: movement with both key sets, held shooting, visible downward enemies, +10 per hit, contact and escaped-enemy game overs, all three restart controls, window resize, focus loss, and Esc to exit. Verify repeated restarts do not retain old shots or scores.
