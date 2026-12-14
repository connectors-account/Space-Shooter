### Orbit Guard — Windows 2D shooter

In Unity Hub, add the `space_shooter` folder from disk and open it with Unity 2022.3 LTS (project version 2022.3.62f1). Open `Assets/Main.unity`, press **Play** and focus the Game tab. The camera and coloured shapes appear at runtime. The entire game is in `Assets/SpaceShooter.cs` and uses Unity's built-in Input Manager.

Move with **WASD** or **arrow keys**. Hold **Space** to fire. Each red drone destroyed earns 10 points. If a drone hits your ship or reaches the red line, the round ends. Press **R** to restart after game over. **Esc** quits the Windows player.

### Build a Windows executable

1. On Windows, open **File → Build Settings**. Confirm `Assets/Main.unity` is checked at index 0. If absent, open it and click **Add Open Scenes**.
2. Choose **Windows, Mac, Linux** (desktop standalone), set **Target Platform** to **Windows** and **Architecture** to **Intel 64-bit**. Click **Switch Platform** if available. Use the default Mono scripting backend.
3. Click **Build**, create `Builds/Windows` and save as `OrbitGuard.exe`. Launch the executable from that folder. When sharing, copy the whole output folder, including `UnityPlayer.dll` and `OrbitGuard_Data`.

References: Unity 2022.3 [Build Settings](https://docs.unity3d.com/2022.3/Documentation/Manual/BuildSettings.html) and [Windows build settings and output](https://docs.unity3d.com/2022.3/Documentation/Manual/WindowsStandaloneBinaries.html). The steps were checked against documentation, not run in the Windows editor.
