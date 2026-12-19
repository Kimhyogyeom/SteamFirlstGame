"""문 두드리는 소리(pound)를 만든다. 이미 만든 knock의 첫 타격을 낮추고 묵직한 울림을 더한다 (문 닫히는 소리와 구분되게).
  python Tools/make_pound.py     (numpy, soundfile, scipy 필요)"""
import glob, os
import numpy as np, soundfile as sf
from scipy.signal import butter, sosfilt

SFX = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_RecordedRoom", "Audio", "Resources", "Sfx")
os.makedirs(os.path.join(SFX, "pound"), exist_ok=True)
for i, path in enumerate(sorted(glob.glob(os.path.join(SFX, "knock", "*.ogg"))), 1):
    a, sr = sf.read(path, always_2d=True)
    hit = a.mean(1)[: int(0.33 * sr)]
    hit[-int(0.08 * sr):] *= np.linspace(1, 0, int(0.08 * sr))
    hit = np.interp(np.arange(0, len(hit) - 1, 0.62), np.arange(len(hit)), hit)
    hit = sosfilt(butter(2, 1500, "low", fs=sr, output="sos"), hit)
    hit /= np.abs(hit).max()
    t = np.arange(len(hit)) / sr
    thump = np.sin(2 * np.pi * (58 + i * 4) * t + 3 * np.exp(-t * 30)) * np.exp(-t * 13)
    out = hit * 0.75 + thump * 0.6
    out *= 0.9 / np.abs(out).max()
    out[-400:] *= np.linspace(1, 0, 400)
    sf.write(os.path.join(SFX, "pound", f"pound_{i}.ogg"), out.astype(np.float32), sr)
    print(i, f"{len(out) / sr:.2f}s peak {np.abs(out).max():.2f}")
