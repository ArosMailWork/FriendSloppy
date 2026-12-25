# Changelog

## Unreleased

- Natural distance fade: full volume up to 2 m (was 8 m), then -6 dB per doubling of distance, silent at 18 m (was 50 m). New `VoiceSpatial.Rolloff`; `falloff` is now empty by default (keys still override it).
- Voice effects can fade: `VoicePlayer.SetFx(index, duration, fade)` glides between effects (wet/dry mix) instead of switching. `FxTimeLeft` tells the server how long a timed effect has left.

## 1.0.0

- First release as a standalone module: proximity voice for Mirror + FMOD (UniVoice 4.12.0).
- Setup window, package export, demo scene builder.
- Namespace `ProximityVoice`, HUD icons in `ProximityVoice.Icons`.
- Clean voice: gentle automatic gain to -16 LUFS and a look-ahead limiter; no compressors, presence boost or saturation; one noise suppressor.
- A few Opus silence frames end each sentence; the media clock counts every microphone frame.
- Receive side: audio that piles up is played off instead of rebuilt from redundancy; volume above 100 % is limited cleanly.
- Fixed crackle and break-up of every played voice (mic test and other players): the FMOD stream buffer (960 samples) was smaller than the mixer block (1024). It is now two mixer blocks, at least 2048, and the jitter delay covers one read (about 60 ms minimum).
- "Hear my voice" no longer makes the echo canceller cut your own voice.
