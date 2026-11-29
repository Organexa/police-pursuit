# GUI master prompt (Unity 6) — as given by the owner, 2026-11-29

> Source: the owner's Desktop file `# POLICE PURSUIT 3D — UNITY 6 PREMI.txt` (also pasted in chat), 2026-11-29. It replaces the earlier Unreal-worded "PREMIUM GUI DEVELOPMENT" prompt.
> **Both the file and the paste end inside section 17** ("Target stable 30 FPS on supported lower-end"); anything after that has not been given.
> How it is applied to this project: `docs/DECISIONS.md` (GUI rows) and `docs/PROGRESS.md`.

POLICE PURSUIT 3D — UNITY 6 PREMIUM GUI & UX MASTER DEVELOPMENT PROMPT

## 1. ROLE AND PROJECT OBJECTIVE
Act as a senior AAA game UI/UX designer, Unity 6 game developer, C# architect, technical artist, cinematic designer and Android performance optimization specialist.
You are developing Police Pursuit 3D, an original realistic open-world police pursuit, racing and action game developed by Organexa.
The game includes:
* Realistic police and jailbreaker pursuits.
* High-speed vehicle driving.
* Open-world USA and European-inspired environments.
* Police roadblocks and vehicle interception.
* Vehicle damage and realistic driving physics.
* On-foot gameplay.
* Gunfight gameplay.
* Hand-to-hand combat.
* Career missions and player progression.
* Vehicle customization.
* Police and Jailbreaker playable modes.

The objective is to create a premium, cinematic, realistic and fully functional GUI that makes the game look like a commercially released high-quality mobile game.
IMPORTANT: This project uses Unity 6 and C#. Do not use Unreal Engine, Unreal Blueprints, UMG, Unreal Common UI, Niagara or Unreal-specific implementation methods.

## 2. EXISTING PROJECT AUDIT
Before making any changes:
* Read CLAUDE.md.
* Read PROJECT_STATUS.md.
* Read SESSION_HANDOVER.md.
* Inspect the existing Unity project structure.
* Identify the installed Unity 6 version.
* Inspect Packages/manifest.json.
* Identify the current render pipeline.
* Identify the existing input system.
* Inspect existing scenes and gameplay managers.
* Identify existing UI components.
* Identify available Unity MCP tools.
* Inspect existing vehicle, police AI, combat and mission systems.
* Identify reusable assets and scripts.
* Determine the current development milestone.

Do not recreate existing working functionality.
Do not replace the current render pipeline or input system without evaluating migration risks and obtaining approval.
Preserve existing gameplay, scenes, prefabs and project settings.

## 3. UNITY 6 TECHNOLOGY STACK
Use compatible Unity 6 technologies:
* C#.
* Universal Render Pipeline where already configured or approved.
* Unity UI (uGUI).
* Canvas and Canvas Scaler.
* UI Toolkit where appropriate.
* TextMeshPro for uGUI typography.
* Unity Input System.
* Cinemachine.
* Unity Animator.
* Shader Graph.
* Unity Particle System.
* ScriptableObjects.
* Addressables where beneficial.
* Render Textures.
* Sprite Atlases.
* Unity Profiler.
* Unity Test Framework.
* Unity MCP automation.

Prefer uGUI for gameplay HUD, mobile touch controls and dynamic gameplay interfaces.
Use UI Toolkit for suitable menu screens only when it provides a clear benefit. Avoid unnecessary mixing of UI frameworks.
Verify all package versions against the installed Unity 6 editor.
Do not install unnecessary paid packages.

## 4. PREMIUM VISUAL DESIGN DIRECTION
Create an original cinematic visual identity for Police Pursuit 3D.
Design language:
* Premium realistic automotive styling.
* Dark metallic surfaces.
* Carbon-fiber-inspired textures.
* Police red and electric blue highlights.
* Black and graphite backgrounds.
* Cinematic lighting.
* Subtle glass effects.
* Professional automotive dashboard typography.
* Smooth interface animations.
* Realistic vehicle presentation.
* Clear and readable gameplay information.
* Responsive landscape mobile layouts.

