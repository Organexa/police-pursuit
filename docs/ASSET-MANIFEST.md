# ASSET MANIFEST — Police Pursuit

_Last updated: 2026-12-01_

> The GUI master prompt (section 14) asks for a list of every asset with its source, how it was made, its size, licence and use.
> Assets made by Unity on load (gitignored, never committed) are listed at the end.

| Asset | Source / method | Size | Licence | Used for |
|---|---|---|---|---|
| `unity/Assets/Resources/Fonts/Orbitron.ttf` | Google Fonts repository (`google/fonts`, `ofl/orbitron/Orbitron[wght].ttf`), SHA-256 `f42db2dd…87e8fd` | 38 KB | SIL Open Font License 1.1 (`Orbitron-OFL.txt`) | Headings and dashboard digits |
| `unity/Assets/Resources/Fonts/Rajdhani-SemiBold.ttf` | Google Fonts repository (`ofl/rajdhani/Rajdhani-SemiBold.ttf`), SHA-256 `94bbd25a…f235da` | 390 KB | SIL Open Font License 1.1 (`Rajdhani-OFL.txt`) | All other UI text |
| Brushed-metal and fade sprites | Made in code (`UI/Style.cs`) | 8×64 px, 64×1 px | Our own | Buttons, dashboard, menu shade |
| Garage showroom (floor, wall, turntable, light bars, lights) | Made in code from primitives (`UI/Showroom.cs`) | RenderTexture 1280×640 (640×320 on Low) | Our own | 3D garage |
| `Resources/Characters/Swat.fbx`, `Punk.fbx` | Quaternius "Ultimate Modular Men" (Feb 2022), "Individual Characters/FBX" from the author's Google Drive (linked from quaternius.com); 24 clips each (idle, walk, run, punch, kick, roll, death, shoot...) | 7.8 MB, 7.7 MB | CC0 1.0 (public domain; the pack's `License.txt`) | The on-foot player (Swat for police and free roam, Punk for the escape side), the suspect (Punk) and the prison guard (Swat) |
| `Resources/Characters/Casual_Hoodie.fbx`, `Casual_2.fbx`, `Suit.fbx`, `Worker.fbx` | Same pack and folder | about 7.7 MB each | CC0 1.0 | Pedestrians, in turn |
| `Resources/ParkedPoliceCar/*`, `Resources/Props/*` | Local ComfyUI (SDXL Turbo image → BiRefNet → TripoSR), `tools/game_mesh.py` | ~8k triangles each | Our own (models: TripoSR MIT, BiRefNet MIT) | Parked police cars, street props |

## Made on load, not committed

| Asset | Made by | Notes |
|---|---|---|
| `Assets/TextMesh Pro/` | `Editor/TextSetup.cs` imports the TMP Essential Resources from the installed uGUI package | Shaders and settings for TextMeshPro |
| `Assets/Resources/UIFonts/* SDF.asset` | `Editor/TextSetup.cs`, dynamic SDF atlases 512×512 from the fonts above | Glyphs are added as text needs them |
| `Assets/Settings/` | `Editor/RenderSetup.cs` | URP pipeline assets |
