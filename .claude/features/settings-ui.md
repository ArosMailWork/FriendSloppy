# Settings UI (escape menu + settings menu)

Code: `Assets/FriendSloppy/UI/Settings/` (asmdef `FriendSloppy.UI.Settings`). Data comes from [settings.md](settings.md); input from [input.md](input.md). Built into the FPS test by `FPSTestSceneBuilder.BuildMenus` (object `MenuCanvas`, sort order 100, above the HUD).

## Files
| File | Purpose |
|---|---|
| `MenuStyle.cs` | Rolade-Bold / Rolade-Medium font fields, null = TMP default. Must stay in its own file: a component in another class's file cannot be saved in a scene reliably (caused NullReference in both menus). |
| `UiKit.cs` | Colors + tiny UGUI builders (box, label, button, slider, toggle, input), `FadePanel` (CanvasGroup fade, unscaled time). Public: the main menu uses it too. Restyle here. |
| `EscapeMenu.cs` | Resume / Settings / Leave / Quit. Subscribes `InputEvents.OnEscapeMenuEvent`. |
| `SettingsMenu.cs` | Tabs + rows built at runtime from `SettingsService` (no prefabs). |
| `MeterBar.cs` | Live bar of a Meter row: fill, threshold line, green above it. |
| `ConfirmDialog.cs` | Modal Yes/No with optional countdown. |
| `CrosshairBinding.cs` | Shows/hides the HUD crosshair from `HudSettings.ShowCrosshair`. |

## Screen scaling (all game canvases)
- One rule: `UiKit.ScaleCanvas(canvasObject)` = ScaleWithScreenSize, reference `UiKit.ReferenceResolution` 1920x1080, `Expand`. The whole 1920x1080 area always fits; 21:9 gets extra width, 16:10 / 4:3 extra height. 1920x1080 looks as designed.
- Every new canvas (builder or runtime) calls it. Used by MainMenu + LoadingOverlay, InteractHUD, MenuCanvas, VoiceHudCanvas.
- Anchor screen elements to a corner or the centre; stretch backgrounds. IMGUI text copies the rule with `GUI.matrix` (`FPSTestCameraBinder`).
- SceneFlow sample scenes are not converted.

## Behaviour
- Canvas object needs `MenuStyle + ConfirmDialog + SettingsMenu + EscapeMenu` (`RequireComponent` adds the rest). `EscapeMenu` creates an `EventSystem` + `InputSystemUIInputModule` if the scene has none.
- Open: `ActiveLayer = UI` (previous layer remembered, restored on close; ignored during `Cutscene`). The receiver gates all gameplay input on the layer and `PlayerController.UpdateCursorLock` unlocks the cursor, so nothing else needed changing. Held move/sprint/crouch are zeroed on open (their release would be gated).
- Esc closes the top-most: confirm dialog (= No) -> settings -> escape menu -> game. Esc is ignored by the menu while a key is being rebound (the rebind listener cancels on Esc and the Player action map is disabled meanwhile).
- Leave: confirm, raise the static `EscapeMenu.LeaveConfirmed` (NetworkBootstrap uses it to tell a chosen leave from a lost connection), then `StopHost` / `StopClient` / `StopServer` depending on state. Quit: confirm, stops Play mode in the Editor.
- Settings: tabs = `SettingCategories.Order` that have settings; rows by `Order`; widget by `SettingType` (Slider + value text via `Format`, Toggle, Choice with `<` `>` arrows (long values shrink, then "..."), KeyBind = key button -> "Press a key..." -> `InputReader.StartInteractiveRebind`, per-row Reset, orange "Also used by X" when another Controls row has the same effective path). When `SettingsService.Registered` fires (audio buses, players join/leave) only the changed rows are added/removed (scroll and dragged sliders survive); full rebuild on every open (Choice providers re-read). Values apply live; `SettingsService.Save()` on close.
- Closing the menu (or leaving the scene with it open) sets every `ResetOnClose` setting back to Default.
- `NeedsConfirm` settings (resolution, window mode): 10 s "Keep these settings?" dialog; No / timeout restores the previous value.
- Tab buttons are kept between rebuilds (recreated only when the category list changes); switching tab re-tints them and rebuilds the rows, scrolled to the top. `UiKit.Tint` applies the new colors with no fade (then restores the 0.08 s hover/pressed fade), so buttons never flash white.
- Footer: Reset tab (confirm -> `SettingsService.ResetCategory`), Back.
- Panels fade with a code `CanvasGroup` fade; the copied clips in `Art/UI/Animation` (toggle/button animator) are NOT used (they animate legacy Toggle/Button states, not panels).

## Menu sounds
`UiKit.MakeButton/MakeSlider/MakeToggle/MakeInput` add `UiSound` (hover `ui_hover`, press `ui_click`, 2D, [audio](audio.md)); widgets built with UiKit need nothing else. Silent when a menu appears under a resting mouse; a slider drag clicks once.

## Extend
- New setting = new `SettingDef` in a group (see settings.md), no UI work. New widget type = add `SettingType` + one `Build*` method + a case in `SettingsMenu.BuildRow`. New escape-menu entry = one `AddButton` line in `EscapeMenu.BuildFrame`.
- Remove: delete the `UI/Settings` folder and the `BuildMenus()` call + asmdef reference in `FPSTestSceneBuilder`.

## Known gaps
- Only Keyboard&Mouse bindings are listed (gamepad bindings are not exposed); no swap offer on conflict, only a warning.
- If a movement key is still held when the menu closes, the player must release and press it again.
- No scrollbar (mouse wheel only); no gamepad/keyboard navigation of the menu.