Suggested color palette:
* Primary background: #080C14
* Secondary background: #141C28
* Police blue: #168BFF
* Police red: #FF304F
* Metallic silver: #B8C4D0
* Primary text: #F5F7FA
* Success: #22C55E
* Warning: #FFB020

Avoid excessive visual clutter, cartoon-style graphics and generic placeholder interfaces.
Do not copy copyrighted interfaces from existing games.

## 5. COMPLETE GUI SCREEN REQUIREMENTS
Create and integrate the following screens:

Startup and onboarding
1. Organexa animated company splash screen.
2. Police Pursuit 3D cinematic logo screen.
3. Loading screen with progress indicator.
4. First-time player onboarding.
5. Interactive gameplay tutorial.

Main navigation
6. Cinematic main menu.
7. Police or Jailbreaker mode selection.
8. Character selection.
9. USA or Europe environment selection.
10. Career mode.
11. Quick play mode.
12. Mission selection.
13. Player profile.
14. Achievements and progression.

Vehicle management
15. Interactive 3D garage.
16. Vehicle selection.
17. Vehicle statistics.
18. Vehicle upgrades.
19. Vehicle paint customization.
20. Vehicle accessories and customization.
21. Vehicle unlock system.

Gameplay
22. Driving HUD.
23. Police pursuit HUD.
24. Jailbreaker escape HUD.
25. On-foot combat HUD.
26. Hand-to-hand combat HUD.
27. Interactive minimap.
28. Mission objective interface.
29. Pause menu.
30. Mission completed screen.
31. Mission failed screen.
32. Rewards and progression screen.

Settings
33. Graphics quality settings.
34. Audio settings.
35. Touch control settings.
36. Steering sensitivity.
37. Camera settings.
38. Language settings.
39. Accessibility settings.
40. Privacy and legal information.

Implement screens incrementally according to the milestone plan. Do not attempt to build all 40 screens in one session.

## 6. CINEMATIC MAIN MENU
Create a premium interactive main menu featuring:
* A real-time 3D police interceptor.
* A realistic sports car or jailbreaker vehicle.
* Cinematic camera movement.
* Animated police emergency lights.
* A dark urban garage or city environment.
* Subtle atmospheric effects.
* Smooth menu transitions.
* Original Police Pursuit 3D branding.

Main navigation buttons:
* PLAY
* POLICE MODE
* ESCAPE MODE
* CAREER
* GARAGE
* MISSIONS
* SETTINGS
* PROFILE

Use Cinemachine or existing camera systems for cinematic presentation.
Use actual in-engine vehicle models where available.
Provide a lightweight static-background fallback for low-end Android devices.

## 7. DRIVING HUD
Create a responsive driving interface containing:
* Digital speedometer.
* Animated RPM gauge.
* Gear indicator.
* Vehicle damage indicator.
* Nitro meter if supported by gameplay.
* Fuel indicator if supported.
* Minimap.
* Mission objectives.
* Target distance.
* Steering controls.
* Accelerator.
* Brake and reverse.
* Handbrake.
* Camera switch.
* Vehicle exit button.
* Pause button.

Support:
* Touch steering buttons.
* Virtual steering wheel.
* Tilt steering where supported.
* Adjustable steering sensitivity.
* Customizable control positions.
* Controller and keyboard testing in Unity Editor.

Connect speed, RPM, gear and damage indicators to actual vehicle systems.
Never simulate fake gameplay values in production.

## 8. POLICE PURSUIT HUD
Create a dedicated police pursuit interface featuring:
* Pursuit status.
* Target distance.
* Suspect vehicle indicator.
* Mission timer.
* Pursuit progress.
* Roadblock indicators.
* Police backup status.
* Arrest progress.
* Siren controls.
* Emergency light controls.
* Mission objectives.
* Vehicle condition.

