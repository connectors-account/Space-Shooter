### Space Shooter — Unity / Windows desktop

Minimal 2D C# game: cyan player, yellow bullets, one red enemy type, score, game over and restart. No external art, sound, packages from third parties, or manually wired objects. Rendering uses solid-colour generated squares; collision and movement run in a fixed-step C# model, without Unity physics.

#### Open and play (on your Windows computer)

1. Install **Unity Hub** and **Unity Editor 2022.3.62f3 (2022.3 LTS)**. The Windows Editor includes Windows Mono build support; no IL2CPP module is required. The project uses the built-in render pipeline and Mono backend, not URP or IL2CPP. This project targets this specific 2022.3 patch; it does not claim compatibility with every newer Unity version.
2. Download the complete `space_shooter` directory. In Hub choose **Add → Add project from disk**, select that directory (the folder containing `Assets`, `Packages` and `ProjectSettings`), and open with that Editor version. Do not create a new template project or import only the scripts.
3. Wait for the first import and script compilation. Open `Assets/Scenes/Main.unity`, then press **Play** and click the Game view to give it keyboard focus. The camera, player, enemy visuals and HUD are created automatically. The game starts immediately.

The editor script automatically applies the scene list, 1280×720 resizable window, legacy keyboard input, Mono backend and included sprite shader. Unity generates any omitted default project settings during first import. If needed, rerun **Space Shooter → Apply Project Settings**. No Inspector assignments are needed. Keep the default legacy Input Manager enabled; do not switch to Input System-only mode.

#### Controls and rules

- **WASD / arrow keys:** move in all four directions; player stays inside the playfield.
- **Hold Space:** fire upward.
- **R or Restart button:** restart after game over.
- **Esc:** quit the executable (in the Editor, use the Play button to stop).

Each enemy destroyed scores **10**. Touching an enemy or letting one escape past the bottom ends the run. Enemies spawn every 0.9 seconds after an initial one-second delay. The game continues until game over; there are no levels, win screen, sound or extra systems. Losing window focus suspends updates without catching up missed time.

#### Build the Windows executable (on your Windows computer)

1. Exit Play mode. Choose **Space Shooter → Build Windows x64**.
2. Wait for Unity to report a successful build in the Console.
3. Open `Builds/Windows/SpaceShooter.exe` from the project folder.
4. To share the game, zip **the entire `Builds/Windows` folder**, including `SpaceShooter_Data`, `UnityPlayer.dll`, and any other files Unity generated. The `.exe` alone is not sufficient.

Manual alternative: open **File → Build Settings**, select **PC, Mac & Linux Standalone**, choose **Windows / Intel 64-bit**, and click **Switch Platform** if necessary. Ensure `Assets/Scenes/Main.unity` is the sole checked scene, then **Build** to `Builds/Windows/SpaceShooter.exe`. Leave the scripting backend on Mono. If the Windows target is unavailable, add the matching Windows build module through Hub and reopen the project.

Optional PowerShell batch build, **on your Windows computer**, after closing this project in the Editor (replace only the project path):

```powershell
& 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe' -batchmode -quit -projectPath 'C:\Projects\space_shooter' -buildTarget Win64 -executeMethod SpaceShooter.Editor.ProjectSetup.BuildWindowsBatch -logFile 'C:\Projects\space_shooter\windows-build.log'
```

#### Source layout

- `Assets/Scripts/GameModel.cs`: movement, fixed-step timing, spawning, shooting, rectangle collisions, score and restart; no Unity dependencies.
- `Assets/Scripts/SpaceShooterGame.cs`: automatic bootstrap, camera, keyboard input, procedural square renderers, HUD and restart button.
- `Assets/Editor/ProjectSetup.cs`: editor defaults and Windows build commands; excluded from player builds.
- `Assets/Scenes/Main.unity`: supplied scene with a single anchor; all gameplay objects are runtime-created.
- `Tests/GameModelTests.cs`: standalone regression tests; outside Assets, so excluded from Unity compilation/builds.

#### Verification scope

See `VALIDATION.md` for the checks actually run on the Linux authoring machine. Unity Editor, Unity API compilation, shader rendering, input/UI integration and a Windows executable were **not tested here**. A source-level check or passing engine-independent test is not a Unity build. No prebuilt `.exe` is supplied.

To rerun model tests where Mono is installed, from the project directory:

```sh
mkdir -p .test-build
mcs -warnaserror -out:.test-build/GameModelTests.exe Assets/Scripts/GameModel.cs Tests/GameModelTests.cs
mono .test-build/GameModelTests.exe
```

Before distributing, check in Unity/Windows: movement in all directions and at all four boundaries; holding Space and scoring; collision and escaped-enemy game over; R and button restart (including score reset); focus loss; resizing; and Esc in the executable. Check that sprites are visible in the built player as well as the Editor.
