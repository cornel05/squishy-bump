"""SB-91: background of the WINNER screen (behind frame_winner): a faded lobby screenshot, three podiums and glass glare.

Usage: python tools/ui/winner_bg.py <1920x1080 lobby screenshot, front of the claw machine>
Needs: pip install pillow
Output: Assets/_Project/Art/UI/Resources/UI/winner_bg.png (geometry in pixels of the 1920x1080 design "[Demo]").
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw

OUT = Path(__file__).resolve().parents[2] / "Assets/_Project/Art/UI/Resources/UI/winner_bg.png"
WINDOW = (180, 108, 1740, 812)  # inside of the frame; the rest is hidden by it
LILAC = (167, 139, 239, 255)
FADE = 0.38  # share of white over the photo
SS = 2  # supersampling for smooth edges
# (centre x, top-face centre y, top half-width, bottom half-width)
PODIUMS = [(478, 533, 172, 196), (963, 488, 174, 197), (1442, 540, 170, 193)]
TOP_RY, BOTTOM = 43, 830
GLARE = [[(232, 108), (330, 108), (800, 812), (702, 812)], [(1180, 108), (1262, 108), (1732, 812), (1650, 812)]]


def layer(size, draw):
    image = Image.new("RGBA", (size[0] * SS, size[1] * SS))
    draw(ImageDraw.Draw(image))
    return image.resize(size, Image.LANCZOS)


def main(shot):
    canvas = Image.new("RGBA", (1920, 1080), LILAC)
    width, height = WINDOW[2] - WINDOW[0], WINDOW[3] - WINDOW[1]
    photo = Image.open(shot).convert("RGBA")
    crop_h = round(photo.width * height / width)
    top = min(40, photo.height - crop_h)
    photo = photo.crop((0, top, photo.width, top + crop_h)).resize((width, height), Image.LANCZOS)
    canvas.paste(Image.blend(photo, Image.new("RGBA", photo.size, "white"), FADE), WINDOW[:2])
    for x, y, top_w, bottom_w in PODIUMS:
        def box(*v):
            return [n * SS for n in v]
        canvas.alpha_composite(layer(canvas.size, lambda d: d.polygon(
            [tuple(box(*p)) for p in ((x - top_w, y), (x + top_w, y), (x + bottom_w, BOTTOM), (x - bottom_w, BOTTOM))],
            fill=(152, 170, 164, 215))))
        canvas.alpha_composite(layer(canvas.size, lambda d: d.ellipse(
            box(x - top_w, y - TOP_RY, x + top_w, y + TOP_RY), fill=(212, 219, 214, 235))))
    for strip in GLARE:
        canvas.alpha_composite(layer(canvas.size, lambda d: d.polygon(
            [(px * SS, py * SS) for px, py in strip], fill=(255, 255, 255, 50))))
    canvas.convert("RGB").save(OUT, optimize=True)


if __name__ == "__main__":
    main(sys.argv[1])
