from PIL import Image, ImageDraw

w, h = 640, 360
img = Image.new("RGB", (w, h), (20, 24, 30))
draw = ImageDraw.Draw(img)

bars = [90, 145, 120, 200, 170, 240]
bar_w, gap = 42, 24
start_x = (w - (len(bars) * bar_w + (len(bars) - 1) * gap)) // 2
base_y = 285

points = []
for i, bh in enumerate(bars):
    x0 = start_x + i * (bar_w + gap)
    y0 = base_y - bh
    draw.rounded_rectangle([x0, y0, x0 + bar_w, base_y], radius=6, fill=(0, 164, 220))
    points.append((x0 + bar_w // 2, y0 - 18))

draw.line(points, fill=(170, 92, 195), width=5, joint="curve")
for px, py in points:
    draw.ellipse([px - 6, py - 6, px + 6, py + 6], fill=(240, 244, 248))

img.save("thumb.png")
