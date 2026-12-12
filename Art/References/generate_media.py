import os
import math
import wave
import struct
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

AUDIO_DIR = r"C:\Users\Void\Documents\IEEE Game\IEEE_NOOSPHERE\Game\Assets\Audio"
BADGE_DIR = r"C:\Users\Void\Documents\IEEE Game\IEEE_NOOSPHERE\Game\Assets\Textures\Badges"
TEX_DIR = r"C:\Users\Void\Documents\IEEE Game\IEEE_NOOSPHERE\Game\Assets\Textures"

os.makedirs(AUDIO_DIR, exist_ok=True)
os.makedirs(BADGE_DIR, exist_ok=True)
os.makedirs(TEX_DIR, exist_ok=True)

SR = 44100


def save_wav(filename, samples):
    samples = np.clip(samples, -0.95, 0.95)
    pcm = (samples * 32767.0).astype(np.int16)
    path = os.path.join(AUDIO_DIR, filename)
    with wave.open(path, "w") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(pcm.tobytes())
    print("Wrote audio:", filename)


def synth_tone(freqs, duration, env_attack=0.01, env_decay=0.1, volume=0.35, harmonics=True):
    t = np.linspace(0, duration, int(SR * duration), endpoint=False)
    sig = np.zeros_like(t)
    for f in freqs:
        sig += np.sin(2 * np.pi * f * t)
        if harmonics:
            sig += 0.35 * np.sin(2 * np.pi * f * 2.0 * t)
            sig += 0.15 * np.sin(2 * np.pi * f * 3.0 * t)
    sig /= max(1, len(freqs))
    env = np.ones_like(t)
    a_n = max(1, int(SR * env_attack))
    d_n = max(1, int(SR * env_decay))
    env[:a_n] = np.linspace(0, 1, a_n)
    env[-d_n:] = np.linspace(1, 0, d_n)
    return sig * env * volume


def generate_all_audio():
    # UI Hover
    t = np.linspace(0, 0.08, int(SR * 0.08), endpoint=False)
    hover = np.sin(2 * np.pi * np.linspace(680, 920, len(t)) * t) * np.linspace(1, 0, len(t)) * 0.22
    save_wav("ui_hover.wav", hover)

    # UI Click / Confirm
    c1 = synth_tone([523.25, 1046.5], 0.12, 0.005, 0.09, 0.28)
    save_wav("ui_click.wav", c1)

    # UI Back
    t = np.linspace(0, 0.14, int(SR * 0.14), endpoint=False)
    back = np.sin(2 * np.pi * np.linspace(540, 320, len(t)) * t) * np.linspace(0.9, 0, len(t)) * 0.25
    save_wav("ui_back.wav", back)

    # Quiz Correct (uplifting triad arpeggio)
    notes = [523.25, 659.25, 783.99, 1046.50]
    parts = [synth_tone([n], 0.16, 0.008, 0.11, 0.28) for n in notes]
    # overlap slightly
    out = np.zeros(int(SR * 0.58))
    step = int(SR * 0.10)
    for i, p in enumerate(parts):
        out[i * step:i * step + len(p)] += p
    save_wav("quiz_correct.wav", out)

    # Quiz Wrong (gentle soft descending)
    w1 = synth_tone([330.0, 293.66], 0.22, 0.01, 0.16, 0.22, harmonics=False)
    w2 = synth_tone([246.94], 0.28, 0.01, 0.20, 0.20, harmonics=False)
    wrong = np.concatenate([w1, w2])
    save_wav("quiz_wrong.wav", wrong)

    # Node Activate (warm futuristic chord swell)
    n1 = synth_tone([261.63, 392.00, 523.25, 659.25], 1.25, 0.08, 0.85, 0.30)
    t = np.linspace(0, 1.25, len(n1), endpoint=False)
    sweep = np.sin(2 * np.pi * np.linspace(220, 880, len(t)) * t) * np.exp(-2.2 * t) * 0.18
    save_wav("node_activate.wav", n1 + sweep)

    # Finale Fanfare (Knowledge Core Full Awakening)
    chords = [
        ([261.63, 329.63, 392.00], 0.65),
        ([293.66, 369.99, 440.00], 0.65),
        ([392.00, 493.88, 587.33], 0.70),
        ([523.25, 659.25, 783.99, 1046.50], 1.80),
    ]
    segs = [synth_tone(f, d, 0.05, d * 0.65, 0.28) for f, d in chords]
    save_wav("finale_fanfare.wav", np.concatenate(segs))

    # Footstep (clean subtle tech tap)
    t = np.linspace(0, 0.07, int(SR * 0.07), endpoint=False)
    rng = np.random.default_rng(42)
    noise = rng.normal(0, 1, len(t)) * np.exp(-65 * t) * 0.12
    thump = np.sin(2 * np.pi * 130 * t) * np.exp(-55 * t) * 0.22
    save_wav("footstep_tech.wav", noise + thump)

    # Ambient Loop (12s seamless futuristic pad)
    dur = 12.0
    t = np.linspace(0, dur, int(SR * dur), endpoint=False)
    # Use frequencies whose integer cycles fit cleanly in 12s for seamless looping!
    base_freqs = [130.0, 195.0, 260.0, 325.0, 390.0]
    amb = np.zeros_like(t)
    for idx, f in enumerate(base_freqs):
        lfo = 0.65 + 0.35 * np.sin(2 * np.pi * ((idx + 1) / dur) * t)
        amb += np.sin(2 * np.pi * f * t) * lfo * (0.14 / (idx + 1))
    save_wav("noosphere_ambient.wav", amb)


