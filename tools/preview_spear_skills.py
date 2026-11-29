"""Preview of the Jab, Impale and Ran's Hook looks (C6, #41; branch claude/friendly-feynman-wfriwf). PIL only.

Run: python3 tools/preview_spear_skills.py docs/images/spear_skills_preview.png
Decisions 7, 15 and 25 of docs/handoffs/claude-friendly-feynman-wfriwf.md.
"""
import math
import random
import sys

from PIL import Image, ImageDraw, ImageFilter

sys.path.insert(0, __file__.rsplit("/", 1)[0])
from preview_javelins import FONT, SMALL, GOLD, layer, panel, spear_points, trail  # noqa: E402

W, H = 1600, 900
BG = (24, 34, 30)
random.seed(11)

STEEL = (200, 200, 195)
WOOD = (120, 90, 60)
RED = (230, 50, 40)
RED_CORE = (255, 170, 150)
HAZE = (110, 20, 20)
SEA = (70, 200, 175)
SEA_CORE = (200, 255, 240)
SPRAY = (190, 235, 255)


def real_spear(img, x, y, length, angle=0.0, head_glow=None, glow_alpha=1.0):
    """The player's own spear (wood shaft, steel head), optionally with a glowing head."""
    blade, shaft = spear_points(x, y, length, angle)
    if head_glow:
        g = layer()
        ImageDraw.Draw(g).polygon(blade, fill=head_glow + (int(230 * glow_alpha),))
        img.alpha_composite(g.filter(ImageFilter.GaussianBlur(14)))
        img.alpha_composite(g.filter(ImageFilter.GaussianBlur(6)))
    s = layer()
    d = ImageDraw.Draw(s)
    d.line(shaft, fill=WOOD + (255,), width=5)
    d.polygon(blade, fill=STEEL + (255,))
    img.alpha_composite(s)


def ghost_spear(img, x, y, length, angle, tint, core, alpha=1.0):
    blade, shaft = spear_points(x, y, length, angle)
    g = layer()
    d = ImageDraw.Draw(g)
    d.line(shaft, fill=tint + (int(200 * alpha),), width=20)
    d.polygon(blade, fill=tint + (int(170 * alpha),))
    img.alpha_composite(g.filter(ImageFilter.GaussianBlur(10)))
    s = layer()
    d = ImageDraw.Draw(s)
    d.line(shaft, fill=tint + (int(150 * alpha),), width=5)
    d.polygon(blade, fill=core + (int(200 * alpha),))
    img.alpha_composite(s)


def figure(img, x, y, scale=1.0, color=(150, 160, 170)):
    """A plain standing figure, feet at (x, y)."""
    s = layer()
    d = ImageDraw.Draw(s)
    h = 150 * scale
    d.ellipse((x - 14 * scale, y - h, x + 14 * scale, y - h + 28 * scale), fill=color + (255,))
    d.line((x, y - h + 28 * scale, x, y - h * 0.45), fill=color + (255,), width=int(10 * scale))
    d.line((x, y - h * 0.45, x - 18 * scale, y), fill=color + (255,), width=int(8 * scale))
    d.line((x, y - h * 0.45, x + 18 * scale, y), fill=color + (255,), width=int(8 * scale))
    img.alpha_composite(s)
    return (x + 10 * scale, y - h * 0.72)  # the hand


def creature(img, x, y, scale=1.0, color=(95, 110, 90)):
    """A hunched creature (a greydwarf-like blob), feet at (x, y)."""
    s = layer()
    d = ImageDraw.Draw(s)
    d.ellipse((x - 45 * scale, y - 120 * scale, x + 45 * scale, y - 10 * scale), fill=color + (255,))
    d.ellipse((x - 60 * scale, y - 150 * scale, x - 10 * scale, y - 100 * scale), fill=color + (255,))
    d.line((x - 20 * scale, y - 20 * scale, x - 25 * scale, y), fill=color + (255,), width=int(9 * scale))
    d.line((x + 20 * scale, y - 20 * scale, x + 25 * scale, y), fill=color + (255,), width=int(9 * scale))
    img.alpha_composite(s)


