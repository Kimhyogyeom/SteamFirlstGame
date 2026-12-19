"""벽·바닥의 낡은 자국과 손전등 무늬를 그린다 (전부 직접 생성).  사용: python Tools/make_decals.py"""
import math, os, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT = os.path.join(os.path.dirname(__file__), "..", "Assets", "_RecordedRoom", "Art", "Resources", "Decals")
N = 512


def noise(size, cells, seed):
    """여러 크기의 얼룩을 겹친 0~1 무늬"""
    rng = np.random.default_rng(seed)
    total, weight, amp = np.zeros((size, size)), 0, 1.0
    while cells < size:
        small = Image.fromarray((rng.random((cells, cells)) * 255).astype(np.uint8))
        total += np.asarray(small.resize((size, size), Image.BICUBIC), float) / 255 * amp
        weight += amp
        amp *= 0.55
        cells *= 2
    total /= weight
    return (total - total.min()) / (total.max() - total.min())


def save(name, rgb, alpha):
    a = np.clip(alpha, 0, 1)
    img = np.zeros((*a.shape, 4), np.uint8)
    img[..., :3] = np.clip(np.asarray(rgb, float), 0, 255)
    img[..., 3] = (a * 255).astype(np.uint8)
    Image.fromarray(img, "RGBA").save(os.path.join(OUT, name + ".png"))


def edge_fade(size, margin=0.12):
    t = np.linspace(0, 1, size)
    f = np.clip(np.minimum(t, 1 - t) / margin, 0, 1)
    return np.outer(f, f)


def leak(i):
    """위에서 흘러내린 녹물"""
    rng = random.Random(100 + i)
    mask = Image.new("L", (N, N), 0)
    d = ImageDraw.Draw(mask)
    for _ in range(26):
        x = rng.gauss(N / 2, N * 0.15)
        length = rng.uniform(0.2, 0.95) * N
        w = rng.uniform(2, 13)
        for s in range(0, int(length), 4):
            t = s / length
            x += rng.uniform(-0.6, 0.6)
            r = w * (1 - t * 0.6)
            d.ellipse([x - r, s - 4, x + r, s + 4], fill=int(150 * (1 - t) ** 0.7))
    m = np.asarray(mask.filter(ImageFilter.GaussianBlur(3)), float) / 255
    top = np.clip(1 - np.linspace(0, 5, N), 0, 1)[:, None] * np.exp(-((np.linspace(-1, 1, N)) ** 2) * 6)[None, :]
    a = (m * 0.9 + top * 0.6) * (0.45 + 0.75 * noise(N, 8, 10 + i))
    x_fade = np.clip(np.minimum(np.linspace(0, 1, N), np.linspace(1, 0, N)) / 0.1, 0, 1)[None, :]
    save(f"leak_{i}", (30, 17, 8), a * 1.6 * x_fade)


def mold(i):
    n = noise(N, 5, 40 + i)
    fine = noise(N, 40, 60 + i)
    y, x = np.mgrid[-1:1:N * 1j, -1:1:N * 1j]
    body = np.clip(1.05 - np.sqrt(x * x + y * y), 0, 1)
    a = np.clip((n * 0.9 + body * 0.8 - 0.75) * 3, 0, 1) * np.clip(fine * 1.7 - 0.25, 0, 1)
    save(f"mold_{i}", (14, 19, 12), a * 0.85 * edge_fade(N))


def crack(i):
    rng = random.Random(200 + i)
    img = Image.new("L", (N * 2, N * 2), 0)
    d = ImageDraw.Draw(img)

    def walk(x, y, angle, length, width):
        while length > 0 and width > 0.6:
            step = rng.uniform(10, 26)
            angle += rng.uniform(-0.55, 0.55)
            nx, ny = x + math.cos(angle) * step, y + math.sin(angle) * step
            d.line([x, y, nx, ny], fill=235, width=max(1, int(width)))
            if rng.random() < 0.16:
                walk(nx, ny, angle + rng.choice([-1, 1]) * rng.uniform(0.5, 1.2), length * 0.45, width * 0.6)
            x, y, length, width = nx, ny, length - step, width * 0.985
    for k in range(3):
        walk(N, N, rng.uniform(0, 6.28), N * 0.95, 7)
    a = np.asarray(img.resize((N, N), Image.LANCZOS), float) / 255
    soft = np.asarray(img.filter(ImageFilter.GaussianBlur(14)).resize((N, N)), float) / 255
    save(f"crack_{i}", (12, 10, 9), (a * 0.95 + soft * 0.5) * edge_fade(N, 0.06))


