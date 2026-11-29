"""Preview of Lightning Bolt's sky strike and Lightning Fury (C6, #41; branch claude/trusting-tesla-f8nozb). PIL only.

Run: python3 tools/preview_lightning_skills.py docs/images/lightning_skills_preview.png
Decisions 7-11 of docs/handoffs/claude-trusting-tesla-f8nozb.md.
"""
import math
import random
import sys

from PIL import Image, ImageDraw, ImageFilter

sys.path.insert(0, __file__.rsplit("/", 1)[0])
from preview_javelins import FONT, SMALL, GOLD, GOLD_CORE, BOLT, layer, panel, spear_points, trail  # noqa: E402
from preview_spear_skills import creature, figure, arc  # noqa: E402

W, H = 1600, 900
BG = (22, 26, 34)
WHITE = (245, 250, 255)
SCORCH = (30, 26, 22)
TEXT = (200, 205, 215)
random.seed(23)


def jagged(d, x0, y0, x1, y1, amp, step=(12, 26)):
    pts = [(x0, y0)]
    length = math.hypot(x1 - x0, y1 - y0)
    nx, ny = -(y1 - y0) / length, (x1 - x0) / length
    t = 0.0
    while True:
        t += random.uniform(*step) / length
        if t >= 1:
            break
        off = random.uniform(-amp, amp)
        pts.append((x0 + (x1 - x0) * t + nx * off, y0 + (y1 - y0) * t + ny * off))
    pts.append((x1, y1))
    return pts


def wrapped_ghost(img, x, y, length, angle, glow=1.0, thick=1.0):
    """Lightning Bolt's ghost: the gold ghost spear wrapped in lightning. glow brightens it, thick widens it."""
    blade, shaft = spear_points(x, y, length, angle)
    g = layer()
    d = ImageDraw.Draw(g)
    d.line(shaft, fill=GOLD + (int(min(255, 150 + 100 * glow)),), width=int(18 * thick + 14 * glow))
    d.polygon(blade, fill=GOLD_CORE + (int(min(255, 140 + 110 * glow)),))
    img.alpha_composite(g.filter(ImageFilter.GaussianBlur(8 + 10 * glow)))
    s = layer()
    d = ImageDraw.Draw(s)
    d.line(shaft, fill=GOLD + (200,), width=int(5 * thick))
    d.polygon(blade, fill=GOLD_CORE + (230,))
    # Lightning strands along the shaft.
    (bx, by), (tx, ty) = shaft[0], shaft[1]
    for _ in range(int(3 * thick)):
        d.line(jagged(d, bx, by, tx, ty, 7 * thick), fill=BOLT + (230,), width=2)
    img.alpha_composite(s.filter(ImageFilter.GaussianBlur(3)))
    img.alpha_composite(s)


def static_cloud(img, cx, cy, r, alpha=1.0):
    """The crackling static gathering round the stuck javelin."""
    t = layer()
    d = ImageDraw.Draw(t)
    for _ in range(26):
        a = random.uniform(0, 2 * math.pi)
        rr = random.uniform(0, r * 0.7)
        pr = random.uniform(r * 0.2, r * 0.4)
        x, y = cx + rr * math.cos(a), cy + rr * math.sin(a) * 0.7
        d.ellipse((x - pr, y - pr, x + pr, y + pr), fill=(120, 160, 230, int(32 * alpha)))
    img.alpha_composite(t.filter(ImageFilter.GaussianBlur(r * 0.2)))
    t = layer()
    d = ImageDraw.Draw(t)
    for _ in range(int(16 * alpha) + 4):
        a = random.uniform(0, 2 * math.pi)
        rr = random.uniform(r * 0.3, r)
        x, y = cx + rr * math.cos(a), cy + rr * math.sin(a) * 0.7
        a2 = a + random.uniform(-1.2, 1.2)
        l = random.uniform(10, 28)
        d.line(jagged(d, x, y, x + l * math.cos(a2), y + l * math.sin(a2), 4, (4, 8)), fill=BOLT + (int(230 * alpha),), width=1)
    img.alpha_composite(t.filter(ImageFilter.GaussianBlur(2)))
    img.alpha_composite(t)


def flash(img, cx, cy, r, alpha=1.0):
    t = layer()
    d = ImageDraw.Draw(t)
    d.ellipse((cx - r, cy - r * 0.8, cx + r, cy + r * 0.8), fill=(200, 225, 255, int(140 * alpha)))
    img.alpha_composite(t.filter(ImageFilter.GaussianBlur(r * 0.35)))
    t = layer()
    d = ImageDraw.Draw(t)
    d.ellipse((cx - r * 0.3, cy - r * 0.3, cx + r * 0.3, cy + r * 0.3), fill=WHITE + (int(240 * alpha),))
    img.alpha_composite(t.filter(ImageFilter.GaussianBlur(r * 0.12)))


