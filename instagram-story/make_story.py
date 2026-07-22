#!/usr/bin/env python3
"""Compose a HYROX-style Instagram Story (1080x1920) from the gym selfie."""
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageOps
import os

HERE = os.path.dirname(os.path.abspath(__file__))
FONTS = os.path.join(HERE, "fonts")

# ---------- brand tokens ----------
YELLOW  = (242, 194, 0, 255)      # #F2C200
WHITE   = (255, 255, 255, 255)
GHOST   = (206, 210, 216, 255)    # cool light gray
BLACK   = (0, 0, 0, 255)
PANEL   = (11, 12, 14, 205)       # dark translucent scorecard panel
PANEL_BD= (255, 255, 255, 38)     # hairline border

W, H = 1080, 1920

# ---------- editable copy (swap in your real numbers) ----------
CFG = dict(
    eyebrow   = "SESSION LOG  ·  22 JUL 2026",
    title     = "HYROX",
    subtitle  = "SIMULATION",
    tagline   = "STRENGTH & CONDITIONING  ·  RX DIVISION",
    result_h  = "SESSION RESULT",
    stamp     = "FINISHER",
    time_lbl  = "FINISH TIME",
    time_val  = "1:12:45",
    stats     = [("RUN", "8.0 KM"), ("STATIONS", "8 / 8"), ("AVG HR", "162")],
    footer    = "100 ТОНА ФИТНЕС   //   PERSONAL BEST",
)

# ---------- fonts ----------
def F(name, size):
    return ImageFont.truetype(os.path.join(FONTS, name), size)

anton      = lambda s: F("Anton-Regular.ttf", s)
barlow_b   = lambda s: F("BarlowCondensed-Bold.ttf", s)
barlow_sb  = lambda s: F("BarlowCondensed-SemiBold.ttf", s)
barlow_m   = lambda s: F("BarlowCondensed-Medium.ttf", s)

def oswald(s, wght=500):            # Cyrillic-capable condensed (for brand name)
    f = F("Oswald-VF.ttf", s)
    try:
        f.set_variation_by_axes([wght])
    except Exception:
        pass
    return f

# ---------- base photo: exif-correct, cover-crop to 1080x1920, keep logo ----------
up = Image.open(os.path.join(HERE, "source-upright.jpg")).convert("RGB")
ow, oh = up.size
scale = H / oh                       # cover by height
sw = int(round(ow * scale))          # scaled width (>1080)
up = up.resize((sw, H), Image.LANCZOS)
# keep the right edge (logo) almost intact: shave only ~40px equiv from right
right_margin = int(round(40 * scale))
left = sw - W - right_margin
left = max(0, min(left, sw - W))
base = up.crop((left, 0, left + W, H)).convert("RGBA")

# gentle overall contrast/pop for a competitive look
from PIL import ImageEnhance
base = ImageEnhance.Contrast(base).enhance(1.06)
base = ImageEnhance.Color(base).enhance(1.05)

canvas = base.copy()

# ---------- gradient scrims for legibility ----------
def vgrad(height, top_a, bot_a):
    g = Image.new("L", (1, height))
    for y in range(height):
        t = y / max(1, height - 1)
        g.putpixel((0, y), int(round(top_a + (bot_a - top_a) * t)))
    return g.resize((W, height))

# top scrim (dark at very top -> clear)
top_h = 620
sc = Image.new("RGBA", (W, top_h), (6, 7, 9, 255))
sc.putalpha(vgrad(top_h, 205, 0))
canvas.alpha_composite(sc, (0, 0))

# bottom scrim (clear -> dark) to seat the scorecard
bot_h = 900
sc2 = Image.new("RGBA", (W, bot_h), (6, 7, 9, 255))
sc2.putalpha(vgrad(bot_h, 0, 225))
canvas.alpha_composite(sc2, (0, H - bot_h))

d = ImageDraw.Draw(canvas)

