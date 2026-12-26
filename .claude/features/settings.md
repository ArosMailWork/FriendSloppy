# Settings

Code: `Assets/FriendSloppy/Settings/Runtime/` (asmdef `FriendSloppy.Settings`, namespace `FriendSloppy.Settings`), tests `Settings/Tests/Editor`. Plan: `docs/plans/2026-12-22-settings-ui-plan.md` (waves 1-4 done). The menu UI is documented in [settings-ui.md](settings-ui.md) and builds itself from the registry.

## API
- `SettingDef` (`Id, Category, Label, Tooltip, Type, Order, Default/Min/Max/Step, Options | OptionsProvider, Format, Apply, Load (value stored elsewhere, e.g. by name), NeedsConfirm, ActionName/BindingIndex`), `SettingType {Slider, Toggle, Choice, KeyBind, Meter}`, `SettingCategories` (+ `Order` = tab order).
- `SettingsService` (static): `All`, `InCategory(cat)`, `Register(def)` (loads saved value or Default, clamps, calls `Apply`, raises `Registered`), `Unregister(id)`, `Get(id)`, `Set(id, value, save=true)` (clamp, Apply, `Changed`), `Reset(id)`, `ResetCategory(cat)` (Controls also calls `InputReader.ResetAllBindingOverrides()`), `ResetAll()`, `Save()`, events `Changed(def)`, `Registered`.
- Toggle = 0/1, Choice = option index (float), Slider honours `Step` (0 = continuous). KeyBind defs store nothing here (InputReader owns bindings); `Reset(id)` resets that binding.
- `ResetOnClose` = back to Default when the settings menu closes (live checks).
- Meter = read-only row (`Level`, optional `Marker` threshold, negative = hidden), stores nothing. `SessionOnly` = never written to PlayerPrefs. `Section` = heading above rows. `IsMuted`/`SetMuted` on a slider = mute button; Reset unmutes.
- `HudSettings.ShowCrosshair` + `ShowCrosshairChanged` (read by `CrosshairBinding` in the UI module). `PlayerFeatures.LookSettings` (Sensitivity multiplier, InvertY, Fov, `Changed`) read by `PlayerController`.

## Groups (`Settings/Runtime/Groups/`, one file each, self-install with `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]`)
| File | Settings (id) |
|---|---|
| `ControlsSettingsGroup` | `controls.sensitivity` (x0.1-3), `controls.invertY`, `controls.fov` (50-110, default 70 - overrides the camera FOV), `controls.key.<Action>.<bindingIndex>` KeyBind rows (Keyboard&Mouse bindings of map `Player`; composite parts like Move Up/Down/Left/Right included; hidden: Aim, Scroll, Console, EscapeMenu, F1-F4, SkipUI = `HiddenActions`) |
| `ScreenSettingsGroup` | `screen.resolution`, `screen.mode` (both `NeedsConfirm`; not applied in the Editor), `screen.vsync`, `screen.fpsCap` |
| `GraphicsSettingsGroup` | `graphics.quality` (first row, see below), `graphics.renderScale`, `graphics.aa` (Off/FXAA/SMAA on all Game cameras, re-applied on scene load), `graphics.msaa`, `graphics.shadowDistance`, `graphics.lampShadows` (0/1/2/4 lamps, read through `GraphicsSettingsGroup.LampShadows`; sets the shadow atlas size). Works on a runtime COPY of the active URP asset assigned to `QualitySettings.renderPipeline`; original restored on quit. |
| `PostProcessingSettingsGroup` | `post.bloom/motionBlur/vignette/filmGrain/depthOfField/chromaticAberration` toggles, `post.brightness` (postExposure offset). Persistent global Volume (priority 1000): effect off = override forced to 0 (override active), on = override inactive (scene values apply). |
| `AudioSettingsGroup` | `audio.bus.<name>` per FMOD bus discovered at runtime (Master first), `audio.muteUnfocused`. Re-applied after `DynamicAudioManager.BusesDiscovered`. |
| `VoiceSettingsGroup` | `voice.talkMode` (Hold to talk = default / Toggle / Open mic; old `voice.pushToTalk` migrated), `voice.microphone` (saved by NAME in PlayerPrefs `voice.microphoneName`, resolved through `SettingDef.Load`; unplugged = shows Default, name kept), `voice.micMeter` (Meter), `voice.hearMyVoice` (toggle under Mic test; `SessionOnly` + `ResetOnClose`), `voice.openMicSensitivity` (0..100 %, default 70 % = threshold ~0.3, open mic only), `voice.inputGain`, `voice.volume`. Writes `VoiceChatManager.Current`, feeds `OnPushToTalkEvent` into `PushToTalkHeld`.. Also `voice.noiseSuppression`, `voice.echoCancellation` and `voice.autoVolume` (all on by default); `voice.inputGain` is a trim after auto volume. Gain and voice volume saved before auto volume are reset once (`MigrateLevels`, pref `settings.voice.autoVolumeMigrated`). |
| `VoicePlayersSettingsGroup` | `voice.player.<peerId>` (SessionOnly, section "Players"): volume 0-200 % + mute per other player; polled 4x/s. Name from `PlayerNames.Of` (PlayerFeatures), else "Player <peerId+1>". |
| `GameplaySettingsGroup` | `gameplay.crosshair`, `gameplay.language` (only when Localization is initialised and has locales) |

