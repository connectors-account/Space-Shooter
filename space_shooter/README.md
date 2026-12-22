### Space Shooter

Minimal, silent 2D Windows desktop game using coloured rectangles. No downloaded art, packages beyond Unity's built-in modules, prefabs, or manual component wiring.

### Open and play

1. In **Unity Hub**, install **Unity 6.3 LTS** (project baseline: **6000.3.0f1**; use an updated 6000.3 LTS patch if available). Include **Windows Build Support** when installing on Windows.
2. Choose **Add → Add project from disk**, select the `space_shooter` folder, and open it. Allow Unity to import and compile.
3. Choose **Space Shooter → Open Main Scene**, then press **Play**. Click inside the Game view for keyboard focus.

The included scene contains the game controller. It creates the camera, player, bullets, enemies and UI automatically. The editor setup registers the scene for builds and sets an 800 × 900 resizable window. Unity generates omitted default settings on first import. Input uses the built-in legacy Input Manager (the editor default; if changed, select **Input Manager (Old)** or **Both** under Player Settings → Active Input Handling).

### Controls and rules

- **WASD / arrow keys:** move; diagonal movement is normalized.
- **Hold Space:** shoot. Each enemy destroyed earns **10 points**.
- **R** or **Restart** button: restart after game over.
- **Esc:** quit the standalone game (use the Play button to stop in the editor).

Cyan is the player, yellow is a bullet, red is an enemy. One enemy type spawns periodically and moves downward. Touching an enemy **or letting one pass the bottom** ends the run. The final score remains visible. Restart clears all enemies, bullets, score and timers. There is no sound.

### Build a Windows x86_64 executable

On your **Windows computer**, open the project in Unity:

1. Choose **File → Build Profiles**, select **Windows**, and switch to that platform if needed. Set architecture to **Intel 64-bit / x86_64**. The Main scene is added automatically.
2. Choose **Space Shooter → Build Windows x64**. This explicitly builds the included scene for `StandaloneWindows64` into `Builds/Windows/SpaceShooter.exe` inside your local project.
3. Run that executable. When sharing it, copy the **entire `Builds/Windows` folder**, including `SpaceShooter_Data`, `UnityPlayer.dll` and any other generated files—not just the `.exe`.

If build support is missing, close Unity and add the matching Windows build module through Unity Hub. IL2CPP builds additionally require the Windows C++ toolchain; Mono can be selected in Player Settings when available.

### Code and verification

- `Assets/Scripts/GameState.cs`: movement, spawning, swept bullet collisions, player collisions, score and restart; independent of Unity.
- `Assets/Scripts/SpaceShooter.cs`: keyboard input, generated rectangle visuals, camera and immediate-mode UI.
- `Assets/Editor/ProjectSetup.cs`: project defaults, scene menu and Windows build command.

Validation on the Linux build machine covers the engine-independent C# rules, C# syntax, JSON/YAML structure and scene/script references. **Unity Editor import, Unity API compilation, rendering, keyboard/UI interaction, Windows building and Windows executable runtime have not been tested here.** No built `.exe` is included. The complete Unity project is the deliverable.