# ---------- text helpers (tracking + soft shadow + stroke) ----------
def render_line(text, font, fill, tracking=0, stroke_width=0, stroke_fill=BLACK):
    asc, desc = font.getmetrics()
    pad = stroke_width + 8
    advs = [font.getlength(ch) for ch in text]
    total = sum(advs) + tracking * max(0, len(text) - 1)
    tw = int(total) + pad * 2
    th = asc + desc + pad * 2
    tile = Image.new("RGBA", (tw, th), (0, 0, 0, 0))
    td = ImageDraw.Draw(tile)
    x = pad
    for ch, adv in zip(text, advs):
        td.text((x, pad), ch, font=font, fill=fill,
                stroke_width=stroke_width, stroke_fill=stroke_fill)
        x += adv + tracking
    return tile

def stamp(cv, tile, x, y, anchor="la", shadow=(0, 0, 0, 150), sblur=10, soff=(0, 7)):
    tw, th = tile.size
    ax = {"l": 0, "m": tw // 2, "r": tw}[anchor[0]]
    ay = {"a": 0, "m": th // 2, "s": th}[anchor[1]]  # a=top, m=mid, s=bottom
    tlx, tly = int(x - ax), int(y - ay)
    if shadow:
        alpha = tile.split()[3]
        sh = Image.new("RGBA", tile.size, shadow)
        sh.putalpha(alpha)
        sh = sh.filter(ImageFilter.GaussianBlur(sblur))
        cv.alpha_composite(sh, (tlx + soff[0], tly + soff[1]))
    cv.alpha_composite(tile, (tlx, tly))
    return tlx, tly, tw, th

MARGIN = 70

# ========== TOP THIRD ==========
# yellow marker + eyebrow
d.rectangle([MARGIN, 96, MARGIN + 46, 104], fill=YELLOW)
eb = render_line(CFG["eyebrow"], barlow_sb(36), WHITE, tracking=7, stroke_width=0)
stamp(canvas, eb, MARGIN + 66, 82, "la", shadow=(0, 0, 0, 170), sblur=6, soff=(0, 3))

# headline HYROX (huge, white, black outline)
t1 = render_line(CFG["title"], anton(196), WHITE, tracking=2,
                 stroke_width=6, stroke_fill=(0, 0, 0, 255))
_, ty, _, thh = stamp(canvas, t1, MARGIN - 6, 150, "la",
                      shadow=(0, 0, 0, 165), sblur=16, soff=(0, 12))

# subtitle SIMULATION (yellow, outline)
t2 = render_line(CFG["subtitle"], anton(104), YELLOW, tracking=3,
                 stroke_width=5, stroke_fill=(0, 0, 0, 255))
sy = ty + thh - 20
stamp(canvas, t2, MARGIN - 2, sy, "la", shadow=(0, 0, 0, 160), sblur=12, soff=(0, 9))

# tagline rule + label
ry = sy + 150
d.line([MARGIN, ry, W - MARGIN, ry], fill=YELLOW, width=4)
tg = render_line(CFG["tagline"], barlow_sb(33), GHOST, tracking=5)
stamp(canvas, tg, MARGIN, ry + 16, "la", shadow=(0, 0, 0, 150), sblur=5, soff=(0, 3))

# ========== BOTTOM THIRD : scorecard panel ==========
PX0, PX1 = 46, W - 46
PY0, PY1 = 1272, 1892
RAD = 30

# panel (rounded, translucent, hairline border)
panel = Image.new("RGBA", (W, H), (0, 0, 0, 0))
pdraw = ImageDraw.Draw(panel)
pdraw.rounded_rectangle([PX0, PY0, PX1, PY1], radius=RAD, fill=PANEL)
pdraw.rounded_rectangle([PX0, PY0, PX1, PY1], radius=RAD, outline=PANEL_BD, width=2)
# soft shadow behind panel
shadow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
sdraw = ImageDraw.Draw(shadow)
sdraw.rounded_rectangle([PX0, PY0 + 10, PX1, PY1 + 14], radius=RAD, fill=(0, 0, 0, 150))
shadow = shadow.filter(ImageFilter.GaussianBlur(18))
canvas.alpha_composite(shadow)
canvas.alpha_composite(panel)
d = ImageDraw.Draw(canvas)

# header strip (yellow) with title + finisher stamp
hb_h = 74
d.rounded_rectangle([PX0, PY0, PX1, PY0 + hb_h], radius=RAD, fill=YELLOW)
d.rectangle([PX0, PY0 + hb_h - RAD, PX1, PY0 + hb_h], fill=YELLOW)  # square bottom of strip
rh = render_line(CFG["result_h"], barlow_b(42), (10, 10, 12, 255), tracking=4)
stamp(canvas, rh, PX0 + 34, PY0 + hb_h // 2, "lm", shadow=None)
# finisher tag on the right of the strip
stag = render_line(CFG["stamp"], barlow_b(34), (10, 10, 12, 255), tracking=3)
tw, th = stag.size
tag_pad = 18
tbx1 = PX1 - 30
tbx0 = tbx1 - tw - tag_pad * 2
d.rectangle([tbx0, PY0 + 16, tbx1, PY0 + hb_h - 16], outline=(10, 10, 12, 255), width=3)
stamp(canvas, stag, (tbx0 + tbx1) // 2, PY0 + hb_h // 2, "mm", shadow=None)

# finish time block
inx = PX0 + 40
tl = render_line(CFG["time_lbl"], barlow_sb(34), GHOST, tracking=7)
stamp(canvas, tl, inx, PY0 + hb_h + 34, "la", shadow=(0, 0, 0, 120), sblur=4, soff=(0, 2))
tv = render_line(CFG["time_val"], anton(150), YELLOW, tracking=2,
                 stroke_width=3, stroke_fill=(0, 0, 0, 200))
stamp(canvas, tv, inx - 4, PY0 + hb_h + 74, "la", shadow=(0, 0, 0, 130), sblur=8, soff=(0, 6))

# divider
dv_y = PY0 + hb_h + 262
d.line([inx, dv_y, PX1 - 40, dv_y], fill=(255, 255, 255, 55), width=2)

# 3-column stat row
stats = CFG["stats"]
col_w = (PX1 - 40 - inx) / len(stats)
for i, (lbl, val) in enumerate(stats):
    cx = int(inx + col_w * i + col_w / 2)
    sl = render_line(lbl, barlow_sb(32), GHOST, tracking=5)
    stamp(canvas, sl, cx, dv_y + 30, "ma", shadow=(0, 0, 0, 110), sblur=4, soff=(0, 2))
    sv = render_line(val, anton(58), WHITE, tracking=1,
                     stroke_width=2, stroke_fill=(0, 0, 0, 180))
    stamp(canvas, sv, cx, dv_y + 74, "ma", shadow=(0, 0, 0, 120), sblur=6, soff=(0, 4))
    if i > 0:  # vertical separators
        vx = int(inx + col_w * i)
        d.line([vx, dv_y + 34, vx, dv_y + 140], fill=(255, 255, 255, 40), width=2)

# footer line inside panel (Oswald -> renders Cyrillic brand name)
ft = render_line(CFG["footer"], oswald(28, 500), (156, 161, 168, 255), tracking=5)
stamp(canvas, ft, W // 2, PY1 - 40, "ms", shadow=(0, 0, 0, 110), sblur=4, soff=(0, 2))

# ---------- export ----------
out = canvas.convert("RGB")
out_path = os.path.join(HERE, "hyrox-story.jpg")
out.save(out_path, quality=94, subsampling=0)
# preview
prev = out.copy(); prev.thumbnail((720, 1280))
prev.save(os.path.join(HERE, "story_preview.jpg"), quality=90)
print("wrote", out_path, out.size)
