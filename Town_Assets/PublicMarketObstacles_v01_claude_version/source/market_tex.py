from PIL import Image, ImageDraw, ImageFont
import sys
# Public Market obstacle atlas (3 Nov 2026): 32 palette cells at the bottom (16 x 2 of 32 px), one banner rect at the top.
OUT = sys.argv[1]
S = 512
def H(h): return tuple(int(h[i:i+2], 16) for i in (0, 2, 4))
PAL = ["D6403A", "F08A24", "F4C430", "4FA33A", "2E6B34", "2F6FD0", "223A6B", "E8508C",
       "8A3FC0", "2FB5A8", "F4F1E8", "E8D9B0", "C9A26B", "8A5A2E", "5E3A1C", "B6A24A",
       "1E1E1E", "4A4D52", "9AA0A6", "8C9096", "3E7FD0", "8E959C", "2E8B3C", "E0344B",
       "F7D23A", "8FCB5B", "C8281E", "F28A1E", "CDB88A", "8AC926", "C23A2A", "E0A878"]
im = Image.new("RGB", (S, S), H("E8D9B0"))
d = ImageDraw.Draw(im)
for i, c in enumerate(PAL):
    x0 = (i % 16) * 32; y0 = 448 + (i // 16) * 32
    d.rectangle((x0, y0, x0 + 31, y0 + 31), fill=H(c))

def font(size):
    for f in ("impact.ttf", "arialbd.ttf", "arial.ttf"):
        try: return ImageFont.truetype(f, size)
        except Exception: pass
    return ImageFont.load_default()

# B1: hanging sale banner 400 x 90 at (0, 0): red field, cream border, bold fictional shop text, bunting dots
d.rectangle((0, 0, 399, 89), fill=H("D6403A"))
d.rectangle((0, 0, 399, 89), outline=H("F4F1E8"), width=6)
f = font(54)
txt = "SULIT SALE!"
w = d.textlength(txt, font=f)
d.text(((400 - w) / 2, 10), txt, font=f, fill=H("F7D23A"), stroke_width=3, stroke_fill=H("5E3A1C"))
for k in range(9): d.ellipse((14 + k * 46, 74, 24 + k * 46, 84), fill=H("F4F1E8"))
# B2: second banner 400 x 90 at (0, 100): blue, "TIANGGE" style
d.rectangle((0, 100, 399, 189), fill=H("2F6FD0"))
d.rectangle((0, 100, 399, 189), outline=H("F4F1E8"), width=6)
txt = "BAGONG STOCK"
f2 = font(46); w = d.textlength(txt, font=f2)
d.text(((400 - w) / 2, 118), txt, font=f2, fill=H("F4F1E8"), stroke_width=2, stroke_fill=H("223A6B"))
# P1: licence plate 64 x 32 at (420, 0)
d.rectangle((420, 0, 483, 31), fill=H("F4F1E8")); d.rectangle((420, 0, 483, 31), outline=H("1E1E1E"), width=2)
d.text((428, 6), "MR 482", font=font(18), fill=H("1E1E1E"))
# P2: tricycle plate 64 x 32 at (420, 40)
d.rectangle((420, 40, 483, 71), fill=H("F2C230")); d.rectangle((420, 40, 483, 71), outline=H("1E1E1E"), width=2)
d.text((427, 46), "TC 071", font=font(18), fill=H("1E1E1E"))
im.save(OUT)
print("ok", OUT)
