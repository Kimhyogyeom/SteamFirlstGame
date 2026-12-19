"""
CC0 원본 효과음(OpenGameArt)을 겹치고 다듬어 게임 효과음을 만든다.
  python -I Tools/build_sfx.py <원본폴더>     (numpy, soundfile, scipy 필요)
원본폴더/<OpenGameArt 글 이름>/<파일> 구조. 출처는 Audio/CREDITS.md 에 적힌다.
결과: Assets/_RecordedRoom/Audio/Resources/Sfx/<이름>/<이름>_N.ogg  (같은 폴더의 소리는 번갈아 재생)
"""
import glob, os, shutil, sys
import numpy as np, soundfile as sf
from scipy.signal import butter, fftconvolve, resample_poly, sosfilt

SR = 44100
SRC = sys.argv[1]
AUDIO = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_RecordedRoom", "Audio")
OUT = os.path.join(AUDIO, "Resources", "Sfx")
rng = np.random.default_rng(1999)
used, report = set(), []
M, S, S2, C, R, N = "100-cc0-metal-and-wood-sfx", "100-cc0-sfx", "100-cc0-sfx-2", "80-cc0-creature-sfx", "50-rpg-sound-effects", "nhfea-sound"


def load(pack, name, start=0.0, length=None):
    path = sorted(glob.glob(os.path.join(SRC, pack, name + ".*")))[0]
    used.add(pack)
    a, sr = sf.read(path, always_2d=True, dtype="float32")
    a = a.mean(1)
    if sr != SR:
        g = np.gcd(sr, SR)
        a = resample_poly(a, SR // g, sr // g)
    a = a[int(start * SR): None if length is None else int((start + length) * SR)]
    if start == 0 and length is None:  # 앞뒤 무음 제거
        loud = np.flatnonzero(np.abs(a) > 0.015 * np.abs(a).max())
        a = a[max(0, loud[0] - 60): loud[-1] + 400]
    return a / (np.abs(a).max() + 1e-9)


def pitch(a, k):
    """k<1 이면 낮고 느리게."""
    return np.interp(np.arange(0, len(a) - 1, k), np.arange(len(a)), a).astype(np.float32)


def band(a, lo=None, hi=None):
    if lo: a = sosfilt(butter(2, lo, "high", fs=SR, output="sos"), a)
    if hi: a = sosfilt(butter(2, hi, "low", fs=SR, output="sos"), a)
    return a


def mix(*layers):
    """(소리, 크기, 시작초) 들을 겹친다."""
    n = max(int(t * SR) + len(a) for a, _, t in layers)
    out = np.zeros(n)
    for a, g, t in layers:
        i = int(t * SR)
        out[i:i + len(a)] += a * g
    return out


def reverb(a, seconds=1.2, wet=0.35, dark=3500):
    n = int(seconds * SR)
    ir = band(rng.normal(size=n) * np.exp(-np.arange(n) / n * 6.5), 120, dark)
    w = fftconvolve(a, ir)
    return np.pad(a, (0, n - 1)) * (1 - wet) + w / (np.abs(w).max() + 1e-9) * np.abs(a).max() * wet


def fade(a, i=0.005, o=0.05):
    a = a.copy()
    i, o = int(i * SR), int(o * SR)
    a[:i] *= np.linspace(0, 1, i)
    a[-o:] *= np.linspace(1, 0, o)
    return a


def loop(a, x=0.5):
    """끝과 앞을 겹쳐 이음매 없이 반복되게."""
    x = int(x * SR)
    out = a[:-x].copy()
    t = np.linspace(0, np.pi / 2, x)
    out[:x] = a[:x] * np.sin(t) + a[-x:] * np.cos(t)
    return out


def drive(a, k):
    a = a / (np.abs(a).max() + 1e-9)
    return np.tanh(a * k) / np.tanh(k)


def save(name, *variants, peak=0.9):
    d = os.path.join(OUT, name)
    os.makedirs(d, exist_ok=True)
    for old in glob.glob(os.path.join(d, "*.ogg")):
        os.remove(old)
    for i, a in enumerate(variants, 1):
        a = (a / (np.abs(a).max() + 1e-9) * peak).astype(np.float32)
        with sf.SoundFile(os.path.join(d, f"{name}_{i}.ogg"), "w", SR, 1, format="OGG", subtype="VORBIS") as f:
            for k in range(0, len(a), 65536):
                f.write(a[k:k + 65536])
    report.append(f"{name} x{len(variants)} {len(variants[0]) / SR:.1f}s")


def t_axis(sec):
    return np.arange(int(sec * SR)) / SR


# ---------- 플레이어 ----------
save("step_hard", *[fade(band(load(R, f"footstep0{i}"), 70, 6000)) for i in (0, 1, 2, 3, 7, 8)], peak=0.7)
save("step_carpet", *[fade(band(load(R, f"footstep0{i}"), 50, 1500)) for i in (4, 5, 6, 9)], peak=0.6)
save("step_concrete", *[fade(mix((load("footsteps-0", f"0{i}-footstep" + ("_0" if i == 1 else "")), 0.5, 0), (load(R, f"footstep0{i}"), 0.7, 0))) for i in (1, 3, 4, 5)], peak=0.7)
save("pant", loop(load("breathing-tired", "breathing_tired"), 0.25), peak=0.7)
save("heartbeat", load("heartbeat-sounds", "heartbeat_slow_0", 0, 1.8))
save("cloth", *[fade(load(R, f"cloth{i}")) for i in (1, 2, 3, 4)], peak=0.7)
save("paper", *[fade(load(S, f"paper_0{i}")) for i in (1, 2, 3)], peak=0.7)
save("closet", *[fade(reverb(mix((load(R, f"creak{i}"), 0.6, 0), (load(R, f"doorClose_{i}"), 0.8, 0.45)), 0.5, 0.2)) for i in (1, 2)], peak=0.8)

# ---------- 녹음기 ----------
save("rec_on", load("tape-recorder-opening-and-closing-sound-effects", "tape_recorder_closing"), peak=0.7)
save("rec_off", load("tape-recorder-opening-and-closing-sound-effects", "tape_recorder_opening"), peak=0.7)
save("switch", load("light-switch-turn-on-and-off-sfx-0", "light_switch_turn_on"), load("light-switch-turn-on-and-off-sfx-0", "light_switch_turn_off"), peak=0.7)
hiss = band(load("frequency-static-sound-effects", "static1", 10, 8), 300, 5200)
save("tape_hiss", loop(hiss * (1 + 0.15 * np.sin(2 * np.pi * 0.7 * t_axis(8))[:len(hiss)]), 1), peak=0.5)

# ---------- 뭉이 ----------
def monster_step(i):
    return fade(reverb(mix((pitch(load(S, f"slam_0{i}"), 0.55), 1, 0), (band(pitch(load(R, f"cloth{i}"), 0.8), None, 2500), 0.5, 0.05), (pitch(load(R, f"creak{i}"), 0.7), 0.16, 0.12)), 0.8, 0.22, 1800))


save("monster_step", *[monster_step(i) for i in (1, 2, 3)])
save("monster_run", *[fade(reverb(mix((pitch(load(S, f"slam_0{i}"), 0.7), 1, 0), (load(R, f"cloth{i}"), 0.4, 0.02)), 0.5, 0.18, 2200)) for i in (1, 2, 3)])
save("monster_breath", fade(band(load("ghost-breath", "ghostbreath"), 90, 3500), 0.1, 0.4))
save("monster_breath_loop", loop(mix((band(load("horror-breathing", "horrorbreathing"), 60), 1, 0), (band(pitch(load("ghost-breath", "ghostbreath"), 0.6), 200, 2500), 0.35, 0)), 0.6))
hum = "ghostly-humming"
save("humming", *[fade(reverb(band(pitch(load(hum, "ghostly_humming", s, 3.4), 0.86), 150, 2600), 1.6, 0.4), 0.3, 0.8) for s in (4, 17, 31, 46)], peak=0.8)
save("knock", *[fade(reverb(mix(*[(pitch(load(M, f"wood_hit_0{i}"), 0.8), g, t) for g, t in ((1, 0), (0.85, 0.34), (0.95, 0.66))]), 1.2, 0.3, 2000)) for i in (5, 7, 9)])


def screech(seed, k):
    a = mix((pitch(load(C, "scream_01"), 0.72 * k), 0.9, 0), (pitch(load(C, "scream_02"), 0.55 * k), 0.8, 0.05), (pitch(load(C, "roar_02"), 0.6 * k), 1, 0),
            (pitch(load(N, "as_d_roar"), 0.85 * k), 0.7, 0.1), (pitch(load(M, "metal_spring_01"), 0.4), 0.3, 0))
    return fade(reverb(drive(a, 3.2), 1.8, 0.3), 0.002, 0.8)


save("screech", screech(1, 1), screech(2, 0.88))
save("laugh", *[fade(reverb(pitch(load("group-giggling", "group_giggling", s, l), k), 2.4, 0.5, 2600), 0.02, 1) for s, l, k in ((0.1, 2.6, 0.78), (2.4, 2.8, 0.7))], peak=0.8)


# ---------- 놀람·추격 ----------
def sting(hit, scream, k):
    tail = band(pitch(load(S, "gong_02"), 0.45), None, 900)
    a = mix((pitch(load(S, hit), 0.6), 1, 0), (tail, 0.9, 0), (pitch(load(C, scream), k), 0.5, 0.01), (pitch(load(S, "metal_10"), 0.5), 0.6, 0))
    return fade(reverb(drive(a, 2.2), 2.2, 0.35), 0.001, 1.2)


save("sting", sting("slam_07", "scream_02", 1.2), sting("slam_02", "scream_01", 0.95), sting("slam_06", "monster_02", 0.8))
beat = 60 / 148
bars = np.zeros(int(beat * 16 * SR) + 4 * SR)
boom, tick, scrape = pitch(load(S, "slam_03"), 0.5), pitch(load(M, "metal_hit_03"), 0.7), pitch(load(M, "metal_sheet_06"), 0.5)
def put(a, g, b):
    i = int(b * beat * SR)
    bars[i:i + len(a)] += a[:len(bars) - i] * g
for b in range(16):
    put(boom, 1.0, b)
    put(boom, 0.55, b + 0.5)
    put(tick, 0.22, b + 0.75)
    if b % 4 == 3: put(scrape, 0.5, b + 0.5)
for s, b in ((0, 0), (4, 8)):
    put(band(pitch(load("droning-sound-effects", "drone53", 20 + s, 5), 1.0), 60, 1400), 0.7, b)
n = len(bars)
tt = np.arange(n) / SR
strings = sum(np.sin(2 * np.pi * f * tt + 0.8 * np.sin(2 * np.pi * 5.3 * tt + p)) for f, p in ((233.1, 0), (246.9, 1), (349.2, 2), (370, 3)))
bars += band(drive(strings * (0.6 + 0.4 * np.sign(np.sin(2 * np.pi * tt / beat * 2))), 1.5), 180, 3000) * 0.13
core = int(beat * 16 * SR)
bars[:n - core] += bars[core:]  # 꼬리를 앞에 겹쳐 박자가 끊기지 않게 반복
save("chase", drive(bars[:core], 1.3))

# ---------- 공간 ----------
bed = load("droning-sound-effects", "drone53", 30, 34)
low = load(S2, "sfx100v2_loop_ambient_03")
save("room_tone", loop(mix((band(bed, 35, 700), 0.8, 0), (np.tile(loop(low, 0.3), 12)[:len(bed)], 0.35, 0)), 4), peak=0.8)
far = [(M, "metal_falling_01", 0.7), (M, "wood_cracking_02", 0.5), (S, "door_01", 0.8), (R, "creak2", 0.55), (S, "metal_07", 0.6), (M, "wood_falling_05", 0.6), (R, "creak1", 0.5), (S, "wooden_01", 0.7)]
save("distant", *[fade(reverb(band(pitch(load(p, f), k), 60, 1500), 2.6, 0.62, 1500), 0.01, 1) for p, f, k in far], peak=0.8)
save("door_slam", *[fade(reverb(mix((pitch(load(S, a), 0.7), 1, 0), (pitch(load(M, "metal_slam_01"), 0.7), 0.6, 0.01)), 1.5, 0.35, 2500)) for a in ("slam_02", "door_close_04")])
tv = band(load("static", "ScatterNoise1", 3, 6), 200, 7000)
save("tv_static", loop(tv, 1), peak=0.6)
t = t_axis(3)
power = mix((load("sfx-circuit-breaker", "switch_on"), 1, 0), (pitch(load(S, "slam_03"), 0.6), 0.8, 0.02),
            (np.sin(2 * np.pi * np.cumsum(60 * (1 - np.exp(-t * 2))) / SR) * np.minimum(1, t) * np.exp(-t * 0.8), 0.6, 0.1))
save("power_on", fade(reverb(power, 1.4, 0.25), 0.002, 0.6))
save("lock_open", fade(reverb(mix((load(M, "lock_open_01"), 1, 0.35), (np.sin(2 * np.pi * 1318 * t_axis(0.12)), 0.25, 0), (np.sin(2 * np.pi * 1760 * t_axis(0.16)), 0.25, 0.14)), 0.8, 0.2)))
save("lock_deny", fade(mix((np.sign(np.sin(2 * np.pi * 196 * t_axis(0.16))), 0.3, 0), (np.sign(np.sin(2 * np.pi * 196 * t_axis(0.22))), 0.3, 0.22))), peak=0.4)
t = t_axis(4)
buzz = sum(np.sin(2 * np.pi * 120 * k * t) / k ** 1.3 for k in range(1, 14)) * (1 + 0.1 * rng.normal(size=len(t)))
save("lamp_hum", loop(band(buzz, 100, 4500), 0.5), peak=0.4)

# 뭉이의 인사 노래: 늘어진 테이프에서 나오는 오르골 (직접 지은 가락)
tune = [(0, 67), (1, 72), (1.5, 71), (2, 72), (3, 76), (4, 74), (5, 71), (5.5, 69), (6, 67), (8, 69), (9, 74), (9.5, 72), (10, 71), (11, 67), (12, 72), (12.5, 76), (13, 79), (14, 72)]
song = np.zeros(int(7.2 * SR))
for b, m in tune:
    f = 440 * 2 ** ((m - 69) / 12)
    tn = t_axis(1.8)
    note = sum(g * np.sin(2 * np.pi * f * k * tn) * np.exp(-tn * d) for k, g, d in ((1, 1, 3), (2.76, 0.35, 6), (5.4, 0.18, 11), (8.9, 0.06, 18)))
    i = int(b * 0.36 * SR)
    song[i:i + len(note)] += note[:len(song) - i]
wow = np.arange(len(song)) + 90 * np.sin(2 * np.pi * 0.55 * np.arange(len(song)) / SR) + 14 * np.sin(2 * np.pi * 6.1 * np.arange(len(song)) / SR)
song = np.interp(wow, np.arange(len(song)), song)
song = band(song, 250, 4200) + band(rng.normal(size=len(song)), 1500, 5000) * 0.012
save("jingle", fade(reverb(song, 1.3, 0.28), 0.01, 0.6), peak=0.85)

with open(os.path.join(AUDIO, "CREDITS.md"), "w", encoding="utf-8", newline="\n") as f:
    f.write("# Sound credits\n\nAll source recordings are CC0 (public domain) from OpenGameArt. Layered and processed by Tools/build_sfx.py.\n\n")
    f.writelines(f"- https://opengameart.org/content/{p}\n" for p in sorted(used))
print("\n".join(report))