def sky_bolt(img, x, y_top, y_bottom):
    """The bolt from the sky: a thick white core, blue glow and side branches."""
    t = layer()
    d = ImageDraw.Draw(t)
    main = jagged(d, x + random.uniform(-30, 30), y_top, x, y_bottom, 22, (18, 34))
    d.line(main, fill=(150, 190, 255, 220), width=26)
    img.alpha_composite(t.filter(ImageFilter.GaussianBlur(16)))
    t = layer()
    d = ImageDraw.Draw(t)
    d.line(main, fill=BOLT + (255,), width=9)
    d.line(main, fill=WHITE + (255,), width=4)
    for i in range(2, len(main) - 3, 3):
        px, py = main[i]
        side = random.choice((-1, 1))
        d.line(jagged(d, px, py, px + side * random.uniform(40, 90), py + random.uniform(30, 70), 8, (8, 14)), fill=BOLT + (220,), width=2)
    img.alpha_composite(t.filter(ImageFilter.GaussianBlur(3)))
    img.alpha_composite(t)


def arc_spark(img, x0, y0, x1, y1):
    t = layer()
    d = ImageDraw.Draw(t)
    for _ in range(2):
        d.line(jagged(d, x0, y0, x1, y1, 12, (10, 18)), fill=BOLT + (230,), width=2)
    img.alpha_composite(t.filter(ImageFilter.GaussianBlur(4)))
    img.alpha_composite(t)


def scorch(img, cx, cy, rx):
    t = layer()
    d = ImageDraw.Draw(t)
    d.ellipse((cx - rx, cy - rx * 0.18, cx + rx, cy + rx * 0.18), fill=SCORCH + (200,))
    img.alpha_composite(t.filter(ImageFilter.GaussianBlur(8)))


def dundr_bolt(img, x0, y0, x1, y1):
    """A Dundr staff bolt in flight: a bright blue-white ball with a crackling tail from (x0, y0) to its head (x1, y1)."""
    t = layer()
    d = ImageDraw.Draw(t)
    n = 18
    for i in range(n):
        f = i / n
        xa, ya = x0 + (x1 - x0) * f, y0 + (y1 - y0) * f
        xb, yb = x0 + (x1 - x0) * (f + 1 / n), y0 + (y1 - y0) * (f + 1 / n)
        d.line((xa, ya, xb, yb), fill=BOLT + (int(160 * f),), width=max(1, int(7 * f)))
    img.alpha_composite(t.filter(ImageFilter.GaussianBlur(3)))
    t = layer()
    d = ImageDraw.Draw(t)
    d.line(jagged(d, (x0 + x1) / 2, (y0 + y1) / 2, x1, y1, 5, (5, 9)), fill=WHITE + (200,), width=1)
    d.ellipse((x1 - 10, y1 - 10, x1 + 10, y1 + 10), fill=(170, 210, 255, 230))
    img.alpha_composite(t.filter(ImageFilter.GaussianBlur(5)))
    t = layer()
    ImageDraw.Draw(t).ellipse((x1 - 4, y1 - 4, x1 + 4, y1 + 4), fill=WHITE + (255,))
    img.alpha_composite(t)


def fury_bolt(img, x0, y0, x1, y1, trail=True):
    """Lightning Fury in flight: a thick, crackling blue-white bolt (Diablo 2's), head at (x1, y1)."""
    if trail:
        t = layer()
        dd = ImageDraw.Draw(t)
        n = 30
        for i in range(n):
            f = i / n
            dd.line((x0 + (x1 - x0) * f, y0, x0 + (x1 - x0) * (f + 1 / n), y1), fill=BOLT + (int(140 * f),), width=max(1, int(10 * f)))
        img.alpha_composite(t.filter(ImageFilter.GaussianBlur(4)))
    hx = x1 - 170 if trail else x0
    t = layer()
    dd = ImageDraw.Draw(t)
    dd.line((hx, y1, x1, y1), fill=(150, 190, 255, 230), width=30)
    img.alpha_composite(t.filter(ImageFilter.GaussianBlur(12)))
    t = layer()
    dd = ImageDraw.Draw(t)
    for _ in range(4):
        dd.line(jagged(dd, hx, y1, x1, y1, 9, (8, 16)), fill=BOLT + (240,), width=3)
    dd.line((hx + 20, y1, x1, y1), fill=WHITE + (255,), width=4)
    dd.polygon([(x1 + 22, y1), (x1 - 6, y1 - 9), (x1 - 6, y1 + 9)], fill=WHITE + (255,))
    img.alpha_composite(t.filter(ImageFilter.GaussianBlur(3)))
    img.alpha_composite(t)