## Quality presets (`QualityPresets.cs`, one table)
| Quality | Render scale | MSAA | AA | Shadow distance | Lamp shadows |
|---|---|---|---|---|---|
| Low | 75 % | Off | FXAA | 40 m | 0 |
| Medium | 100 % | Off | FXAA | 60 m | 1 |
| High (default) | 100 % | 2x | SMAA | 90 m | 2 |
| Ultra | 100 % | 4x | SMAA | 120 m | 4 |

`graphics.quality` is never stored: it shows the preset the five rows match, else "Custom" (also for players with older
saved values, which are never overwritten). Picking a preset writes only the rows that differ. The arrows skip "Custom"
(`SettingDef.LastOptionIsStatus`), and the menu re-reads its rows on `SettingsService.Changed`. Presets only change
shadows in a way that makes a lower level brighter, never darker.

`SettingsRunner` (internal) = hidden persistent MonoBehaviour giving groups a `Tick` (polling "is X ready?") and `FocusChanged`.

## Add a setting (5 lines)
```csharp
SettingsService.Register(new SettingDef {
  Id = "gameplay.bobbing", Category = SettingCategories.Gameplay, Label = "Head bobbing", Order = 5,
  Type = SettingType.Toggle, Default = 1f, Apply = v => MyStatic.Bobbing = v >= 0.5f });
```
Call it from any `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` method. New tab = add the name to `SettingCategories` (+ `Order`).

## Remove a group
Delete its file in `Groups/` (and the asmdef reference only if nothing else needs it). Nothing else refers to groups.

## Storage
PlayerPrefs: `settings.<id>` (float), `settings.version` = 1 (bump + migrate in `SettingsService.Register` when formats change), `input.bindingOverrides` (InputReader JSON).

## Seams added to other modules
`InputReader.ResetAllBindingOverrides()`, `InputReader.EnumerateBindings(map)` + `BindingInfo`; `DynamicAudioManager.BusesReady/BusesDiscovered/BusNames`; `VoiceChatManager.Current` (null-safe, never creates); `PlayerController` multiplies look by `LookSettings`, inverts Y, sets camera FOV.

## Risks / to verify in Unity
- URP property setters (`renderScale`, `msaaSampleCount`, `shadowDistance`) on the runtime copy; AA changes apply to cameras existing at the time (a camera spawned later gets it on next scene load / next change).
- Resolution/fullscreen: the Editor ignores them. In a build, a Windowed window too big for the desktop work area (e.g. native size) is shrunk and moved back on screen (`ScreenSettingsGroup.FitWindow`), whether it came from the menu, start-up or Alt+Enter; the menu still shows the chosen size. The fit is unit-tested only, not yet seen in a build.
- Brightness 0 = "no override" (scene exposure kept).
- Audio: `DynamicAudioManager` now creates itself (it was in no scene, so no bus slider ever appeared) and its discovery touches `RuntimeManager.CoreSystem` (IsInitialized stays false until something does). The FMOD project has NO banks yet (`FMODStudioSettings.Banks` empty), so there are no buses: `Master` falls back to the FMOD core master channel group; real buses (Music/SFX/...) show up once banks are loaded.
- FOV default 70 replaces the camera's own FOV at startup.
