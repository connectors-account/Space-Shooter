### Space Shooter — Unity Windows desktop project

A small, silent 2D shooter using built-in coloured rectangles. One complete script: `Assets/Scripts/SpaceShooter.cs`. No imported art, audio, third-party packages, or other engines.

### Open and play

1. Install **Unity 6.3 LTS** using Unity Hub. This project is pinned to **6000.3.0f1**; a newer 6000.3 LTS patch can upgrade it. Unity lists 6.3 LTS support through December 2027.
2. In Hub, add the existing **space_shooter** folder (the folder containing `Assets`, `Packages`, and `ProjectSettings`), then open it with that editor.
3. Open `Assets/Scenes/Main.unity`, press **Play**, and click the Game view for keyboard focus. The script and camera are already attached; no manual wiring is required.

**Controls:** WASD or arrow keys move; hold Space to fire. Each destroyed enemy earns 10 points. Colliding with an enemy, or letting one reach the red line, ends the game. Press R / Enter or click Restart to reset. Escape quits the built application (not the Editor).

The game starts immediately and continues until game over. The default window is 480 × 720; resizing preserves the playfield's aspect ratio. Input uses `UnityEngine.Input.GetKey`, with **Active Input Handling = Input Manager (Old)** already configured; no input axes or Input System package are required.

### Build a Windows x86-64 executable

Perform these steps in the Unity Editor on Windows:

1. Open **File → Build Profiles → Add Build Profile**, choose **Windows**, and add the profile. If Windows support is unavailable, use **Install with Unity Hub** as prompted. No recommended optional packages are needed.
2. Select that profile and click **Switch Profile**. Set **Architecture → Intel 64-bit** (x86-64, including AMD CPUs), not ARM64 or Intel 32-bit.
3. Confirm the scene list contains only the enabled `Assets/Scenes/Main.unity`. It is already in the global list. If needed, use **Add Settings → Scene List** to inspect the inherited list; leave any scene-list override disabled.
4. Under **Edit → Project Settings → Player → Other Settings → Configuration**, keep **Scripting Backend = Mono** (already configured). Leave **Create Visual Studio Solution** and **Development Build** off for the ordinary release build.
5. Click **Build** and select `Builds/Windows/SpaceShooter.exe` as the output. Run that executable on Windows. Distribute the **entire output folder**, including `SpaceShooter_Data`, `UnityPlayer.dll`, and any other generated files—not just the `.exe`.

### Verification and limits

Checked on the Linux authoring machine: C# syntax with a C# grammar parser; JSON/YAML parsing; script and scene GUID links; scene component references; the enabled build-scene entry; legacy-input configuration; and required built-in package declarations. The source was also reviewed for movement bounds, shooting, collision/removal order, score, game over, and restart.

**Not verified:** Unity import/serialization, compilation against Unity assemblies, Play mode, visual/input behaviour, or a Windows player build. The Unity Editor is not installed here, and no executable is supplied. Syntax and reference checks are not a Unity compile or a gameplay test. Unity will generate its normal local cache, package lock, and any omitted default settings on first import.

### Official references

- [Unity 6 LTS support](https://unity.com/releases/unity-6/support)
- [6000.3.0f1 release](https://unity.com/releases/editor/whats-new/6000.3.0f1)
- [Create and manage build profiles](https://docs.unity3d.com/6000.3/Documentation/Manual/create-build-profile.html)
- [Build Profiles window reference](https://docs.unity3d.com/6000.3/Documentation/Manual/build-profiles-reference.html)
- [Windows build settings](https://docs.unity3d.com/6000.3/Documentation/Manual/WindowsStandaloneBinaries.html)
- [Scene lists](https://docs.unity3d.com/6000.3/Documentation/Manual/build-profile-scene-list.html)