def draw_badge(filename, primary_rgb, secondary_rgb, symbol_type):
    size = 512
    img = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)
    cx, cy = size // 2, size // 2

    # Outer glowing hexagon
    pts_outer = []
    pts_inner = []
    for i in range(6):
        ang = math.radians(60 * i - 30)
        pts_outer.append((cx + 220 * math.cos(ang), cy + 220 * math.sin(ang)))
        pts_inner.append((cx + 190 * math.cos(ang), cy + 190 * math.sin(ang)))

    draw.polygon(pts_outer, fill=(8, 18, 42, 245), outline=primary_rgb + (255,), width=12)
    draw.polygon(pts_inner, fill=(14, 28, 62, 255), outline=secondary_rgb + (220,), width=5)

    # Inner emblem per community
    c1 = primary_rgb + (255,)
    c2 = (244, 248, 255, 255)
    if symbol_type == "CIS":  # Neural nodes
        nodes = [(cx, cy - 80), (cx - 75, cy - 10), (cx + 75, cy - 10), (cx - 50, cy + 75), (cx + 50, cy + 75), (cx, cy)]
        for a in range(len(nodes)):
            for b in range(a + 1, len(nodes)):
                draw.line([nodes[a], nodes[b]], fill=secondary_rgb + (180,), width=5)
        for nx, ny in nodes:
            draw.ellipse([nx - 18, ny - 18, nx + 18, ny + 18], fill=c2, outline=c1, width=5)
    elif symbol_type == "CS":  # Code brackets < />
        draw.line([(cx - 45, cy - 55), (cx - 105, cy), (cx - 45, cy + 55)], fill=c1, width=16)
        draw.line([(cx + 45, cy - 55), (cx + 105, cy), (cx + 45, cy + 55)], fill=c1, width=16)
        draw.line([(cx + 25, cy - 75), (cx - 25, cy + 75)], fill=c2, width=14)
    elif symbol_type == "RAS":  # Robotic gear / joint
        draw.ellipse([cx - 75, cy - 75, cx + 75, cy + 75], outline=c1, width=18)
        draw.ellipse([cx - 28, cy - 28, cx + 28, cy + 28], fill=c2)
        for i in range(8):
            a = math.radians(i * 45)
            x1, y1 = cx + 68 * math.cos(a), cy + 68 * math.sin(a)
            x2, y2 = cx + 98 * math.cos(a), cy + 98 * math.sin(a)
            draw.line([(x1, y1), (x2, y2)], fill=c1, width=20)
    elif symbol_type == "IAS":  # Smart factory skyline + pulse
        bars = [(-85, 20), (-35, -35), (15, -10), (65, -65)]
        for bx, top in bars:
            draw.rectangle([cx + bx - 18, cy + top, cx + bx + 18, cy + 80], fill=c1, outline=c2, width=3)
        draw.line([(cx - 95, cy - 60), (cx - 35, cy - 85), (cx + 25, cy - 50), (cx + 90, cy - 95)], fill=c2, width=10)
    elif symbol_type == "WIE":  # Connected stars / upward triad
        draw.ellipse([cx - 68, cy - 68, cx + 68, cy + 68], outline=c1, width=12)
        draw.polygon([(cx, cy - 95), (cx + 80, cy + 60), (cx - 80, cy + 60)], outline=c2, width=10)
        draw.ellipse([cx - 20, cy - 20, cx + 20, cy + 20], fill=c1)
    elif symbol_type == "SIGHT":  # Globe + heart/humanity ring
        draw.ellipse([cx - 78, cy - 78, cx + 78, cy + 78], outline=c1, width=12)
        draw.arc([cx - 42, cy - 78, cx + 42, cy + 78], 0, 360, fill=c2, width=8)
        draw.line([(cx - 78, cy), (cx + 78, cy)], fill=c2, width=8)
        draw.ellipse([cx - 20, cy - 20, cx + 20, cy + 20], fill=c1)
    else:  # NOOSPHERE master badge
        for r in [95, 65, 34]:
            draw.ellipse([cx - r, cy - r, cx + r, cy + r], outline=c1 if r != 65 else c2, width=10)
        for i in range(6):
            a = math.radians(i * 60)
            px, py = cx + 115 * math.cos(a), cy + 115 * math.sin(a)
            draw.ellipse([px - 14, py - 14, px + 14, py + 14], fill=c2, outline=c1, width=4)

    img.save(os.path.join(BADGE_DIR, filename))
    print("Wrote badge:", filename)


