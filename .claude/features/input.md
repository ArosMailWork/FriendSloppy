# Input

Local-only input. Files: `Assets/FriendSloppy/Input/Runtime/` (`PlayerInputReceiver.cs`, `InputReader.cs`, `InputEvent.cs`, `FriendSloppyInput.inputactions`), `Assets/FriendSloppy/Input/Resources/InputReader.asset`, `Assets/FriendSloppy/Networking/Runtime/LocalPlayerInputActivator.cs`.

## Architecture
```
PlayerInput (prefab, Invoke Unity Events) -> PlayerInputReceiver.OnXxx(ctx) -> InputEvents (static hub, InputLayer gating) -> controllers
InputReader (ScriptableObject in Resources) = rebind + PlayerPrefs persistence only
LocalPlayerInputActivator (NetworkBehaviour) enables PlayerInput + receiver only for the local player
```
- Controllers still listen to `InputEvents` (unchanged). Gating (`InputEvents.ActiveLayer`) lives in the receiver handlers, copied 1:1 from the old InputReader.
- Receiver also keeps `PlayerInputState State` (Move, Aim, Scroll, `InputButton` bitmask) with `IsPressed/WasPressed/WasReleased(InputButton)`; "was" is relative to the previous frame (updated in LateUpdate). State is ungated (raw), nothing is sent to the server.
- On enable the receiver calls `InputReader.Instance.RegisterActions(playerInput.actions)`; on disable `UnregisterActions`. This makes rebinding work on the asset instance PlayerInput actually uses (it may be a clone). Saved overrides (PlayerPrefs key `input.bindingOverrides`) are applied on register.
- Without a registered asset InputReader uses a clone of its serialized `defaultActions` (so Tooltip can show key names in menus).

## Actions (map `Player`) -> receiver method to wire
Move->OnMove, Aim->OnAim, Jump->OnJump, Crouch->OnCrouch, Sprint->OnSprint, Interact->OnInteract, Grab->OnGrab (right mouse / gamepad left trigger; `InputEvents.OnGrabEvent(bool)`, `InputButton.Grab`), ItemSelect->OnItemSelect (bindings 1/2/3, matched by control displayName), Scroll->OnScroll (axis, sign only), UseItem->OnUseItem, ThrowItem->OnThrowItem, Console->OnConsole, EscapeMenu->OnEscapeMenu, EmoteWheel->OnEmoteWheel, F1..F4->OnF1..OnF4 (dev only), Ping->OnPing (middle mouse / gamepad right stick press; `InputEvents.OnPingEvent(bool)` press and release, the release is forwarded on any input layer; see [ping.md](ping.md)), SkipUI->OnSkipUI, PushToTalk->OnPushToTalk (voice key, default V; `InputEvents.OnPushToTalkEvent(bool)` = raw held state, the release is forwarded on any input layer; the talk mode lives in Voice).
Each action event list in PlayerInput must contain the `Player Input Receiver` method of the same name (all of Started/Performed/Canceled go to the one Unity Event, the handlers filter by phase).
Asset: `FriendSloppyInput.inputactions` (schemes Keyboard&Mouse, Gamepad; "Generate C# Class" OFF). Template `Assets/InputSystem_Actions.inputactions` is untouched/unused. `Interact` binding index 0 = keyboard (used by Tooltip).

## Prefab setup
1. Player prefab: add `PlayerInput`; Actions = `FriendSloppyInput`; Default Map = `Player`; Behavior = `Invoke Unity Events`; Default Scheme = Keyboard&Mouse; untick Auto-Switch only if desired.
2. Add `PlayerInputReceiver` (auto-required) and `LocalPlayerInputActivator` (needs NetworkIdentity).
3. Untick the enabled checkbox of `PlayerInput` and `PlayerInputReceiver` (disabled by default).
4. In PlayerInput > Events > Player, drag the receiver into every action's list and pick the method from the table above.
5. Only the local player gets enabled (`OnStartLocalPlayer`) and disabled again (`OnStopLocalPlayer`).

## Rebind API (`InputReader.Instance`)
`GetBindingDisplayName(action, idx)`, `GetBindingEffectivePath`, `ApplyBindingOverride(action, idx, path)`, `ResetBindingOverride`, `StartInteractiveRebind(action, idx, onComplete(displayName), onCancelled)`. Save/load is automatic. Interactive rebind disables the action's map and re-enables it afterwards (Esc cancels). Composites cannot be rebound directly.

## Settings seams
`InputReader.ResetAllBindingOverrides()` (clears all overrides + saves) and `EnumerateBindings(mapName)` -> `BindingInfo` (action, index, part name, groups, composite flags) are used by the Settings module ([settings.md](settings.md)).
