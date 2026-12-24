# Changelog

## 1.0.0

- First release as a standalone module: proximity voice for Mirror + FMOD (UniVoice 4.12.0).
- Setup window, package export, demo scene builder.
- Namespace `ProximityVoice`, HUD icons in `ProximityVoice.Icons`.
- Clean voice: gentle automatic gain to -16 LUFS and a look-ahead limiter; no compressors, presence boost or saturation; one noise suppressor.
- A few Opus silence frames end each sentence; the media clock counts every microphone frame.
- Receive side: audio that piles up is played off instead of rebuilt from redundancy; volume above 100 % is limited cleanly.
- "Hear my voice" no longer makes the echo canceller cut your own voice.
