"""챕터 1 벽에 붙는 포스터와 아이들 크레용 그림을 그린다.  python -I Tools/make_posters.py  (Pillow 필요)"""
import math, os, random
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageChops

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_RecordedRoom", "Art", "Posters")
FONT = "C:/Windows/Fonts/malgunbd.ttf"
W, H = 768, 1024


def paper(color, seed):
    random.seed(seed)
    noise = Image.effect_noise((W, H), 22).filter(ImageFilter.GaussianBlur(1.2)).convert("L")
    img = ImageChops.multiply(Image.new("RGB", (W, H), color), Image.merge("RGB", [noise.point(lambda v: min(255, v + 105))] * 3))
    stain = Image.new("L", (W, H), 0)
    d = ImageDraw.Draw(stain)
    for _ in range(9):
        x, y, r = random.randint(0, W), random.randint(0, H), random.randint(40, 190)
        d.ellipse([x - r, y - r, x + r, y + r], fill=random.randint(15, 60))
    img.paste((92, 66, 34), mask=stain.filter(ImageFilter.GaussianBlur(38)))
    return img


def age(img):
    """모서리 그을음과 접힌 자국."""
    edge = Image.new("L", (W, H), 120)
    ImageDraw.Draw(edge).rectangle([46, 46, W - 46, H - 46], fill=0)
    img.paste((45, 32, 20), mask=edge.filter(ImageFilter.GaussianBlur(36)))
    d = ImageDraw.Draw(img, "RGBA")
    d.line([(0, H // 2), (W, H // 2 + 5)], fill=(255, 245, 220, 50), width=3)
    d.line([(0, H // 2 + 4), (W, H // 2 + 9)], fill=(40, 28, 18, 70), width=3)
    return img


def crayon(d, pts, color, width):
    for a, b in zip(pts, pts[1:]):
        n = max(2, int(math.dist(a, b) / 3))
        for i in range(n):
            t = i / n
            for _ in range(3):
                x = a[0] + (b[0] - a[0]) * t + random.gauss(0, width * 0.28)
                y = a[1] + (b[1] - a[1]) * t + random.gauss(0, width * 0.28)
                r = width * random.uniform(0.15, 0.4)
                d.ellipse([x - r, y - r, x + r, y + r], fill=color + (random.randint(90, 210),))


def ring(cx, cy, rx, ry, a0=0, a1=360, wob=5):
    return [(cx + rx * math.cos(math.radians(a)) + random.uniform(-wob, wob), cy + ry * math.sin(math.radians(a)) + random.uniform(-wob, wob))
            for a in range(a0, a1 + 1, 12)]


def mungi(d, cx, cy, s, eyes, arm=1.0, ink=(70, 60, 60)):
    for i in range(9):
        a = math.radians(i * 40)
        crayon(d, ring(cx + 70 * s * math.cos(a), cy + 190 * s + 62 * s * math.sin(a), 46 * s, 42 * s), ink, 9 * s)
    for i in range(7):
        a = math.radians(180 + i * 30)
        crayon(d, ring(cx + 78 * s * math.cos(a), cy - 20 * s + 66 * s * math.sin(a), 34 * s, 32 * s), ink, 9 * s)
    crayon(d, ring(cx, cy, 84 * s, 78 * s), ink, 10 * s)
    for k in (-1, 1):
        crayon(d, [(cx + k * 45 * s, cy + 270 * s), (cx + k * 52 * s, cy + 400 * s)], ink, 12 * s)
        crayon(d, [(cx + k * 110 * s, cy + 170 * s), (cx + k * 175 * s * arm, cy + (230 - 190 * (arm - 1)) * s)], ink, 12 * s)
        if eyes == "open":
            crayon(d, ring(cx + k * 30 * s, cy - 12 * s, 9 * s, 13 * s, wob=1), (20, 20, 30), 12 * s)
        elif eyes == "scribble":
            for _ in range(5):
                crayon(d, [(cx + k * 30 * s + random.uniform(-26, 26) * s, cy - 12 * s + random.uniform(-24, 24) * s) for _ in range(5)], (120, 10, 10), 9 * s)
    crayon(d, ring(cx, cy + 12 * s, 48 * s, 34 * s, 15, 165, 2), (170, 30, 40), 10 * s)


def save(img, name):
    img.save(os.path.join(OUT, name + ".jpg"), quality=90)


def show_poster():
    img = paper((236, 214, 160), 1)
    d = ImageDraw.Draw(img, "RGBA")
    for i, c in enumerate([(196, 72, 60), (222, 140, 60), (226, 196, 90), (96, 150, 100), (80, 124, 170)]):
        r = 560 - i * 46
        d.arc([W / 2 - r, 330 - r * 0.2, W / 2 + r, 330 + r * 1.8], 180, 360, fill=c + (210,), width=46)
    mungi(d, W // 2, 520, 1.25, "open", 1.35, (245, 240, 228))
    mungi(d, W // 2, 520, 1.25, "open", 1.35, (95, 80, 78))
    for text, y, size, c in [("뭉이의 노래 교실", 60, 78, (150, 44, 40)), ("Sing-Along with MUNGI", 160, 46, (70, 60, 60))]:
        f = ImageFont.truetype(FONT, size)
        d.text(((W - d.textlength(text, font=f)) / 2, y), text, font=f, fill=c + (255,))
    save(age(img), "poster_show")


def drawing(name, seed, eyes, scale, kids, mood):
    img = paper((232, 226, 210), seed)
    d = ImageDraw.Draw(img, "RGBA")
    crayon(d, [(30, 880), (740, 870)], (70, 120, 60), 26)
    crayon(d, ring(640, 130, 60, 60), (220, 160, 40) if mood == "happy" else (40, 40, 45), 14)
    mungi(d, 380, 430, scale, eyes, 1.25)
    for i in range(kids):
        x = 110 + i * 150
        color = [(40, 80, 170), (190, 60, 70), (50, 130, 70), (150, 90, 160)][i % 4]
        lying = mood == "bad" and i % 2 == 1
        if lying:
            crayon(d, [(x - 30, 900), (x + 70, 905)], color, 9)
            crayon(d, ring(x + 96, 902, 22, 22), color, 7)
        else:
            crayon(d, ring(x, 760, 24, 24), color, 7)
            crayon(d, [(x, 786), (x, 845), (x - 20, 890)], color, 8)
            crayon(d, [(x, 845), (x + 20, 890)], color, 8)
            crayon(d, [(x - 30, 800), (x, 812), (x + 30, 800)], color, 7)
    if mood == "bad":
        for _ in range(16):
            x = random.randint(20, 740)
            crayon(d, [(x, random.randint(20, 120)), (x + random.randint(-50, 50), random.randint(180, 330))], (25, 25, 28), 13)
    save(age(img), name)


def calendar():
    img = paper((224, 218, 200), 9)
    d = ImageDraw.Draw(img, "RGBA")
    d.rectangle([60, 60, W - 60, 210], fill=(150, 52, 46, 230))
    d.text((90, 82), "1999. 9", font=ImageFont.truetype(FONT, 88), fill=(240, 228, 200, 255))
    f = ImageFont.truetype(FONT, 44)
    for day in range(1, 31):
        i = day + 2  # 1999년 9월 1일은 수요일
        x, y = 92 + (i % 7) * 88, 260 + (i // 7) * 128
        d.text((x, y), str(day), font=f, fill=((170, 50, 45) if i % 7 == 0 else (60, 52, 46)) + (255,))
        if day < 3:
            crayon(d, [(x - 6, y - 4), (x + 52, y + 58)], (40, 40, 45), 7)
            crayon(d, [(x + 52, y - 4), (x - 6, y + 58)], (40, 40, 45), 7)
        if day == 3:
            for _ in range(4):
                crayon(d, ring(x + 18, y + 30, 52, 50), (175, 20, 20), 9)
    save(age(img), "calendar")


def plate(name, korean, english, seed):
    """문 옆 명패: 누렇게 뜬 플라스틱, 벗겨진 글자, 녹물 자국."""
    w, h = 1024, 512
    random.seed(seed)
    noise = Image.effect_noise((w, h), 26).filter(ImageFilter.GaussianBlur(1.5)).point(lambda v: min(255, v + 100))
    img = ImageChops.multiply(Image.new("RGB", (w, h), (168, 158, 130)), Image.merge("RGB", [noise] * 3))
    ink = Image.new("L", (w, h), 0)
    d = ImageDraw.Draw(ink)
    for text, y, size in [(korean, 88, 176), (english, 330, 74)]:
        f = ImageFont.truetype(FONT, size)
        d.text(((w - d.textlength(text, font=f)) / 2, y), text, font=f, fill=215)
    # 글자가 군데군데 벗겨져 있다
    wear = Image.effect_noise((w // 8, h // 8), 130).resize((w, h), Image.BICUBIC).point(lambda v: 255 if v > 96 else 90)
    img.paste((44, 40, 36), mask=ImageChops.multiply(ink, wear))
    grime = Image.new("L", (w, h), 0)
    g = ImageDraw.Draw(grime)
    g.rectangle([0, 0, w, h], outline=230, width=34)
    for _ in range(7):
        x = random.randint(30, w - 30)
        g.line([(x, 0), (x + random.randint(-14, 14), random.randint(120, h))], fill=random.randint(60, 150), width=random.randint(5, 20))
    img.paste((66, 42, 24), mask=grime.filter(ImageFilter.GaussianBlur(20)))
    d = ImageDraw.Draw(img, "RGBA")
    for _ in range(26):
        x, y = random.randint(0, w), random.randint(0, h)
        d.line([(x, y), (x + random.randint(-190, 190), y + random.randint(-50, 50))], fill=(30, 26, 22, random.randint(40, 130)), width=random.randint(1, 3))
    for x, y in [(44, 44), (w - 44, 44), (44, h - 44), (w - 44, h - 44)]:
        d.ellipse([x - 13, y - 13, x + 13, y + 13], fill=(74, 62, 50, 255), outline=(30, 24, 20, 255), width=4)
    save(img, "plate_" + name)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for i, (n, ko, en) in enumerate([("dressing", "분장실", "DRESSING ROOM"), ("sound", "음향실", "SOUND ROOM"), ("props", "소품 창고", "PROPS"),
                                     ("studio", "스튜디오 A", "STUDIO A"), ("control", "조정실", "CONTROL"), ("security", "경비실", "SECURITY")]):
        plate(n, ko, en, 20 + i)
    show_poster()
    drawing("drawing_happy", 3, "open", 1.0, 4, "happy")
    drawing("drawing_eyes", 4, "scribble", 1.15, 3, "happy")
    drawing("drawing_bad", 5, "scribble", 1.35, 4, "bad")
    calendar()
    sheet = Image.new("RGB", (5 * 230, 307))
    for i, n in enumerate(["poster_show", "drawing_happy", "drawing_eyes", "drawing_bad", "calendar"]):
        sheet.paste(Image.open(os.path.join(OUT, n + ".jpg")).resize((230, 307)), (i * 230, 0))
    import sys
    if len(sys.argv) > 1:
        sheet.save(sys.argv[1])
