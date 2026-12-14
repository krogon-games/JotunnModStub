"""Preview of ranked creatures (champion = 3 stars, elite = 4 stars): glow, size, enemy health bar. PIL only.

Writes docs/images/elites_preview.png. Everything is drawn at 2x and downscaled with LANCZOS.
"""
import math
import os

from PIL import Image, ImageDraw, ImageFilter, ImageFont

W, H = 1800, 1100
S = 2  # supersampling
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "docs", "images", "elites_preview.png")

FONT_BOLD = "/usr/share/fonts/truetype/liberation/LiberationSerif-Bold.ttf"
FONT_PLAIN = "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"
_fonts = {}


def font(size, plain=False):
    key = (size, plain)
    if key not in _fonts:
        try:
            _fonts[key] = ImageFont.truetype(FONT_PLAIN if plain else FONT_BOLD, int(size * S))
        except OSError:
            _fonts[key] = ImageFont.load_default()
    return _fonts[key]


BODY = (0x7A, 0x2A, 0x24)
BLUE = (0x88, 0x88, 0xFF)
GOLD = (0xFF, 0xD2, 0x4A)
NAME_YELLOW = (0xFF, 0xFF, 0x77)
STAR = (0xFF, 0xC8, 0x3A)
GREY = (150, 150, 155)


def layer():
    return Image.new("RGBA", (W * S, H * S), (0, 0, 0, 0))


