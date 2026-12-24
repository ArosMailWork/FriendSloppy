"""Writes the radio's music loop (standard library only). Run from the repo root:
    python "Assets/FriendSloppy/Features/Radio/Tools~/make_radio_loop.py"
The loop is rendered into a ring buffer: note tails wrap to the start, so there is no seam.
"""
import array
import math
import random
import wave

OUT = "Assets/StreamingAssets/Music/radio_loop.wav"
RATE = 32000
BPM = 90
BARS = 12                      # 12 bars of 4 beats at 90 BPM = 32 s
TARGET_RMS_DB = -11.0          # voice chat is levelled to about -8 LUFS; the radio sits a little below
PEAK_DB = -1.0

BEAT = 60.0 / BPM
TOTAL = int(round(BARS * 4 * BEAT * RATE))
CHORDS = [(48, 52, 55), (45, 48, 52), (41, 45, 48), (43, 47, 50)]  # C, Am, F, G (MIDI notes)
# One melody note per beat (None = rest), three passes through the chords.
MELODY = [
    76, None, 79, None, 76, 72, None, None, 72, None, 69, None, 71, 74, None, None,
    79, None, 76, 74, 72, None, 76, None, 77, 76, 72, None, 74, None, None, None,
    76, 79, 84, None, 81, None, 76, None, 77, None, 81, 77, 79, None, 74, None,
]

buf = [0.0] * TOTAL


def freq(note):
    return 440.0 * 2 ** ((note - 69) / 12.0)


def add(start_beat, seconds, note, gain, attack, decay, harmonics):
    start = int(start_beat * BEAT * RATE)
    length = int(seconds * RATE)
    release = int(0.05 * RATE)
    step = 2 * math.pi * freq(note) / RATE
    for i in range(length):
        t = i / RATE
        env = min(1.0, t / attack) * math.exp(-t / decay) * min(1.0, (length - i) / release)
        tone = sum(level * math.sin(step * i * n) for n, level in harmonics)
        buf[(start + i) % TOTAL] += gain * env * tone


def shaker(start_beat, gain, rng):
    start = int(start_beat * BEAT * RATE)
    last = 0.0
    for i in range(int(0.06 * RATE)):
        noise = rng.uniform(-1, 1)
        buf[(start + i) % TOTAL] += gain * (noise - last) * math.exp(-i / (0.012 * RATE))
        last = noise


rng = random.Random(7)
for bar in range(BARS):
    first = bar * 4
    chord = CHORDS[bar % len(CHORDS)]
    for note in chord:  # soft pad
        add(first, 4.3 * BEAT, note + 12, 0.10, 0.25, 6.0, [(1, 1.0), (2, 0.2)])
    for beat, note in ((0, chord[0]), (2, chord[2]), (3, chord[0])):  # bass
        add(first + beat, 0.9 * BEAT, note - 12, 0.28, 0.01, 0.6, [(1, 1.0), (2, 0.3)])
    for eighth in range(8):
        shaker(first + eighth / 2, 0.05 if eighth % 2 else 0.025, rng)
for beat, note in enumerate(MELODY):
    if note is not None:
        add(beat, 1.6, note, 0.22, 0.005, 0.45, [(1, 1.0), (2, 0.35), (3, 0.12)])


def rms(data):
    return math.sqrt(sum(x * x for x in data) / len(data))


# Raise to the target loudness; tanh rounds off the peaks so they stay below PEAK_DB.
peak = 10 ** (PEAK_DB / 20)
target = 10 ** (TARGET_RMS_DB / 20)
gain = target / rms(buf)
for _ in range(4):
    out = [peak * math.tanh(x * gain / peak) for x in buf]
    gain *= target / rms(out)

pcm = array.array("h", (int(round(x * 32767)) for x in out))
with wave.open(OUT, "wb") as f:
    f.setnchannels(1)
    f.setsampwidth(2)
    f.setframerate(RATE)
    f.writeframes(pcm.tobytes())

jumps = [abs(out[i] - out[i - 1]) for i in range(1, TOTAL)]
jumps.sort()
print(f"{OUT}: {TOTAL / RATE:.2f} s, peak {20 * math.log10(max(map(abs, out))):.2f} dBFS, "
      f"RMS {20 * math.log10(rms(out)):.2f} dBFS")
print(f"sample step at the seam {abs(out[0] - out[-1]):.4f}; inside the loop: median {jumps[len(jumps) // 2]:.4f}, "
      f"99.9% {jumps[int(len(jumps) * 0.999)]:.4f}, max {jumps[-1]:.4f}")
