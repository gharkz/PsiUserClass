"""ORIGINAL 32x32 icons (drawn from scratch; no game assets used): Psi-Shield, Psi-Teleport, Psi-Hurl, Psi-Strike."""
from PIL import Image, ImageDraw
import os, math
OUT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "assets")
VIO, VIO_D, VIO_L, CYAN, INK = (150, 96, 240, 255), (70, 40, 120, 255), (206, 170, 255, 255), (110, 240, 255, 255), (24, 18, 40, 255)

def glow(d, cx, cy):
    for r, a in ((15, 36), (12, 60)): d.ellipse((cx - r, cy - r, cx + r, cy + r), fill=(150, 90, 255, a))

def shield():
    im = Image.new("RGBA", (32, 32), (0, 0, 0, 0)); d = ImageDraw.Draw(im); glow(d, 16, 16)
    pts = [(16, 3), (27, 7), (26, 18), (16, 29), (6, 18), (5, 7)]          # kite shield
    d.polygon(pts, fill=VIO, outline=VIO_D)
    d.polygon([(16, 6), (24, 9), (23, 17), (16, 25)], fill=VIO_L)            # bevel
    for r in (7, 4):                                                          # concentric mind ripples
        d.ellipse((16 - r, 15 - r, 16 + r, 15 + r), outline=CYAN)
    d.ellipse((14, 13, 18, 17), fill=INK); d.point((15, 14), fill=(255, 255, 255, 255))
    return im

def teleport():
    im = Image.new("RGBA", (32, 32), (0, 0, 0, 0)); d = ImageDraw.Draw(im); glow(d, 16, 16)
    d.ellipse((5, 5, 27, 27), outline=VIO_D, width=2)                         # portal ring
    for i in range(3):                                                        # spiral arms
        a0 = i * 2 * math.pi / 3
        pts = [(16 + (2 + t * 0.9) * math.cos(a0 + t * 0.35), 16 + (2 + t * 0.9) * math.sin(a0 + t * 0.35)) for t in range(12)]
        d.line(pts, fill=VIO_L if i else CYAN, width=2)
    d.ellipse((13, 13, 19, 19), fill=INK); d.ellipse((15, 15, 17, 17), fill=CYAN)
    d.polygon([(24, 3), (29, 3), (29, 8)], fill=CYAN)                         # destination marker
    return im

def hurl():
    im = Image.new("RGBA", (32, 32), (0, 0, 0, 0)); d = ImageDraw.Draw(im); glow(d, 16, 16)
    for i, y in enumerate((9, 14, 19)):                                       # motion streaks trailing left-down
        d.line([(3 + i, y + 6), (13 + i, y)], fill=VIO_L if i != 1 else CYAN, width=2)
    d.polygon([(14, 9), (24, 6), (28, 15), (19, 19)], fill=VIO, outline=VIO_D)  # flung block (top/front faces)
    d.polygon([(19, 19), (28, 15), (27, 22), (19, 26)], fill=VIO_D)
    d.polygon([(14, 9), (19, 19), (19, 26), (14, 17)], fill=VIO_L)
    d.polygon([(25, 2), (31, 2), (31, 8)], fill=CYAN)                         # throw direction marker
    d.line([(22, 10), (29, 3)], fill=CYAN, width=1)
    return im

def strike():
    im = Image.new("RGBA", (32, 32), (0, 0, 0, 0)); d = ImageDraw.Draw(im); glow(d, 16, 16)
    d.arc((4, 4, 28, 28), 200, 340, fill=CYAN, width=2)                      # flight arc out and back
    d.arc((7, 7, 25, 25), 20, 160, fill=VIO_L, width=1)
    d.polygon([(25, 6), (28, 9), (12, 25), (9, 22)], fill=VIO_L, outline=VIO_D)  # blade
    d.line([(26, 7), (11, 23)], fill=(255, 255, 255, 255), width=1)           # edge glint
    d.polygon([(7, 20), (12, 25), (10, 27), (5, 22)], fill=VIO_D)             # guard
    d.line([(7, 25), (4, 28)], fill=INK, width=3)                             # grip
    d.polygon([(2, 9), (6, 5), (7, 10)], fill=CYAN)                           # return marker
    return im

def burst(mega):
    im = Image.new("RGBA", (32, 32), (0, 0, 0, 0)); d = ImageDraw.Draw(im); glow(d, 16, 16)
    n, r1, r2 = (12, 15, 7) if mega else (8, 13, 6)                          # starburst points
    pts = []
    for i in range(n * 2):
        a = i * math.pi / n - math.pi / 2
        r = r1 if i % 2 == 0 else r2
        pts.append((16 + r * math.cos(a), 16 + r * math.sin(a)))
    d.polygon(pts, fill=VIO, outline=VIO_D)
    d.ellipse((10, 10, 22, 22), fill=VIO_L)                                   # hot core
    for r in ((5, 9) if mega else (5,)):                                      # mind ripples
        d.ellipse((16 - r, 16 - r, 16 + r, 16 + r), outline=CYAN)
    d.ellipse((14, 14, 18, 18), fill=INK); d.point((15, 15), fill=(255, 255, 255, 255))
    for x, y in ((4, 26), (27, 25), (25, 4)) if mega else ((5, 25), (26, 5)):  # flung rubble
        d.rectangle((x, y, x + 2, y + 2), fill=VIO_D)
    return im

for name, f in (("psishield.png", shield), ("psiteleport.png", teleport), ("psihurl.png", hurl), ("psistrike.png", strike),
                ("psiblast.png", lambda: burst(False)), ("psiflare.png", lambda: burst(True))):
    im = f(); im.save(os.path.join(OUT, name)); im.resize((128, 128), Image.NEAREST).save(os.path.join(OUT, name.replace(".png", "-preview-4x.png")))
print("ok")
