# Settings UI plan (PLAN ONLY - review before code)

Decisions (Sếp): storage = PlayerPrefs. UI = UGUI + TextMeshPro (project standard), font Rolade, menu anims from `Assets/FriendSloppy/Art/UI/Animation` (copied from SkyMail).

## 1. Architecture (plug-in, register-don't-hard-wire)
- Module `Assets/FriendSloppy/Settings/Runtime` (asmdef `FriendSloppy.Settings`, no UI):
  - `SettingDef` descriptor: `id`, `category`, `label`, `type` (Slider float / Toggle / Choice / KeyBind), `default`, `min/max/step` or `options`, `Apply(value)` callback.
  - `SettingsService` (static): `Register(def)`, `Get/Set(id)`, `Save()`, `ResetCategory(cat)`, `ResetAll()`, event `Changed(id)`. PlayerPrefs key `settings.<id>`, plus `settings.version` (migrate on load).
  - One file per category registers its settings (`AudioSettingsGroup`, `ScreenSettingsGroup`, ...). Removing a category = delete its file.
  - Loads + applies everything at startup (`RuntimeInitializeOnLoadMethod`), re-applies when the owning system becomes ready (e.g. FMOD buses).
- Module `Assets/FriendSloppy/UI/Settings` (asmdef `FriendSloppy.UI.Settings`): menu that BUILDS ITSELF from the registry (tabs = categories, a row prefab per type). New setting = new `SettingDef`, no UI work.

## 2. Settings per category
| Category | Settings | Applies through (existing code) |
|---|---|---|
| Controls | key rebind per action (Player map: Move, Jump, Crouch, Sprint, Interact, Zoom, UseItem, ThrowItem, EmoteWheel, Ping, PushToTalk...), reset one / reset all, mouse sensitivity, invert Y, FOV | `InputReader` rebind API already exists (`StartInteractiveRebind`, `ApplyBindingOverride`, `ResetBindingOverride`, Save/Load in PlayerPrefs key `input.bindingOverrides`). Missing: `ResetAllBindings()`. Sensitivity/invert/FOV need a small seam in `PlayerController` (`lookSensitivity` is a serialized field). |
| Screen | resolution, fullscreen mode (window / borderless / exclusive), vsync, FPS cap | `Screen.SetResolution`, `QualitySettings.vSyncCount`, `Application.targetFrameRate`. Resolution/mode change shows a 10 s "Keep these settings?" confirm (auto-revert). |
| Graphics | render scale, anti-aliasing (off/FXAA/SMAA/MSAA), shadow quality (distance + resolution), brightness | URP asset `Assets/Settings/PC_RPAsset.asset` - CLONE it at runtime (never edit the asset: changes would persist in the Editor). Only one quality level ("PC") exists, so no "preset" dropdown at first (could add Low/Med/High presets later). |
| Post-processing | toggles: Bloom, Motion blur, Vignette, Film grain, Depth of field, Chromatic aberration; Brightness slider (ColorAdjustments.postExposure) | Runtime global Volume with high priority + runtime profile that overrides `active` per effect. Profiles present: `Assets/Settings/DefaultVolumeProfile.asset`, `SampleSceneProfile.asset` (Tonemapping, Bloom, MotionBlur, Vignette). |
| Audio (FMOD) | Master, Music, SFX, UI, Ambience, Voice volume; mute when window unfocused | `DynamicAudioManager.SetBusVolume(name, v)`. Must apply AFTER its `DiscoverBuses()` (it resets every bus to 1). Voice uses `FmodVoicePlayback.SetGroupVolume` (not a bus). Real bus names must come from the FMOD project (not visible in repo text). |
| Voice | push-to-talk vs open mic, input gain, mic device | `VoiceSettings` (`inputGain`, `masterVoiceVolume`) - check UniVoice API for device selection. |
| Gameplay (optional) | crosshair on/off, HUD scale, language | Localization package is installed (test scene logs SelectedLocale null). |

## 3. Menu UX
- Opens with `InputEvents.OnEscapeMenuEvent` (defined + fired, nobody subscribes yet). While open: `InputEvents.ActiveLayer = UI` (cursor unlocked, gameplay input off), Esc / Back closes.
- Escape panel: Resume, Settings, Leave lobby, Quit (confirm). Settings: tabs on the left, rows on the right, footer: Reset tab (confirm), Back. Values apply live and save on close (no separate Apply, except the resolution confirm).
- Rebind row: action name, 1-2 binding buttons ("Press a key...", Esc cancels), reset icon; conflict warning when a key is already used (offer swap).

## 4. Waves (when approved)
1. Settings core + Audio + Screen groups (no UI), test via a debug log / Unity MCP. Small `InputReader.ResetAllBindings()`.
2. Graphics + post-processing groups (runtime URP asset clone + override volume); PlayerController look seam (sensitivity / invert / FOV) via PlayerContext.
3. UI: escape menu + settings menu built from the registry, row widgets (slider, toggle, dropdown, keybind), Rolade font, menu anims.
4. FPSTest builder wiring + feature docs (`.claude/features/settings.md`).

## 5. Risks
- `DynamicAudioManager.DiscoverBuses()` sets every bus to 1: settings must re-apply after discovery (needs an event/ready flag).
- Editing the URP asset at runtime changes it in the Editor -> always use a runtime copy.
- Composite bindings (Move WASD) can't be rebound as one: rebind each part (up/down/left/right).
- PlayerPrefs on Windows lives in the Registry (hard to inspect by hand; "Reset all" button covers it).

## 6. Questions for Sếp before coding
1. FMOD bus names (Master/Music/SFX/UI/Ambience?) - which exist in the FMOD project?
2. Which post effects to expose (list above OK?) and add quality presets now or later?
3. Voice tab now (mic device, PTT/open mic) or later?
4. Language + HUD options now or later?
