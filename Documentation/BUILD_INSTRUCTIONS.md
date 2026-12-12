# BUILD INSTRUCTIONS — IEEE ISIMG NOOSPHERE

## Prerequisites
- Unity **6000.3.25f1** (Unity 6 LTS) with **Windows Build Support (IL2CPP/Mono)**
- Blender **5.2.2 LTS** (only needed to regenerate `.fbx` models from `.blend` scripts)
- Python **3.11+** (only needed to regenerate procedural textures/audio)

## Opening in Unity
1. Open Unity Hub -> **Add project from disk** -> select `IEEE_NOOSPHERE/Game/`.
2. Open `Assets/Scenes/NoosphereMain.unity`.
3. Press Play in the Editor to test immediately.

## Building Windows Standalone
### Via Unity Editor Menu
1. In Unity, select **Noosphere -> Build Windows Standalone**.
2. Output is written to `IEEE_NOOSPHERE/Builds/Windows/IEEE_ISIMG_NOOSPHERE.exe`.

### Via Command Line (Batchmode)
```powershell
"C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe" `
  -batchmode -quit -nographics `
  -projectPath "C:\Users\Void\Documents\IEEE Game\IEEE_NOOSPHERE\Game" `
  -executeMethod IEEE.Noosphere.Editor.NoosphereBuildPipeline.BuildWindowsStandalone `
  -logFile "C:\Users\Void\Documents\IEEE Game\IEEE_NOOSPHERE\Logs\unity_build.log"
```

## Exhibition Booth Setup
1. Copy the entire `Builds/Windows/` folder to the exhibition PC (100% offline).
2. Run `IEEE_ISIMG_NOOSPHERE.exe`.
3. Connect any Xbox-compatible USB or Bluetooth controller (keyboard/mouse also work seamlessly).
4. Customize inactivity reset timer or branch notes anytime in `IEEE_ISIMG_NOOSPHERE_Data/StreamingAssets/Config/`.
