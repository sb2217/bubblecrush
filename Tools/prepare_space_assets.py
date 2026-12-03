from pathlib import Path
import math
import random
import wave

import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(r"S:\unity\BUBBLE CRUSH")
SOURCE = ROOT / "vibe_images" / "SpaceCharactersPreview_1795697393078_8657cf49.png"
CHARACTERS = ROOT / "Assets" / "Resources" / "SpaceMatch" / "Characters"
UI = ROOT / "Assets" / "Resources" / "SpaceMatch" / "UI"
AUDIO = ROOT / "Assets" / "Resources" / "SpaceMatch" / "Audio"
for folder in (CHARACTERS, UI, AUDIO):
    folder.mkdir(parents=True, exist_ok=True)


def rounded_sprite(size, radius, fill, outline=None, width=4, gradient=None):
    scale = 2
    w, h = size
    image = Image.new("RGBA", (w * scale, h * scale), (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)
    box = (width * scale, width * scale, (w - width) * scale, (h - width) * scale)
    if gradient is None:
        draw.rounded_rectangle(box, radius=radius * scale, fill=fill)
    else:
        top, bottom = gradient
        for y in range(box[1], box[3]):
            t = (y - box[1]) / max(1, box[3] - box[1])
            color = tuple(round(top[i] * (1 - t) + bottom[i] * t) for i in range(4))
            draw.line((box[0], y, box[2], y), fill=color, width=scale)
        mask = Image.new("L", image.size, 0)
        ImageDraw.Draw(mask).rounded_rectangle(box, radius=radius * scale, fill=255)
        image.putalpha(mask)
    if outline:
        draw.rounded_rectangle(box, radius=radius * scale, outline=outline, width=width * scale)
    return image.resize(size, Image.Resampling.LANCZOS)


def extract_characters():
    bgr = cv2.imread(str(SOURCE))
    rgb = cv2.cvtColor(bgr, cv2.COLOR_BGR2RGB)
    names = ["Alien", "Robot", "Astronaut", "Star", "Comet", "Ufo"]
    sheets = []
    for index, name in enumerate(names):
        row, col = divmod(index, 3)
        x0, y0 = col * 341, row * 512
        cell = rgb[y0:y0 + 512, x0:x0 + 341]
        mask = np.zeros(cell.shape[:2], np.uint8)
        background = np.zeros((1, 65), np.float64)
        foreground = np.zeros((1, 65), np.float64)
        rect = (22, 12, cell.shape[1] - 44, cell.shape[0] - 24)
        cv2.grabCut(cell, mask, rect, background, foreground, 7, cv2.GC_INIT_WITH_RECT)
        alpha = np.where((mask == cv2.GC_FGD) | (mask == cv2.GC_PR_FGD), 255, 0).astype(np.uint8)
        count, labels, stats, _ = cv2.connectedComponentsWithStats((alpha > 0).astype(np.uint8), 8)
        cleaned = np.zeros_like(alpha)
        for label in range(1, count):
            area = stats[label, cv2.CC_STAT_AREA]
            if area > 90:
                cleaned[labels == label] = 255
        alpha = cv2.GaussianBlur(cleaned, (3, 3), 0.7)
        rgba = np.dstack((cell, alpha))
        ys, xs = np.where(alpha > 8)
        if len(xs) == 0:
            raise RuntimeError(f"Could not isolate {name}")
        left, right = max(0, xs.min() - 14), min(cell.shape[1], xs.max() + 15)
        top, bottom = max(0, ys.min() - 14), min(cell.shape[0], ys.max() + 15)
        character = Image.fromarray(rgba[top:bottom, left:right], "RGBA")
        character.thumbnail((430, 430), Image.Resampling.LANCZOS)
        canvas = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
        canvas.alpha_composite(character, ((512 - character.width) // 2, (512 - character.height) // 2))
        canvas.save(CHARACTERS / f"{name}.png")
        sheets.append(canvas)
    contact = Image.new("RGBA", (1536, 1024), (18, 22, 50, 255))
    for index, character in enumerate(sheets):
        row, col = divmod(index, 3)
        contact.alpha_composite(character, (col * 512, row * 512))
    contact.save(ROOT / "vibe_images" / "SpaceCharacters_Sheet.png")


def make_background():
    rng = np.random.default_rng(42)
    width = height = 1600
    y, x = np.mgrid[0:height, 0:width]
    base = np.zeros((height, width, 3), dtype=np.float32)
    base[:] = (5, 8, 27)
    blue = np.exp(-(((x - 1150) / 650) ** 2 + ((y - 350) / 520) ** 2))
    purple = np.exp(-(((x - 350) / 720) ** 2 + ((y - 1250) / 600) ** 2))
    base += blue[..., None] * np.array((10, 20, 58))
    base += purple[..., None] * np.array((35, 10, 55))
    noise = rng.normal(0, 1.4, (height, width, 1))
    base = np.clip(base + noise, 0, 255).astype(np.uint8)
    image = Image.fromarray(base, "RGB").convert("RGBA")
    stars = Image.new("RGBA", image.size, (0, 0, 0, 0))
    draw = ImageDraw.Draw(stars)
    random.seed(42)
    for _ in range(520):
        sx, sy = random.randrange(width), random.randrange(height)
        radius = random.choices([1, 1, 2, 2, 3], [40, 30, 18, 9, 3])[0]
        alpha = random.randint(70, 220)
        color = random.choice([(190, 220, 255, alpha), (255, 240, 205, alpha), (205, 190, 255, alpha)])
        draw.ellipse((sx - radius, sy - radius, sx + radius, sy + radius), fill=color)
        if radius == 3:
            draw.line((sx - 7, sy, sx + 7, sy), fill=(color[0], color[1], color[2], alpha // 2), width=1)
            draw.line((sx, sy - 7, sx, sy + 7), fill=(color[0], color[1], color[2], alpha // 2), width=1)
    image = Image.alpha_composite(image, stars)
    image.convert("RGB").save(UI / "SpaceBackground.png", quality=95)


def icon_canvas():
    return Image.new("RGBA", (256, 256), (0, 0, 0, 0))


def make_icons():
    white = (225, 242, 255, 255)
    cyan = (91, 224, 255, 255)
    muted = (131, 150, 191, 255)

    star = icon_canvas()
    points = []
    for i in range(10):
        angle = -math.pi / 2 + i * math.pi / 5
        radius = 102 if i % 2 == 0 else 46
        points.append((128 + math.cos(angle) * radius, 128 + math.sin(angle) * radius))
    ImageDraw.Draw(star).polygon(points, fill=(255, 211, 92, 255), outline=(255, 241, 178, 255), width=6)
    star.save(UI / "Star.png")

    empty = icon_canvas()
    ImageDraw.Draw(empty).polygon(points, fill=(39, 49, 85, 255), outline=(92, 109, 150, 255), width=6)
    empty.save(UI / "StarEmpty.png")

    lock = icon_canvas()
    draw = ImageDraw.Draw(lock)
    draw.arc((78, 35, 178, 151), 180, 360, fill=muted, width=18)
    draw.rounded_rectangle((55, 105, 201, 220), radius=22, fill=muted)
    draw.ellipse((116, 140, 140, 164), fill=(25, 31, 61, 255))
    draw.rounded_rectangle((123, 155, 133, 188), radius=5, fill=(25, 31, 61, 255))
    lock.save(UI / "Lock.png")

    pause = icon_canvas()
    ImageDraw.Draw(pause).rounded_rectangle((67, 48, 105, 208), radius=14, fill=white)
    ImageDraw.Draw(pause).rounded_rectangle((151, 48, 189, 208), radius=14, fill=white)
    pause.save(UI / "Pause.png")

    home = icon_canvas()
    draw = ImageDraw.Draw(home)
    draw.polygon(((35, 122), (128, 42), (221, 122)), fill=cyan)
    draw.rounded_rectangle((60, 112, 196, 215), radius=12, fill=white)
    draw.rounded_rectangle((109, 151, 147, 215), radius=8, fill=(37, 51, 94, 255))
    home.save(UI / "Home.png")

    restart = icon_canvas()
    draw = ImageDraw.Draw(restart)
    draw.arc((42, 42, 214, 214), 35, 325, fill=white, width=22)
    draw.polygon(((49, 47), (54, 112), (115, 72)), fill=cyan)
    restart.save(UI / "Restart.png")

    sound_on = icon_canvas()
    draw = ImageDraw.Draw(sound_on)
    draw.polygon(((42, 105), (92, 105), (145, 60), (145, 196), (92, 151), (42, 151)), fill=white)
    draw.arc((125, 82, 207, 174), -55, 55, fill=cyan, width=13)
    draw.arc((143, 57, 235, 199), -48, 48, fill=cyan, width=10)
    sound_on.save(UI / "SoundOn.png")

    sound_off = icon_canvas()
    draw = ImageDraw.Draw(sound_off)
    draw.polygon(((42, 105), (92, 105), (145, 60), (145, 196), (92, 151), (42, 151)), fill=muted)
    draw.line((165, 102, 220, 158), fill=(255, 126, 145, 255), width=14)
    draw.line((220, 102, 165, 158), fill=(255, 126, 145, 255), width=14)
    sound_off.save(UI / "SoundOff.png")

    play = icon_canvas()
    ImageDraw.Draw(play).polygon(((79, 48), (207, 128), (79, 208)), fill=white)
    play.save(UI / "Play.png")

    next = icon_canvas()
    ImageDraw.Draw(next).polygon(((49, 48), (166, 128), (49, 208)), fill=white)
    ImageDraw.Draw(next).polygon(((132, 48), (249, 128), (132, 208)), fill=cyan)
    next.save(UI / "Next.png")

    check = icon_canvas()
    ImageDraw.Draw(check).line(((48, 132), (105, 188), (210, 70)), fill=cyan, width=24, joint="curve")
    check.save(UI / "Check.png")


def make_ui_sprites():
    rounded_sprite((512, 512), 54, (12, 18, 48, 238), (91, 123, 196, 170), 5).save(UI / "Panel.png")
    rounded_sprite((512, 180), 62, None, (113, 225, 255, 235), 6,
                   gradient=((55, 79, 170, 255), (35, 42, 112, 255))).save(UI / "Button.png")
    rounded_sprite((512, 180), 62, None, (104, 129, 184, 210), 5,
                   gradient=((29, 39, 83, 255), (20, 27, 65, 255))).save(UI / "ButtonSecondary.png")
    rounded_sprite((256, 256), 44, (18, 27, 65, 255), (62, 83, 137, 255), 5).save(UI / "Tile.png")
    rounded_sprite((256, 256), 44, (26, 51, 94, 255), (91, 224, 255, 255), 9).save(UI / "TileSelected.png")
    rounded_sprite((512, 48), 24, (26, 35, 73, 255)).save(UI / "ProgressBg.png")
    rounded_sprite((512, 48), 24, None, gradient=((79, 220, 255, 255), (137, 104, 255, 255))).save(UI / "ProgressFill.png")
    rounded_sprite((256, 256), 52, (8, 13, 37, 180)).save(UI / "Dim.png")


def make_audio():
    rate = 22050

    def write(name, notes, duration, volume=0.35):
        count = int(rate * duration)
        samples = np.zeros(count, dtype=np.float64)
        for start, length, frequency, gain in notes:
            first = int(start * rate)
            amount = min(int(length * rate), count - first)
            if amount <= 0:
                continue
            t = np.arange(amount) / rate
            attack = np.minimum(1, t / 0.008)
            release = np.minimum(1, (length - t) / 0.045)
            envelope = np.maximum(0, attack * release)
            tone = np.sin(2 * math.pi * frequency * t)
            tone += 0.22 * np.sin(2 * math.pi * frequency * 2 * t)
            samples[first:first + amount] += tone * envelope * gain
        samples = np.tanh(samples * 1.3) * volume
        pcm = (np.clip(samples, -1, 1) * 32767).astype("<i2")
        with wave.open(str(AUDIO / f"{name}.wav"), "wb") as output:
            output.setnchannels(1)
            output.setsampwidth(2)
            output.setframerate(rate)
            output.writeframes(pcm.tobytes())

    write("Button", [(0, 0.09, 720, 0.7)], 0.1)
    write("Select", [(0, 0.07, 560, 0.55)], 0.08)
    write("Swap", [(0, 0.15, 420, 0.55), (0.06, 0.12, 720, 0.45)], 0.18)
    write("Invalid", [(0, 0.11, 190, 0.6), (0.1, 0.14, 145, 0.55)], 0.25)
    write("Match", [(0, 0.12, 660, 0.5), (0.06, 0.14, 880, 0.45), (0.12, 0.18, 1100, 0.4)], 0.32)
    write("Cascade", [(0, 0.12, 880, 0.45), (0.06, 0.14, 1100, 0.4), (0.12, 0.2, 1320, 0.35)], 0.34)
    write("Win", [(0, 0.16, 523, 0.5), (0.14, 0.16, 659, 0.5), (0.28, 0.16, 784, 0.5), (0.42, 0.38, 1047, 0.55)], 0.85)
    write("Lose", [(0, 0.22, 392, 0.45), (0.18, 0.22, 330, 0.45), (0.36, 0.36, 262, 0.5)], 0.78)


extract_characters()
make_background()
make_icons()
make_ui_sprites()
make_audio()
print("Space Match assets created.")
