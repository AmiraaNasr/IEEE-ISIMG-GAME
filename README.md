# IEEE ISIMG NOOSPHERE — THE KNOWLEDGE QUEST

> **"Explore. Discover. Connect. Innovate."**  
> *Different disciplines. One connected community. One shared future.*

An interactive 3D educational exploration game built in **Unity 6 LTS (URP)** with **Blender 5.2** original 3D assets for the **IEEE ISIMG Student Branch** exhibition stand at **TSYP 14**.

---

## Quick Facts

| Item | Verified Information |
|---|---|
| **Organization** | IEEE ISIMG Student Branch |
| **Founding Date** | **23 December 2023** |
| **Technical Chapters (4)** | **CIS** (Computational Intelligence Society), **CS** (Computer Society), **RAS** (Robotics and Automation Society), **IAS** (Industry Applications Society) |
| **Affinity Groups (2)** | **WIE** (Women in Engineering), **SIGHT** (Special Interest Group on Humanitarian Technology) |
| **Target Platform** | Windows Standalone (1920x1080 Fullscreen, Offline, 60 FPS target) |
| **Controls** | Xbox/Bluetooth Gamepad + Keyboard & Mouse |

---

## Project Structure

```text
IEEE_NOOSPHERE/
├── README.md
├── Documentation/
│   ├── PROJECT_BRIEF.md
│   ├── GAME_DESIGN_DOCUMENT.md
│   ├── TECHNICAL_ARCHITECTURE.md
│   ├── VISUAL_DESIGN_GUIDE.md
│   ├── QUESTION_BANK_GUIDE.md
│   ├── CONTENT_VALIDATION.md
│   ├── DEVELOPMENT_ROADMAP.md
│   ├── TASKS.md
│   ├── TEST_PLAN.md
│   ├── ASSET_LICENSES.md
│   ├── BUILD_INSTRUCTIONS.md
│   └── CHANGELOG.md
├── Art/
│   ├── Blender/          # .blend source files & generation scripts
│   ├── Exports/          # Exported .fbx 3D assets
│   ├── References/
│   └── Branding/
│       └── OfficialLogo/ # Official IEEE ISIMG Student Branch logos
├── Game/                 # Unity 6 URP Project
├── Builds/               # Standalone Windows builds
├── Logs/                 # Unity build, test, and verification logs
├── Screenshots/          # Verified runtime & editor screenshots
└── Tests/                # Test reports and automated verification outputs
```

---

## Controls Summary

| Action | Gamepad (Xbox) | Keyboard & Mouse |
|---|---|---|
| Move | Left Stick | W / A / S / D |
| Sprint | Left Stick Click / LT | Left Shift |
| Camera | Right Stick | Mouse Move |
| Interact / Confirm | A | E / Left Click |
| Back / Cancel | B | Esc / Backspace |
| Community Info | X | I |
| World Map | Y | Tab |
| Pause / Settings | Start | Esc |
| Toggle 1st/3rd Person | Right Stick Click | V |

---

## Replacing or Updating Content Without Code

- **Questions**: Edit JSON files in `Game/Assets/StreamingAssets/QuestionBank/` (or `IEEE_NOOSPHERE_Data/StreamingAssets/QuestionBank/` in the built game).
- **UI Text / Localization**: Edit `StreamingAssets/Localization/en.json`.
- **Official Logo**: Replace assets in `Game/Assets/Branding/OfficialLogo/` (keep filenames `sb logo.png`, `BLEU IEEE.png`, `BLEU dark.png`, `sb logo noir.png`).
- **Exhibition Settings**: Configure inactivity reset timer, quality preset, and exhibition mode in `StreamingAssets/Config/exhibition_config.json` or the in-game Settings menu.
