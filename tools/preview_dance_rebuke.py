"""Preview of Odin's Dance and God's Rebuke (C6, #41; planned on branch claude/trusting-tesla-f8nozb, not built). PIL only.

Run: python3 tools/preview_dance_rebuke.py docs/images/odins_dance_gods_rebuke_preview.png
Krogon's design: docs/class-design.md 5b. The plan and its open points: docs/plan-odins-dance-gods-rebuke.md.
God's Rebuke's look is drawn both ways (A: a spectral shield in front, B: a golden glow on the shield) for Krogon to choose.
"""
import math
import random
import sys

from PIL import Image, ImageDraw, ImageFilter

sys.path.insert(0, __file__.rsplit("/", 1)[0])
from preview_javelins import FONT, SMALL, layer, panel  # noqa: E402
from preview_spear_skills import creature  # noqa: E402

W, H = 1600, 900
BG = (24, 30, 34)
AMBER = (255, 170, 60)
RED = (220, 60, 40)
GOLD = (255, 205, 100)
GOLD_CORE = (255, 240, 190)
SPECTRAL = (200, 225, 255)
TEXT = (205, 205, 210)
GROUND = (80, 74, 60)
random.seed(5)


def label(img, xy, text, font=None):
    ImageDraw.Draw(img).text(xy, text, font=font or SMALL, fill=TEXT)


def top_figure(img, cx, cy, facing, scale=1.0, colour=(150, 160, 175)):
    """A figure seen from above: a body circle and a facing tick."""
    t = layer()
    d = ImageDraw.Draw(t)
    r = 16 * scale
    d.ellipse((cx - r, cy - r, cx + r, cy + r), fill=colour + (255,))
    fx, fy = math.cos(facing), math.sin(facing)
    d.line((cx, cy, cx + fx * r * 1.6, cy + fy * r * 1.6), fill=(235, 235, 235, 255), width=3)
    img.alpha_composite(t)


def top_creature(img, cx, cy, colour=(95, 115, 90)):
    t = layer()
    ImageDraw.Draw(t).ellipse((cx - 14, cy - 14, cx + 14, cy + 14), fill=colour + (255,))
    img.alpha_composite(t)


def hit_flash(img, cx, cy, colour):
    t = layer()
    d = ImageDraw.Draw(t)
    for _ in range(10):
        a = random.uniform(0, 2 * math.pi)
        rr = random.uniform(8, 20)
        d.line((cx, cy, cx + rr * math.cos(a), cy + rr * math.sin(a)), fill=colour + (230,), width=2)
    img.alpha_composite(t.filter(ImageFilter.GaussianBlur(2)))
    img.alpha_composite(t)


def sweep_arc(img, cx, cy, r, start, end, colour, width=14, alpha=200):
    """A curved streak round the caster, fading towards its tail."""
    t = layer()
    d = ImageDraw.Draw(t)
    n = 60
    for i in range(n):
        f = i / n
        a0 = start + (end - start) * f
        a1 = start + (end - start) * (f + 1 / n)
        d.line((cx + r * math.cos(a0), cy + r * math.sin(a0), cx + r * math.cos(a1), cy + r * math.sin(a1)),
               fill=colour + (int(alpha * f),), width=max(2, int(width * f)))
    img.alpha_composite(t.filter(ImageFilter.GaussianBlur(4)))
    img.alpha_composite(t)


def ring(img, cx, cy, r, colour, alpha=150):
    t = layer()
    d = ImageDraw.Draw(t)
    d.ellipse((cx - r, cy - r, cx + r, cy + r), outline=colour + (alpha,), width=6)
    img.alpha_composite(t.filter(ImageFilter.GaussianBlur(5)))
    t = layer()
    ImageDraw.Draw(t).ellipse((cx - r, cy - r, cx + r, cy + r), outline=colour + (alpha,), width=2)
    img.alpha_composite(t)


def wedge(img, cx, cy, r, centre, half, colour, alpha=40):
    t = layer()
    d = ImageDraw.Draw(t)
    a0, a1 = math.degrees(centre - half), math.degrees(centre + half)
    d.pieslice((cx - r, cy - r, cx + r, cy + r), a0, a1, fill=colour + (alpha,), outline=colour + (alpha * 3,))
    img.alpha_composite(t)


def side_figure(img, x, y, colour=(150, 160, 175)):
    """A standing figure from the side, feet at (x, y); returns the shield arm's point."""
    t = layer()
    d = ImageDraw.Draw(t)
    d.ellipse((x - 14, y - 150, x + 14, y - 122), fill=colour + (255,))
    d.line((x, y - 122, x, y - 68), fill=colour + (255,), width=10)
    d.line((x, y - 68, x - 18, y), fill=colour + (255,), width=8)
    d.line((x, y - 68, x + 18, y), fill=colour + (255,), width=8)
    img.alpha_composite(t)
    return x + 24, y - 100


def shield(img, x, y, w=26, h=70, fill=(120, 90, 60), alpha=255):
    t = layer()
    d = ImageDraw.Draw(t)
    d.rounded_rectangle((x - w / 2, y - h / 2, x + w / 2, y + h / 2), radius=10, fill=fill + (alpha,), outline=(70, 55, 40, alpha), width=3)
    img.alpha_composite(t)


def glow(img, x, y, w, h, colour, strength=1.0):
    t = layer()
    d = ImageDraw.Draw(t)
    d.rounded_rectangle((x - w / 2 - 10, y - h / 2 - 10, x + w / 2 + 10, y + h / 2 + 10), radius=16, fill=colour + (min(255, int(150 * strength)),))
    img.alpha_composite(t.filter(ImageFilter.GaussianBlur(14)))