For Jailbreaker mode, display:
* Wanted level.
* Escape progress.
* Police proximity indicators.
* Pursuit status.
* Escape objectives.
* Vehicle condition.

Create different visual themes for Police and Jailbreaker modes while maintaining consistent navigation and accessibility.

## 9. ON-FOOT COMBAT GUI
Create a dedicated third-person gameplay HUD.
Include:
* Player health.
* Stamina.
* Ammunition counter.
* Equipped weapon indicator.
* Movement joystick.
* Camera movement controls.
* Aim button.
* Attack button.
* Reload button.
* Sprint button.
* Defensive controls.
* Interaction button.
* Enter vehicle button.
* Hand-to-hand combat controls.

Implement automatic HUD transitions when the player enters or exits a vehicle or changes gameplay state.
Do not display irrelevant controls during other gameplay modes.
Use Unity Input System action maps to separate driving, on-foot, combat and menu inputs.
Prevent touch input conflicts and accidental gameplay input while menus are open.

## 10. INTERACTIVE 3D GARAGE
Create a premium real-time vehicle showroom.
Requirements:
* Rotatable 3D vehicle preview.
* Touch-based camera orbit.
* Zoom controls.
* Realistic showroom lighting.
* Vehicle selection carousel.
* Vehicle paint preview.
* Performance statistics.
* Acceleration, handling and top-speed indicators.
* Upgrade previews.
* Locked and unlocked vehicle states.
* Vehicle purchase and unlock interface where supported.

Use Unity Camera, Render Texture and Cinemachine where appropriate.
Reuse existing vehicle models and materials.
Avoid loading every vehicle into memory simultaneously.
Load selected vehicle assets asynchronously when beneficial.

## 11. MINIMAP AND WORLD MAP
Implement a functional minimap using the existing world and navigation systems.
Display:
* Player position.
* Player direction.
* Roads.
* Mission locations.
* Police vehicles.
* Suspect vehicles.
* Roadblocks.
* Destination markers.
* Garage locations.
* Mission objectives.

Use a dedicated minimap camera, baked map textures or another optimized solution suitable for the existing environment.
Do not continuously render unnecessary scene geometry.
Create a full-screen interactive map with zoom, pan and waypoint selection when the underlying world system supports it.

## 12. UNITY C# GUI ARCHITECTURE
Create a modular, maintainable and event-driven GUI architecture.
Suggested structure:

```
Assets/
  _Organexa/
    PolicePursuit/
      UI/
        Core/ Screens/ HUD/ Widgets/ Prefabs/ Themes/ Fonts/ Icons/ Textures/ Materials/ Animations/ Transitions/ ScriptableObjects/
      Scripts/
        UI/ Input/ Events/ Services/
      Scenes/
      Tests/
      Documentation/
```

Adapt this structure to the existing project rather than moving existing assets unnecessarily.
Suggested C# components:
* UIManager.cs
* ScreenManager.cs
* HUDManager.cs
* GameStateUIController.cs
* UIEventBus.cs
* UIThemeConfig.cs
* SafeAreaController.cs
* ResponsiveLayoutController.cs
* ScreenTransitionController.cs
* MainMenuController.cs
* DrivingHUDController.cs
* SpeedometerController.cs
* PursuitHUDController.cs
* CombatHUDController.cs
* MinimapController.cs
* VehicleGarageController.cs
* MissionUIController.cs
* MobileInputController.cs
* SettingsUIController.cs
* LoadingScreenController.cs
* RewardScreenController.cs

These names are suggestions. Reuse equivalent existing components instead of creating duplicates.
Use:
* C# events and interfaces.
* ScriptableObject-based UI themes.
* Reusable prefabs.
* Clear separation of gameplay logic and presentation.
* Centralized navigation.
* Proper event subscription and cleanup.
* Asynchronous scene loading.
* Cached component references.