def streak(img, x0, x1, y, alpha):
    """Jab: a thin, short gold streak along a thrust."""
    t = layer()
    d = ImageDraw.Draw(t)
    n = 24
    for i in range(n):
        f = i / n
        xa = x0 + (x1 - x0) * f
        xb = x0 + (x1 - x0) * (f + 1 / n)
        d.line((xa, y, xb, y), fill=GOLD + (int(150 * f * alpha),), width=max(1, int(4 * f)))
    img.alpha_composite(t.filter(ImageFilter.GaussianBlur(2)))
    img.alpha_composite(t)


def flash(img, cx, cy, r, color, core):
    t = layer()
    d = ImageDraw.Draw(t)
    for _ in range(16):
        a = random.uniform(0, 2 * math.pi)
        rr = random.uniform(r * 0.5, r)
        d.line((cx, cy, cx + rr * math.cos(a), cy + rr * math.sin(a)), fill=color + (230,), width=3)
    d.ellipse((cx - r * 0.35, cy - r * 0.35, cx + r * 0.35, cy + r * 0.35), fill=core + (240,))
    img.alpha_composite(t.filter(ImageFilter.GaussianBlur(7)))
    img.alpha_composite(t)


def haze(img, cx, cy, rx, ry):
    t = layer()
    d = ImageDraw.Draw(t)
    for _ in range(18):
        x = cx + random.uniform(-rx, rx) * 0.7
        y = cy + random.uniform(-ry, ry) * 0.7
        r = random.uniform(rx * 0.3, rx * 0.6)
        d.ellipse((x - r, y - r, x + r, y + r), fill=HAZE + (40,))
    img.alpha_composite(t.filter(ImageFilter.GaussianBlur(14)))


def line_to(img, pts, color, width=2):
    """Ran's Hook's thin, wet-looking line: a bright core with a soft sheen and a few drops."""
    t = layer()
    d = ImageDraw.Draw(t)
    d.line(pts, fill=color + (120,), width=width + 4)
    img.alpha_composite(t.filter(ImageFilter.GaussianBlur(3)))
    t = layer()
    d = ImageDraw.Draw(t)
    d.line(pts, fill=color + (230,), width=width)
    d.line(pts, fill=SEA_CORE + (150,), width=1)
    for p in pts[1:-1:3]:
        d.ellipse((p[0] - 2, p[1] + 4, p[0] + 2, p[1] + 9), fill=SPRAY + (170,))
    img.alpha_composite(t)


def spray(img, cx, cy, r, upward=True):
    t = layer()
    d = ImageDraw.Draw(t)
    for _ in range(26):
        a = random.uniform(math.pi * 1.1, math.pi * 1.9) if upward else random.uniform(0, 2 * math.pi)
        rr = random.uniform(r * 0.3, r)
        x, y = cx + rr * math.cos(a), cy + rr * math.sin(a)
        s = random.uniform(2, 4)
        d.ellipse((x - s, y - s, x + s, y + s), fill=SPRAY + (200,))
    img.alpha_composite(t.filter(ImageFilter.GaussianBlur(1)))


def swirls(img, cx, cy):
    """Shackle Shot's stun swirls above the head (reused for the hook's 0.6 s stun)."""
    t = layer()
    d = ImageDraw.Draw(t)
    d.ellipse((cx - 32, cy - 9, cx + 32, cy + 9), outline=(255, 235, 140, 220), width=2)
    for a in (0.3, 2.4, 4.4):
        x, y = cx + 32 * math.cos(a), cy + 9 * math.sin(a)
        d.ellipse((x - 4, y - 4, x + 4, y + 4), fill=(255, 245, 190, 255))
    img.alpha_composite(t)


def arc(x0, y0, x1, y1, height, n=30):
    return [(x0 + (x1 - x0) * i / n, y0 + (y1 - y0) * i / n - height * math.sin(math.pi * i / n)) for i in range(n + 1)]