def label(img, xy, text):
    ImageDraw.Draw(img).text(xy, text, font=SMALL, fill=TEXT)


def main(out):
    img = Image.new("RGBA", (W, H), BG + (255,))
    d = ImageDraw.Draw(img)
    ground = (80, 74, 60)

    # 1. Sky strike, the charge: the ghost sticks in the creature and glows brighter (about half a second).
    b1 = (20, 20, 780, 440)
    panel(d, b1, "1. Sky strike: the ghost sticks, static gathers, it glows brighter (~0.5 s)")
    d.line((40, 410, 760, 410), fill=ground, width=2)
    for i, (x, glow) in enumerate([(160, 0.0), (400, 0.5), (640, 1.0)]):
        creature(img, x, 410)
        static_cloud(img, x - 10, 330, 45 + 35 * glow, alpha=0.4 + 0.6 * glow)
        wrapped_ghost(img, x - 10, 335, 150, math.radians(28), glow=0.15 + glow)
        label(img, (x - 40, 90), ["at the hit", "0.25 s", "0.5 s: strike"][i])
    label(img, (40, 115), "no ring on the ground")

    # 2. Sky strike, the bolt.
    b2 = (800, 20, 1580, 440)
    panel(d, b2, "2. The bolt hits the javelin: flash, thunder, scorch, sparks (4 m)")
    d.line((820, 410, 1560, 410), fill=ground, width=2)
    scorch(img, 1190, 410, 120)
    for x, s in [(1010, 0.8), (1370, 0.9), (1470, 0.7)]:
        creature(img, x, 410, s)
    creature(img, 1190, 410)
    sky_bolt(img, 1180, 50, 330)
    flash(img, 1180, 335, 110)
    wrapped_ghost(img, 1180, 335, 150, math.radians(28), glow=1.3)
    for x, y in [(1000, 330), (1365, 320), (1460, 345)]:
        arc_spark(img, 1180, 360, x, y)
        flash(img, x, y, 30, 0.8)
    figure(img, 860, 410, 0.9)
    label(img, (1230, 70), "25% → 100% of the throw as lightning, each enemy")
    label(img, (1230, 88), "the struck enemy too; camera shakes within ~15 m")

    # 3. Lightning Fury in flight: straight, twice a throw's speed, Diablo 2's blue-white bolt (decisions 15-18).
    b3 = (20, 460, 780, 880)
    panel(d, b3, "3. Lightning Fury: a straight blue-white bolt, 2x a throw's speed, 50 m")
    d.line((40, 850, 760, 850), fill=ground, width=2)
    hand = figure(img, 90, 850)
    fury_bolt(img, hand[0] + 20, hand[1] - 4, 540, hand[1] - 4)
    for x in (620, 680, 730):
        creature(img, x, 850, 0.75)
    label(img, (300, 520), "no arc, no drop; no gold")
    label(img, (300, 538), "100% of the throw on the enemy it hits")

    # 4. Lightning Fury's burst, with Pierce.
    b4 = (800, 460, 1580, 880)
    panel(d, b4, "4. Each impact: flash, crack, a Dundr bolt at each enemy within 9 m")
    d.line((820, 850, 1560, 850), fill=ground, width=2)
    wall = layer()
    ImageDraw.Draw(wall).rectangle((1500, 600, 1560, 850), fill=(95, 90, 85, 255))
    img.alpha_composite(wall)
    pack = [(1000, 1.0), (1240, 0.9), (870, 0.8), (1110, 0.85), (1350, 0.8), (1430, 0.75)]
    for x, s in pack:
        creature(img, x, 850, s)
    # First impact on the front creature, then (Pierce) a second burst on the wall behind the pack.
    for cx, cy, targets in [(1000, 760, [(870, 770), (1110, 775), (1240, 760), (1350, 775)]),
                            (1500, 720, [(1430, 785), (1350, 770), (1240, 765)])]:
        flash(img, cx, cy, 55)
        for tx, ty in targets:
            f = 0.72
            dundr_bolt(img, cx, cy, cx + (tx - cx) * f, cy + (ty - cy) * f)
    fury_bolt(img, 1330, 720, 1500, 720, trail=False)
    t = layer()
    ImageDraw.Draw(t).line((1010, 755, 1380, 722), fill=BOLT + (60,), width=6)
    img.alpha_composite(t.filter(ImageFilter.GaussianBlur(5)))
    label(img, (830, 520), "bolts fly straight 9 m through creatures: 25% → 60% of the throw as lightning each")
    label(img, (830, 538), "Pierce (23% → 85%): the javelin passes through and bursts again, here on the wall")
    img.convert("RGB").save(out)


if __name__ == "__main__":
    main(sys.argv[1])
