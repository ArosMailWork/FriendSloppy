# Handoff
Goal: voice as clean as Discord (-16 LUFS, no saturation, silence frames) + reproduce "friend hears rasp over network".
State: branch task/voice-clean-like-discord (from aa26654). New chain committed. Harness in D:\project\FriendSloppy-voice-samples\harness (old vs new tables OK).
Next: 1. network simulation in harness (old+new): fps bursts, hitches, jitter, loss, drift, gate gaps; fix gate/EncodeFilter/jitter buffer only if proven, with tests
2. tests (VoiceDspTests, VoiceNativeTests, gate, codec), MicLevelMeter check, Radio volume, FMOD limiter check (harness `fmod` mode)
3. docs: voice-chat.md, module README, CHANGELOG; Unity csc compile; README.txt (Vietnamese) + listening files; report (<3500 chars)
Decisions: owner: clean as Discord, ~8 dB quieter (overrides -8 LUFS). No Unity, no merge/push.
Code map: Runtime/Dsp/{VoiceCaptureChain,AutoGain,PeakLimiter}, TalkFilter, LevelGateFilter, Net/{VoiceCodec,VoiceJitterBuffer}