def text(draw, x, y, s, size, fill, outline=2, anchor="mm", plain=False):
    f = font(size, plain)
    o = outline * S * max(1, size / 20) ** 0.5
    o = int(round(o))
    for dx in range(-o, o + 1, max(1, o // 2 or 1)):
        for dy in range(-o, o + 1, max(1, o // 2 or 1)):
            if dx or dy:
                draw.text((x * S + dx, y * S + dy), s, font=f, fill=(10, 8, 6, 255), anchor=anchor)
    draw.text((x * S, y * S), s, font=f, fill=fill + (255,), anchor=anchor)


def draw_star(draw, cx, cy, size):
    """5-point star, size = outer diameter in px (before supersampling)."""
    ro, ri = size / 2 * S, size / 2 * 0.42 * S
    pts = []
    for i in range(10):
        a = -math.pi / 2 + i * math.pi / 5
        r = ro if i % 2 == 0 else ri
        pts.append((cx * S + r * math.cos(a), cy * S + r * math.sin(a)))
    draw.polygon(pts, fill=STAR + (255,), outline=(40, 25, 5, 255), width=max(1, S))


def draw_hud(draw, cx, top, scale, name, name_col, fill_frac, stars, modifiers=None, bar_w=240):
    """Enemy health bar centred on cx, name top at `top`. Returns y below the block."""
    y = top + 10 * scale
    text(draw, cx, y, name, 20 * scale, name_col, outline=1.5 * scale)
    y += 17 * scale
    bw, bh = bar_w * scale, 12 * scale
    x0 = cx - bw / 2
    draw.rectangle([x0 * S, y * S, (x0 + bw) * S, (y + bh) * S], fill=(26, 26, 26, 255), outline=(90, 80, 64, 255), width=max(1, int(scale * S)))
    pad = max(1, scale)
    iw = bw - 2 * pad
    draw.rectangle([(x0 + pad) * S, (y + pad) * S, (x0 + pad + iw * min(1, fill_frac + 0.06)) * S, (y + bh - pad) * S], fill=(120, 24, 20, 255))
    draw.rectangle([(x0 + pad) * S, (y + pad) * S, (x0 + pad + iw * fill_frac) * S, (y + bh - pad) * S], fill=(179, 38, 30, 255))
    y += bh + 5 * scale
    ss, gap = 14 * scale, 3 * scale
    total = stars * ss + (stars - 1) * gap
    for i in range(stars):
        draw_star(draw, cx - total / 2 + ss / 2 + i * (ss + gap), y + ss / 2, ss)
    y += ss + 4 * scale
    if modifiers:
        text(draw, cx, y + 8 * scale, modifiers, 15 * scale, (0xD8, 0xD8, 0xD8), outline=1 * scale, plain=False)
        y += 17 * scale
    return y


def creature_polys(cx, ground, scale):
    """Hunched Greydwarf-like silhouette as (kind, coords) shapes, feet on `ground`."""
    k = scale
    def P(x, y):
        return (cx + x * k, ground + y * k)
    shapes = []
    # legs
    shapes.append(("poly", [P(-26, -70), P(-8, -70), P(-12, 0), P(-32, 0)]))
    shapes.append(("poly", [P(8, -70), P(26, -70), P(32, 0), P(12, 0)]))
    # arms (long, hanging forward)
    shapes.append(("poly", [P(-50, -150), P(-36, -158), P(-62, -70), P(-76, -76)]))
    shapes.append(("poly", [P(50, -150), P(36, -158), P(62, -70), P(76, -76)]))
    # torso, hunched
    shapes.append(("ell", [P(-46, -185), P(46, -60)]))
    # head
    shapes.append(("ell", [P(-24, -226), P(24, -178)]))
    return shapes


def paint(draw, shapes, fill):
    for kind, c in shapes:
        if kind == "poly":
            draw.polygon([(x * S, y * S) for x, y in c], fill=fill)
        else:
            draw.ellipse([c[0][0] * S, c[0][1] * S, c[1][0] * S, c[1][1] * S], fill=fill)


def draw_creature(img, cx, ground, scale, glow_colour=None):
    shapes = creature_polys(cx, ground, scale)
    if glow_colour:
        g = layer()
        paint(ImageDraw.Draw(g), shapes, glow_colour + (255,))
        g = g.filter(ImageFilter.GaussianBlur(22 * S))
        g.putalpha(g.getchannel("A").point(lambda a: int(a * 0.55 * 1.8) if a * 1.8 < 255 else 255).point(lambda a: min(255, a)))
        img.alpha_composite(g)
        p = layer()
        r = 120 * scale
        ImageDraw.Draw(p).ellipse([(cx - r) * S, (ground - r * 0.22) * S, (cx + r) * S, (ground + r * 0.22) * S], fill=glow_colour + (255,))
        p = p.filter(ImageFilter.GaussianBlur(18 * S))
        p.putalpha(p.getchannel("A").point(lambda a: int(a * 0.35)))
        img.alpha_composite(p)
    c = layer()
    d = ImageDraw.Draw(c)
    paint(d, shapes, (0, 0, 0, 90))  # soft rim shade
    paint(d, shapes, BODY + (255,))
    # darker belly / eyes for a bit of shape
    k = scale
    d.ellipse([(cx - 30 * k) * S, (ground - 150 * k) * S, (cx + 30 * k) * S, (ground - 80 * k) * S], fill=(0x62, 0x20, 0x1c, 255))
    for ex in (-10, 10):
        d.ellipse([(cx + ex * k - 3 * k) * S, (ground - 208 * k) * S, (cx + ex * k + 3 * k) * S, (ground - 202 * k) * S], fill=(255, 220, 120, 255))
    img.alpha_composite(c)


def background():
    img = Image.new("RGBA", (W * S, H * S))
    d = ImageDraw.Draw(img)
    top, bot = (22, 30, 44), (6, 8, 12)
    for y in range(H * S):
        t = y / (H * S)
        d.line([(0, y), (W * S, y)], fill=tuple(int(top[i] + (bot[i] - top[i]) * t) for i in range(3)) + (255,))
    return img


def main():
    img = background()
    d = ImageDraw.Draw(img)
    colw = W // 3
    ground = 520
    # ground strip + trees (top row only)
    d.rectangle([0, (ground - 18) * S, W * S, 700 * S], fill=(30, 38, 40, 255))
    d.line([(0, (ground - 18) * S), (W * S, (ground - 18) * S)], fill=(40, 50, 52, 255), width=2 * S)
    for tx, th in [(70, 300), (330, 380), (560, 330), (640, 400), (900, 340), (1180, 390), (1230, 310), (1500, 360), (1740, 320)]:
        d.rectangle([(tx - 7) * S, (ground - 18 - th) * S, (tx + 7) * S, (ground - 18) * S], fill=(12, 16, 22, 255))
        for i in range(5):
            w = 70 - i * 11
            yy = ground - 18 - th + 40 + i * 50 - 60
            d.polygon([((tx - w) * S, (yy + 60) * S), (tx * S, (yy - 20) * S), ((tx + w) * S, (yy + 60) * S)], fill=(12, 18, 24, 255))
    # divider between the top and the bottom row
    d.rectangle([0, 720 * S, W * S, H * S], fill=(14, 16, 20, 255))

    cols = [
        ("2 stars (today)", 1.0, None, "Greydwarf", (255, 255, 255), 1.0, 2, None),
        ("Champion: 3 stars", 1.1, BLUE, "Greydwarf", BLUE, 0.85, 3, "Fleet"),
        ("Elite: 4 stars", 1.2, GOLD, "Hrafn the Unbowed", NAME_YELLOW, 0.70, 4, "Searing · Vampiric · Jailer"),
    ]
    for i, (title, sc, glow, name, ncol, frac, stars, mods) in enumerate(cols):
        cx = colw * i + colw // 2
        text(d, cx, 40, title, 20, GREY, outline=1, plain=True)
        draw_creature(img, cx, ground, sc, glow)
        d = ImageDraw.Draw(img)
        head_top = ground - 226 * sc
        # block height ~ 17+12+5+14+4 (+17), name above head
        block_h = 10 + 17 + 12 + 5 + 14 + 4 + (17 if mods else 0)
        draw_hud(d, cx, head_top - block_h - 22, 1, name, ncol, frac, stars, mods)

    # bottom row: 2.5x
    labels = ["2 stars", "Champion", "Elite"]
    for i, (title, sc, glow, name, ncol, frac, stars, mods) in enumerate(cols):
        cx = colw * i + colw // 2
        text(d, cx, 745, labels[i], 20, GREY, outline=1, plain=True)
        draw_hud(d, cx, 790, 2.5, name, ncol, frac, stars, mods, bar_w=216)  # slightly narrower so the panels don't touch

    text(d, W // 2, 1075, "Preview only: glow colours from elite_ranks.csv (champion #8888FF, elite gold); sizes +10% / +20%; "
         "stars 3 and 4 are new icons beside the game's own 1 and 2.", 14, GREY, outline=0, plain=True)

    out = img.resize((W, H), Image.LANCZOS).convert("RGB")
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    out.save(OUT)
    print("wrote", os.path.normpath(OUT))


if __name__ == "__main__":
    main()
