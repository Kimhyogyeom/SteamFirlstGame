"""Temp/shots/<앞글자>*.png 를 한 장으로 모은다.  사용: python Tools/Playtest/contact_sheet.py v_ [칸 수]"""
import glob, os, sys
from PIL import Image

shots = os.path.join(os.path.dirname(__file__), "..", "..", "Temp", "shots")
prefix = sys.argv[1]
columns = int(sys.argv[2]) if len(sys.argv) > 2 else 2
files = sorted(glob.glob(os.path.join(shots, prefix + "*.png")))
w = 1920 // columns
first = Image.open(files[0])
h = int(w * first.height / first.width)
sheet = Image.new("RGB", (1920, h * ((len(files) + columns - 1) // columns)))
for i, f in enumerate(files):
    sheet.paste(Image.open(f).convert("RGB").resize((w, h)), (i % columns * w, i // columns * h))
sheet.save(os.path.join(shots, "sheet.png"))
print([os.path.basename(f) for f in files])