def hands(i):
    """아이 손바닥 자국이 줄지어 미끄러진다"""
    rng = random.Random(300 + i)
    img = Image.new("L", (N, N), 0)
    for k in range(5):
        hand = Image.new("L", (150, 190), 0)
        d = ImageDraw.Draw(hand)
        d.ellipse([42, 88, 108, 158], fill=220)
        for f, (fx, ang, ln) in enumerate([(50, -0.35, 52), (66, -0.1, 64), (84, 0.1, 62), (100, 0.32, 50)]):
            tx, ty = fx + math.sin(ang) * ln, 98 - math.cos(ang) * ln
            d.line([fx, 100, tx, ty], fill=215, width=16)
            d.ellipse([tx - 9, ty - 9, tx + 9, ty + 9], fill=230)
        d.line([48, 128, 20, 100], fill=215, width=17)
        d.ellipse([11, 91, 29, 109], fill=225)
        if k % 2:
            hand = hand.transpose(Image.FLIP_LEFT_RIGHT)
        hand = hand.rotate(rng.uniform(-35, 35), expand=True).resize((118, 140))
        img.paste(255, (int(20 + k * 82), int(160 + rng.uniform(-110, 110))), hand)
    a = np.asarray(img.filter(ImageFilter.GaussianBlur(1.4)), float) / 255
    smear = np.zeros_like(a)  # 아래로 끌린 자국
    for s in range(1, 60):
        smear[s:] = np.maximum(smear[s:], a[:-s] * (1 - s / 60) * 0.45)
    grit = np.clip(noise(N, 24, 80 + i) * 1.9 - 0.35, 0, 1)
    save(f"hands_{i}", (58, 9, 7) if i == 0 else (16, 14, 13), np.maximum(a, smear) * grit * 0.95)


def scribble(i):
    """크레용 낙서: 눈 없는 양과 겹겹이 그은 동그라미"""
    rng = random.Random(400 + i)
    img = Image.new("L", (N, N), 0)
    d = ImageDraw.Draw(img)

    def stroke(points, width=5):
        pts = [(x + rng.uniform(-3, 3), y + rng.uniform(-3, 3)) for x, y in points]
        d.line(pts, fill=230, width=width, joint="curve")

    def loop(cx, cy, r, turns, squash=1.0):
        stroke([(cx + math.cos(t * 0.35) * r * (1 + 0.1 * math.sin(t)), cy + math.sin(t * 0.35) * r * squash) for t in range(int(18 * turns))])
    if i == 0:
        loop(256, 190, 95, 3, 0.85)
        for sx in (-1, 1):
            loop(256 + sx * 112, 190, 26, 2, 1.6)
            for k in range(6):
                stroke([(256 + sx * 38 - 22 + k * 8, 150), (256 + sx * 38 - 22 + k * 8, 186)], 4)
            stroke([(256 + sx * 38 - 30, 168), (256 + sx * 38 + 30, 168)], 5)
        stroke([(196, 222), (226, 250), (256, 256), (286, 250), (316, 222)], 7)
        stroke([(256, 272), (256, 400)], 7)
        for sx in (-1, 1):
            stroke([(256, 310), (256 + sx * 120, 290)], 6)
            stroke([(256, 400), (256 + sx * 60, 490)], 6)
    else:
        for k in range(7):
            loop(256 + rng.uniform(-26, 26), 256 + rng.uniform(-26, 26), rng.uniform(60, 205), 2.4)
    wax = np.clip(noise(N, 90, 90 + i) * 2.1 - 0.45, 0, 1)
    a = np.asarray(img.filter(ImageFilter.GaussianBlur(0.8)), float) / 255 * wax
    save(f"scribble_{i}", (92, 14, 12) if i == 0 else (18, 18, 24), a)


def puddle(i):
    y, x = np.mgrid[-1:1:N * 1j, -1:1:N * 1j]
    r = np.sqrt(x * x + y * y) + (noise(N, 4, 120 + i) - 0.5) * 0.75
    save(f"puddle_{i}", (9, 10, 11), np.clip((0.68 - r) * 9, 0, 1) * 0.9 * edge_fade(N, 0.05))


def dirt(i):
    """바닥에 눌어붙은 때"""
    a = np.clip(noise(N, 4, 140 + i) * 2.4 - 1.05, 0, 1) * np.clip(noise(N, 50, 150 + i) * 1.6 - 0.2, 0, 1)
    y, x = np.mgrid[-1:1:N * 1j, -1:1:N * 1j]
    save(f"dirt_{i}", (18, 14, 10), a * np.clip(1.6 - 1.7 * np.sqrt(x * x + y * y), 0, 1) * 0.8)


def cookie():
    """낡은 손전등: 밝은 가운데, 고르지 않은 고리, 렌즈 먼지"""
    size = 512
    y, x = np.mgrid[-1:1:size * 1j, -1:1:size * 1j]
    r = np.sqrt(x * x + y * y)
    v = 0.5 + 0.5 * np.exp(-(r / 0.24) ** 2)
    v += 0.07 * np.exp(-((r - 0.46) / 0.07) ** 2) - 0.05 * np.exp(-((r - 0.36) / 0.06) ** 2) + 0.07 * np.exp(-((r - 0.8) / 0.05) ** 2)
    v *= 0.86 + 0.24 * noise(size, 7, 170)
    v *= np.clip((0.97 - r) / 0.12, 0, 1)
    g = (np.clip(v / v.max(), 0, 1) * 255).astype(np.uint8)
    Image.fromarray(g, "L").convert("RGB").save(os.path.join(OUT, "torch_cookie.png"))


os.makedirs(OUT, exist_ok=True)
for k in range(2):
    for f in (leak, mold, crack, hands, scribble, puddle, dirt):
        f(k)
cookie()
print(len(os.listdir(OUT)), "files")