Avoid expensive per-frame object searches, unnecessary allocations and excessive Canvas rebuilds.
Do not introduce duplicate global managers.

## 13. GAME STATE MANAGEMENT
Integrate GUI with the existing game state architecture.
Support states such as:
* Boot
* MainMenu
* Loading
* Garage
* MissionSelection
* Driving
* PolicePursuit
* JailbreakerEscape
* OnFoot
* Combat
* Paused
* MissionCompleted
* MissionFailed

Implement a central state-driven interface controller.
Only the relevant GUI and input action maps should be active for the current gameplay state.
Preserve gameplay state when opening pause menus and settings.
Handle scene changes, respawning and mission restarts correctly.

## 14. ORIGINAL AI GRAPHICS AND ASSET GENERATION
Integrate available Organexa Game Asset Studio tools.
Use ComfyUI with compatible models for:
* Main menu backgrounds.
* Loading screen artwork.
* Mission thumbnails.
* Vehicle presentation artwork.
* Character portraits.
* Environment selection images.
* Promotional graphics.

Use Blender and procedural generation for:
* Original 3D garage elements.
* Decorative vehicle presentation assets.
* Original environmental objects.
* Cinematic scene elements.

Use original SVG or procedurally generated graphics for:
* Navigation icons.
* Speedometer graphics.
* Vehicle indicators.
* Control buttons.
* Mission markers.
* Health and stamina bars.
* Wanted-level indicators.
* Police and Jailbreaker badges.

Import vector artwork using a compatible Unity workflow or convert it into optimized transparent PNG sprites.
Use Sprite Atlases and suitable texture compression.
Do not depend on paid third-party asset packs.
Do not use copyrighted logos, real vehicle manufacturer branding or unlicensed graphics.
Maintain an asset manifest containing source, generation method, dimensions, license and usage.
Do not download large AI models or activate paid cloud services without approval.

## 15. UNITY MCP AUTOMATION
Inspect installed Unity MCP capabilities.
Where supported, use MCP tools to:
* Inspect Unity scenes.
* Create GameObjects.
* Create Canvas objects.
* Create UI panels.
* Create buttons and text.
* Configure components.
* Create prefabs.
* Attach C# scripts.
* Configure serialized references.
* Import generated artwork.
* Inspect Unity Console errors.
* Run available tests.
* Enter and exit Play Mode.
* Capture screenshots for visual verification.

If MCP cannot perform a required editor operation, create a safe Unity Editor C# automation script or provide exact manual instructions.
Do not invent MCP tool names or claim successful editor operations without verification.
Avoid destructive modifications.

## 16. ANDROID RESPONSIVE GUI
Target landscape Android gameplay.
Support common aspect ratios:
* 16:9
* 18:9
* 19.5:9
* 20:9
* Tablet landscape layouts

Use a reference resolution of 1920 × 1080 where appropriate.
Configure Canvas Scaler using Scale With Screen Size and suitable match settings.
Implement:
* Screen safe areas.
* Notch and camera cutout handling.
* Responsive anchors.
* Adjustable HUD scale.
* Readable text.
* Comfortable touch targets.
* Left-handed control options.
* Customizable control placement.
* Appropriate UI contrast.
* Reduced animation options.

Test multiple screen sizes using Unity Device Simulator where available.

## 17. MOBILE PERFORMANCE OPTIMIZATION
Create scalable graphics quality profiles:

LOW:
* Simplified menu backgrounds.
* Minimal particles.
* Reduced texture resolution.
* Lightweight UI animations.

MEDIUM:
* Improved textures.
* Moderate visual effects.
* Optimized real-time garage rendering.

HIGH:
* Cinematic menu presentation.
* Enhanced lighting and effects.
* Higher-quality vehicle previews.

Performance objectives:
* Target stable 30 FPS on supported lower-end

_(the paste ends here)_
