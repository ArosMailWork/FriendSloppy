# W2c - player input receiver

Done: `PlayerInputReceiver` (Input/Runtime), `InputReader` rewritten as rebind/persistence service (OnXxx removed, `RegisterActions/UnregisterActions`, serialized `defaultActions`, PlayerPrefs overrides re-enabled, map disable/enable around rebind), `LocalPlayerInputActivator` (Networking/Runtime), `FriendSloppyInput.inputactions` (+meta; template asset had Move/Look/Attack only), `Input/Resources/InputReader.asset` (+meta, hand-written YAML so `Resources.Load("InputReader")` works), docs `.claude/features/input.md`.
Unverified (no Unity): compile, hand-written .asset/.meta YAML (inputactions main fileID -944628639613478452), PlayerInput clone behavior, `ItemSelect` displayName "1/2/3".
Manual: prefab wiring per `.claude/features/input.md`.