def spear(img, x, y, length=120, colour=(200, 200, 195)):
    t = layer()
    d = ImageDraw.Draw(t)
    d.line((x - length * 0.35, y + 30, x + length * 0.65, y - 50), fill=(120, 90, 60, 255), width=5)
    img.alpha_composite(t)


def main(out):
    img = Image.new("RGBA", (W, H), BG + (255,))
    d = ImageDraw.Draw(img)

    # 1. Odin's Dance, seen from above.
    b1 = (20, 20, 640, 440)
    panel(d, b1, "1. Odin's Dance (from above): one spin, 2.5 m, every enemy once")
    cx, cy = 330, 250
    ring(img, cx, cy, 150, AMBER, alpha=110)
    sweep_arc(img, cx, cy, 70, math.radians(-200), math.radians(140), AMBER, width=16)
    sweep_arc(img, cx, cy, 64, math.radians(-120), math.radians(140), RED, width=8, alpha=160)
    for a in (0, 70, 150, 215, 290):
        x, y = cx + 115 * math.cos(math.radians(a)), cy + 115 * math.sin(math.radians(a))
        top_creature(img, x, y)
        hit_flash(img, x, y, AMBER)
    top_creature(img, cx + 230, cy - 40, colour=(70, 85, 70))
    top_figure(img, cx, cy, math.radians(-30))
    label(img, (40, 60), "amber-and-red streak from the spear tip, a brief glowing ring at the edge")
    label(img, (40, 78), "enemies behind you are hit too; one outside 2.5 m (dark) is not")
    label(img, (40, 400), "110% -> 225% of a thrust each, 5 eitr + a thrust's stamina, no cooldown")

    # 2. God's Rebuke, seen from above: the guarded arc.
    b2 = (660, 20, 1580, 440)
    panel(d, b2, "2. God's Rebuke (from above): guard 240 degrees in front, the back is open")
    cx, cy = 1000, 250
    facing = math.radians(0)
    wedge(img, cx, cy, 170, facing, math.radians(120), GOLD, alpha=45)
    wedge(img, cx, cy, 170, facing + math.pi, math.radians(60), RED, alpha=35)
    top_figure(img, cx, cy, facing)
    for a, guarded in ((0, True), (60, True), (-100, True), (180, False)):
        x, y = cx + 140 * math.cos(math.radians(a)), cy + 140 * math.sin(math.radians(a))
        top_creature(img, x, y)
        t = layer()
        ImageDraw.Draw(t).line((x, y, cx + 25 * math.cos(math.radians(a)), cy + 25 * math.sin(math.radians(a))),
                               fill=(GOLD if guarded else RED) + (200,), width=3)
        img.alpha_composite(t)
    label(img, (1190, 60), "gold: half the physical damage stopped, it fills the bash")
    label(img, (1190, 78), "red (behind): hits as normal; a stagger here ends the stance")
    # The bash's 120-degree, 3 m arc.
    bx, by = 1400, 300
    wedge(img, bx, by, 110, 0, math.radians(60), AMBER, alpha=60)
    top_figure(img, bx, by, 0)
    for a in (-35, 0, 30):
        x, y = bx + 80 * math.cos(math.radians(a)), by + 80 * math.sin(math.radians(a))
        top_creature(img, x, y)
        hit_flash(img, x, y, GOLD_CORE)
    label(img, (1290, 380), "the bash: 120 degrees, 3 m,")
    label(img, (1290, 398), "blunt, a sure crit, knock-back")

    # 3. God's Rebuke look A: a spectral shield copy in front.
    b3 = (20, 460, 790, 880)
    panel(d, b3, "3. Rebuke look A: a see-through spectral shield in front of you")
    d.line((40, 850, 770, 850), fill=GROUND, width=2)
    arm = side_figure(img, 250, 850)
    spear(img, 230, 730)
    shield(img, arm[0], arm[1])
    glow(img, arm[0] + 70, arm[1] - 10, 70, 160, SPECTRAL, 0.8)
    shield(img, arm[0] + 70, arm[1] - 10, w=70, h=160, fill=SPECTRAL, alpha=90)
    creature(img, 560, 850)
    hit_flash(img, arm[0] + 100, arm[1] - 20, GOLD)
    label(img, (40, 500), "a bigger copy of your shield, ghostly blue-white, held in front while you guard")
    label(img, (40, 518), "each stopped hit flashes warm gold on it")
    label(img, (40, 536), "harder: placing a copy of each shield model in front of the arm")

    # 4. God's Rebuke look B: a golden glow on the shield (Claude's recommendation).
    b4 = (810, 460, 1580, 880)
    panel(d, b4, "4. Rebuke look B: your own shield glows gold (recommended)")
    d.line((830, 850, 1560, 850), fill=GROUND, width=2)
    for i, (x, strength) in enumerate(((1000, 0.4), (1330, 1.7))):
        arm = side_figure(img, x, 850)
        spear(img, x - 20, 730)
        glow(img, arm[0], arm[1], 26, 70, GOLD, strength)
        shield(img, arm[0], arm[1])
        if i == 1:
            hit_flash(img, arm[0] + 20, arm[1], GOLD_CORE)
            creature(img, 1480, 850)
    label(img, (850, 500), "the shield you hold glows warm gold, brighter as the bash charges")
    label(img, (850, 518), "each stopped hit flashes gold; the bash fires with a bright burst")
    label(img, (950, 856), "little charge")
    label(img, (1250, 856), "near full: the bash fires")
    img.convert("RGB").save(out)


if __name__ == "__main__":
    main(sys.argv[1])
