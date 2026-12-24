# Plan 2026-12-24: sounds, pushing, hand reach, carry friends, radio

Status legend: [x] committed on Dev, [ ] not started.
Work directly on `Dev` in the live Editor, one Unity worker at a time. One commit per item, no push (Sếp pushes).

## Items
- [x] Voice: -8 LUFS loudness, RNNoise, native Opus (FEC), WebRTC echo cancellation, drift correction, DLLs in git (HEAD 9850336, 180/180 EditMode tests).
- [x] 0. Voice distance: full volume to 8 m, eased by an AnimationCurve to silence at 50 m (Sếp asked for "like VRChat"), plus
      `VoicePlayer.SetVoiceGain` (0..24 dB). Commit 077289e. Tested: EditMode only; NOT heard in a session with real mics, `SetVoiceGain` never called.
- [x] 1. Sounds: bat swing, bat hits player / object, stagger, prop impact by speed. Generated wav placeholders. Commit b81741d.
      Tested: two builds over LAN on one PC, scripted; sound starts checked on host and client. NOT judged by ear (speakers muted).
- [x] 2. Bat and held items push loose props (`HeldItemPush`), force by speed and mass, server decides. Commit b81741d.
      Tested: LAN, host holding the bat and client holding the ball, by turning the view. Walking into props not tried.
- [x] 3. Hand reaches for the pressed button (`HandReach`), visible to others. Hands never scale. Commit e84ab16.
      Tested: LAN both ways (measured, plus screenshots of the host's hand from the client).
- [x] 4. Pick up, carry and throw a staggered friend.
- [x] 5. Radio item that plays music. Tested 2026-12-24: batch Play Mode and LAN on one PC, levels measured with a silent
      output (table in `.claude/features/radio.md`). NOT judged by ear, not by hand, not on two machines.
- [x] 6. New test build zip with everything: `Builds/FriendSloppy-Test-2026-12-24.zip` (2026-12-24, 235/235 EditMode tests).
      Extracted shipped exe loads the first scene headless without exceptions; menu -> Host LAN -> FPSTest + client join
      proven on a temporary test build of the same code. NOT tried by hand, on two machines or over Steam.

## 4. Carry a staggered friend (like Gamble With Your Friends) - DONE (batch Play Mode + LAN on one PC; not tried by hand)
- One player alone lifts a staggered player with RMB, carries them in front and throws with the Q charge.
  The heavy-prop rule (2-3 players) does not apply to players. Several may still hold the same body.
- A staggered player gets up ONLY while on the ground. Lifted or in the air = staggered without limit. After a throw: gets up after landing.
- Confirmed by Sếp: held but resting on the ground with the stagger time over = gets up and breaks the grip.
- `PlayerStagger.Update` now returns whenever `IsHeldServer` and does not check for ground: both need changing.
  Need a short stable ground contact (~0.3 s). The carrier does not count as ground; props, stairs and slopes do.
- Edge cases: carrier leaves or is staggered, held player leaves, falling off the map, carrier flying by standing on the body, physics fight between both.
- Check: rule unit tests, StaggerDummy, LAN both ways (hold 15 s = still staggered, put down = up, throw = up after landing).

## 5. Radio item
- Purpose: compare radio sound with voice chat and test sound over distance.
- Normal hand item (pick up, drop, throw), use button toggles music. On/off and playback position synced, late joiners included. One in FPSTest near spawn, off by default.
- Music: self-generated 20-40 s loop, replaceable by a file of Sếp's in one place.
- Distance: same curve as voice, `VoiceSpatial.DistanceGain(distance)`. Volume setting: SFX or music, not voice.
- Slightly quieter than voice at the same distance, one tweakable value. Measure both at 1, 8, 20, 35, 50 m.
- Known: echo cancellation removes only other players' voices, so a radio on loudspeakers can enter the mic.

## 6. Build
- Steps in `.claude/features/main-menu.md`. New zip name, never overwrite old ones, steam_appid.txt = 480.
- README: everyone needs the same build; headphones or "Echo cancellation" on; Visual C++ x64 runtime for best voice.
- Look at the Addressables/Localization errors: a batch-mode `BuildPlayer` without Addressables content logs "RuntimeData is null" at start.
- A client Development build exits with a segmentation fault (exit 139) after shutdown, after a LAN session; cause unknown.
- A build rewrites `ProjectSettings/ProjectSettings.asset`: restore sha1 aab365dce27d13b322cc8dc53a80be2a629958ba.

## Not verified yet
Real mics and ears with the new voice chain, Steam with the new build, "Echo cancellation" row by eye, PC without VCRUNTIME140.
If -8 LUFS sounds rough: `VoiceCaptureChain.TargetLoudness` -10 is much cleaner.