def main(out):
    img = Image.new("RGBA", (W, H), BG + (255,))
    d = ImageDraw.Draw(img)
    ground = (80, 70, 50)

    # 1. Jab
    b1 = (20, 20, 780, 300)
    panel(d, b1, "1. Jab: the game's thrust at 2.5x speed while held, a faint gold streak on each")
    d.line((40, 270, 760, 270), fill=ground, width=2)
    hand = figure(img, 120, 270)
    for i, (reach, a) in enumerate([(150, 0.35), (230, 0.6), (300, 1.0)]):
        streak(img, hand[0] + 40, hand[0] + reach + 30, hand[1] - 8 + i * 8, a)
    real_spear(img, hand[0] + 300 + 40, hand[1] + 8, 260)
    creature(img, 560, 270)
    d = ImageDraw.Draw(img)
    d.text((40, 52), "three thrusts in quick succession, overlaid (the streak is short and fades in ~0.2 s)", font=SMALL, fill=(200, 200, 190))

    # 2. Impale
    b2 = (800, 20, 1580, 300)
    panel(d, b2, "2. Impale: red glow on the wind-up (0.6x), red flash on the hit, red haze")
    d.line((820, 270, 1560, 270), fill=ground, width=2)
    hand = figure(img, 880, 270)
    real_spear(img, hand[0] + 130, hand[1] + 4, 260, angle=math.radians(-6), head_glow=RED)
    d = ImageDraw.Draw(img)
    d.text((840, 52), "wind-up", font=SMALL, fill=(200, 200, 190))
    hand = figure(img, 1160, 270)
    real_spear(img, hand[0] + 200, hand[1] + 8, 260, head_glow=RED, glow_alpha=0.6)
    flash(img, hand[0] + 200, hand[1] + 8, 60, RED, RED_CORE)
    creature(img, 1430, 270)
    haze(img, 1420, 180, 80, 90)
    d = ImageDraw.Draw(img)
    d.text((1180, 52), "the hit, then the slowed creature (12 s)", font=SMALL, fill=(200, 200, 190))

    # 3. Ran's Hook in flight
    b3 = (20, 320, 1580, 590)
    panel(d, b3, "3. Ran's Hook in flight: the sea-green ghost javelin on the throw's arc, a thin wet sea-green line back to the hand")
    d.line((40, 560, 1560, 560), fill=ground, width=2)
    hand = figure(img, 120, 560)
    pts = arc(hand[0], hand[1], 1200, 470, 90)
    trail(img, 900, 1190, 466, SEA)
    line_to(img, pts, SEA)
    ghost_spear(img, 1200, 470, 230, math.radians(14), SEA, SEA_CORE)
    creature(img, 1300, 560)
    spray(img, 1250, 470, 40, upward=False)
    d = ImageDraw.Draw(img)
    d.text((1330, 390), "the hit: water spray", font=SMALL, fill=(200, 200, 190))

    # 4. The drag and the stun
    b4 = (20, 610, 1580, 880)
    panel(d, b4, "4. The pull (about 20 m a second) to about 2 m in front of you, spray along the drag, then a 0.6 s stun")
    d.line((40, 850, 1560, 850), fill=ground, width=2)
    hand = figure(img, 120, 850)
    for x, a in [(1150, 0.25), (820, 0.5)]:
        t = layer()
        creature(t, x, 850, color=(95, 110, 90))
        t.putalpha(t.getchannel("A").point(lambda v: int(v * a)))
        img.alpha_composite(t)
    line_to(img, [hand, (300, hand[1] + 6), (330, 765)], SEA)
    ghost_spear(img, 470, 765, 150, 0.0, SEA, SEA_CORE, alpha=0.8)
    for x in range(560, 1180, 70):
        spray(img, x, 846, 22)
    creature(img, 480, 850)
    swirls(img, 445, 690)
    d = ImageDraw.Draw(img)
    d.text((380, 640), "arrives ~2 m away, stunned 0.6 s", font=SMALL, fill=(200, 200, 190))
    d.text((1000, 640), "a boss pulls you to it instead (no stun)", font=SMALL, fill=(200, 200, 190))
    img.convert("RGB").save(out)


if __name__ == "__main__":
    main(sys.argv[1])
