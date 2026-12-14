### Star Guard — Windows desktop

Open the `space_shooter` folder in Unity Hub using [Unity 2022.3.62f3](https://unity.com/releases/editor/whats-new/2022.3.62f3) on Windows. Let Unity finish importing and creating default settings. Double-click `Assets/Main.unity`, press **Play**, and focus the Game view. No prefabs, sprite imports or audio setup are needed. The script uses Unity's default legacy keyboard input.

Move with **WASD** or **arrow keys**. Hold **Space** to fire. Each enemy destroyed earns 10 points. A collision with your ship or an enemy reaching the red line ends the round. Press **R** after game over to restart. **Esc** exits the Windows player; in the editor, click Play again to stop.

#### Build on Windows

1. Open **File → Build Settings**. Confirm **Scenes In Build** has `Main` checked at index 0. If absent, with `Main.unity` open, click **Add Open Scenes**.
2. Select **Windows** (or **Windows, Mac, Linux → Target Platform: Windows** in the grouped desktop list). Click **Switch Platform** if available. Choose **Intel 64-bit** architecture.
3. Click **Build**, choose an empty output folder outside `Assets`, and run the resulting `.exe`. Keep the entire output folder together, including the `_Data` directory and DLLs.

Unity 2022.3 manuals: [Build Settings](https://docs.unity3d.com/2022.3/Documentation/Manual/BuildSettings.html) · [Windows Build Settings](https://docs.unity3d.com/2022.3/Documentation/Manual/WindowsStandaloneBinaries.html).