def generate_textures():
    # Futuristic hex/grid platform texture (albedo + emissive)
    size = 512
    albedo = Image.new("RGB", (size, size), (14, 24, 52))
    emissive = Image.new("RGB", (size, size), (0, 0, 0))
    da = ImageDraw.Draw(albedo)
    de = ImageDraw.Draw(emissive)

    step = 64
    for x in range(0, size, step):
        da.line([(x, 0), (x, size)], fill=(28, 52, 98), width=3)
        de.line([(x, 0), (x, size)], fill=(0, 85, 140), width=2)
    for y in range(0, size, step):
        da.line([(0, y), (size, y)], fill=(28, 52, 98), width=3)
        de.line([(0, y), (size, y)], fill=(0, 85, 140), width=2)

    for x in range(0, size, step):
        for y in range(0, size, step):
            da.rectangle([x + 6, y + 6, x + step - 6, y + step - 6], outline=(38, 70, 125), width=1)
            de.ellipse([x - 3, y - 3, x + 3, y + 3], fill=(0, 229, 255))

    albedo.save(os.path.join(TEX_DIR, "tech_grid_albedo.png"))
    emissive.save(os.path.join(TEX_DIR, "tech_grid_emissive.png"))
    print("Wrote platform textures")


if __name__ == "__main__":
    generate_all_audio()
    draw_badge("badge_cis.png", (138, 92, 255), (0, 229, 255), "CIS")
    draw_badge("badge_cs.png", (0, 229, 255), (30, 136, 229), "CS")
    draw_badge("badge_ras.png", (255, 145, 0), (0, 176, 255), "RAS")
    draw_badge("badge_ias.png", (0, 191, 165), (255, 196, 0), "IAS")
    draw_badge("badge_wie.png", (179, 136, 255), (255, 64, 129), "WIE")
    draw_badge("badge_sight.png", (0, 230, 118), (64, 196, 255), "SIGHT")
    draw_badge("badge_noosphere.png", (0, 229, 255), (124, 77, 255), "NOOSPHERE")
    generate_textures()
