# Handoff
Goal: voice as clean as Discord (-16 LUFS, no saturation, silence frames) + find the "friend hears rasp" cause.
State: DONE on branch task/voice-clean-like-discord. Pure tests 46/46 outside Unity, Unity csc compile of all users OK.
Next: owner checks in Unity (ears, real mics, two PCs; set Radio.volume 0.36 in FPSTest scene). Merge not done.
Decisions: owner: clean as Discord, ~8 dB quieter. No Unity, no merge/push.
Code map: harness in D:\project\FriendSloppy-voice-samples\harness (run.ps1, tests/run.sh, unity-check/check.py)
