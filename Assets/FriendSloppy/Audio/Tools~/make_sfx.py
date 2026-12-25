"""Writes the synthesized UI / shop / door sounds into Assets/StreamingAssets/Sfx.
Run from the repo root: python "Assets/FriendSloppy/Audio/Tools~/make_sfx.py" (standard library only).
Every file: 44.1 kHz mono 16 bit, peak -6 dBFS like the other game sounds."""
import math
import random
import struct
import wave

RATE = 44100
PEAK = 0.5  # -6 dBFS


def tone(length, start_hz, end_hz, decay, attack=0.002, gain=1.0):
    """A sine gliding from start_hz to end_hz that dies away with time constant `decay`."""
    out, phase = [], 0.0
    for i in range(int(length * RATE)):
        t = i / RATE
        phase += 2 * math.pi * (end_hz + (start_hz - end_hz) * math.exp(-t / (length * 0.25))) / RATE
        out.append(gain * math.sin(phase) * min(1.0, t / attack) * math.exp(-t / decay))
    return out


def noise(length, decay, smooth, attack=0.002, gain=1.0, seed=1):
    """Low-passed noise; `smooth` near 0 = bright hiss, near 1 = dull rumble."""
    rng, last, out = random.Random(seed), 0.0, []
    for i in range(int(length * RATE)):
        t = i / RATE
        last = last * smooth + rng.uniform(-1, 1) * (1 - smooth)
        out.append(gain * last * min(1.0, t / attack) * math.exp(-t / decay))
    return out


def creak(length, start_hz, end_hz, gain):
    """A wooden hinge: a buzzy tone with an uneven wobble, swelling and fading."""
    out, phase = [], 0.0
    for i in range(int(length * RATE)):
        x = i / (length * RATE)
        hz = start_hz + (end_hz - start_hz) * x + 25 * math.sin(2 * math.pi * 23 * x * length)
        phase += hz / RATE
        saw = 2 * (phase % 1) - 1
        out.append(gain * saw * math.sin(math.pi * x) * (0.65 + 0.35 * math.sin(2 * math.pi * 37 * x * length)))
    return out


def mix(length, *layers):
    """Sums (start_seconds, samples) layers into a file of `length` seconds."""
    out = [0.0] * int(length * RATE)
    for start, samples in layers:
        offset = int(start * RATE)
        for i, value in enumerate(samples):
            if offset + i < len(out):
                out[offset + i] += value
    fade = int(0.005 * RATE)
    for i in range(fade):
        out[-1 - i] *= i / fade
    return out


def write(name, samples, drive=0.0):
    """`drive` above 0 rounds off the peaks, so the whole sound gets louder at the same peak level."""
    if drive > 0:
        top = max(abs(v) for v in samples)
        samples = [math.tanh(drive * v / top) for v in samples]
    scale = PEAK / max(abs(v) for v in samples) * 32767
    with wave.open(f"Assets/StreamingAssets/Sfx/{name}.wav", "wb") as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(RATE)
        f.writeframes(struct.pack(f"<{len(samples)}h", *(int(v * scale) for v in samples)))


# The goods change: one deep thump.
write("shop_refresh", mix(0.45, (0, tone(0.45, 150, 48, 0.13, 0.004)), (0, noise(0.08, 0.02, 0.9, gain=1.5))))
# Pressing an in-world button: a dry two part click.
write("button_press", mix(0.09, (0, noise(0.02, 0.004, 0.35, 0.0005, 1.2)), (0, tone(0.05, 950, 700, 0.012, 0.001, 0.6)),
                          (0.035, noise(0.02, 0.004, 0.55, 0.0005, 0.7, 2)), (0.035, tone(0.04, 420, 320, 0.012, 0.001, 0.5))))
# The wardrobe doors swing open: latch, whoosh, short creak.
write("wd_open", mix(0.38, (0, noise(0.03, 0.008, 0.5, gain=1.3)), (0, tone(0.08, 320, 180, 0.025, gain=0.7)),
                     (0.02, noise(0.3, 0.14, 0.86, 0.09, 2.2, 3)), (0.04, creak(0.3, 240, 420, 0.55))), drive=3.5)
# A room door opens: handle click, long creak, a little wood.
write("door_open", mix(0.6, (0, noise(0.03, 0.007, 0.4, gain=1.2)), (0.07, tone(0.1, 190, 110, 0.04, gain=0.9)),
                       (0.09, creak(0.48, 130, 250, 0.45)), (0.09, noise(0.45, 0.25, 0.92, 0.1, 1.2, 4))))
# Menu: a tiny high tick on hover, a rounder pop on click.
write("ui_hover", mix(0.04, (0, tone(0.04, 1500, 1500, 0.008, 0.001))))
write("ui_click", mix(0.08, (0, tone(0.08, 500, 900, 0.02, 0.001)), (0, noise(0.01, 0.002, 0.3, 0.0005, 0.5))))
# A bottle breaks: a sharp crack, bright hiss and a scatter of tinkling shards.
write("bottle_break", mix(0.6, (0, noise(0.12, 0.025, 0.05, 0.0005, 1.6, 5)), (0, tone(0.15, 2100, 1700, 0.03, 0.001, 0.5)),
                          (0.02, noise(0.4, 0.1, 0.2, gain=0.6, seed=6)),
                          *((start, tone(0.12, hz, hz, 0.022, 0.0005, 0.35))
                            for start, hz in ((0.04, 3900), (0.09, 5200), (0.15, 3300), (0.21, 4600), (0.3, 5800), (0.38, 4100)))), drive=2.0)
# An object burns in the mana circle: a dull whoosh with a tone falling under it.
write("ritual_burn", mix(1.2, (0, noise(1.2, 0.5, 0.85, 0.06, 3.0, 7)), (0, tone(1.2, 320, 70, 0.45, 0.06, 0.4))))
# Picking up a bottle: a small glassy clink.
write("bottle_pickup", mix(0.18, (0, tone(0.18, 2400, 2350, 0.04, 0.001)), (0.015, tone(0.12, 3600, 3550, 0.025, 0.001, 0.5))))
