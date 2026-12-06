# Draws the app icon from the chick into unity/Assets/PewPewSquad/Art:
# icon.png (all platforms) and the two layers of Android's adaptive icon.
#   python3 unity/Tools/make-icon.py      (needs Pillow: pip install pillow)
import os
from PIL import Image, ImageDraw

root = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
chick = Image.open(os.path.join(root, 'art-source', 'image', 'chick', 'chick-hero.png')).convert('RGBA')
out = os.path.join(root, 'unity', 'Assets', 'PewPewSquad', 'Art')
os.makedirs(out, exist_ok=True)
S = 1024

def background():
    # Vertical gradient like the lane, with a blue "+1" pad glow behind the chick
    bg = Image.new('RGBA', (S, S))
    d = ImageDraw.Draw(bg)
    top, bottom = (0x7d, 0x9b, 0xc9), (0x2f, 0x3f, 0x63)
    for y in range(S):
        t = y / (S - 1)
        d.line([(0, y), (S, y)], fill=tuple(int(a + (b - a) * t) for a, b in zip(top, bottom)) + (255,))
    d.ellipse([S * 0.18, S * 0.2, S * 0.82, S * 0.84], fill=(0x5a, 0xa0, 0xff, 90))
    return bg

def chick_layer(height):
    # Nearest-neighbour scaling keeps the pixel art crisp
    h = int(height)
    w = round(chick.width * h / chick.height)
    layer = Image.new('RGBA', (S, S))
    layer.alpha_composite(chick.resize((w, h), Image.NEAREST), ((S - w) // 2, (S - h) // 2))
    return layer

bg = background()
icon = bg.copy()
icon.alpha_composite(chick_layer(S * 0.82))
icon.save(os.path.join(out, 'icon.png'))
bg.save(os.path.join(out, 'icon-background.png'))
chick_layer(S * 0.58).save(os.path.join(out, 'icon-foreground.png'))  # adaptive icons crop to the centre 66%
print('icons ->', out)
