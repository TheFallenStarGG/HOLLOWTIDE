#!/usr/bin/env python3
"""Adds the edit on top of the rendered frames (letterbox, fades, titles, subtitles) and encodes one segment per shot."""
import argparse, glob, os, subprocess
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from common import ROOT, load, voice_cues

COLORS = {"bone": (222, 214, 196), "ember": (232, 150, 74), "wren": (170, 205, 228)}
PACKS = {"title": "font-title", "italic": "font-italic", "ui": "font-uibold", "type": "font-type", "hand": "font-hand", "child": "font-child"}
FALLBACK = {"title": "Serif", "italic": "Serif-Italic", "ui": "Sans-Bold", "type": "SansMono", "hand": "Serif-Italic", "child": "Sans"}
_fonts, _text = {}, {}

def font(role, size):
    if (role, size) not in _fonts:
        found = glob.glob(os.path.join(ROOT, "Assets/Resources/Downloaded", PACKS[role], "**/*.ttf"), recursive=True)
        if not found:
            found = glob.glob("/usr/share/fonts/**/DejaVu%s.ttf" % FALLBACK[role].replace("Serif-Italic", "Serif*"), recursive=True)
        if not found:
            found = glob.glob("/usr/share/fonts/**/*.ttf", recursive=True)
        _fonts[(role, size)] = ImageFont.truetype(sorted(found)[0], size)
    return _fonts[(role, size)]

def text_layer(s, role, size, color, spacing):
    """RGBA picture of one line of text with a soft dark halo, cached."""
    key = (s, role, size, color, spacing)
    if key not in _text:
        f = font(role, size)
        widths = [f.getlength(ch) + spacing for ch in s] if spacing else [f.getlength(s)]
        pad = size // 2 + 12
        w, h = int(sum(widths)) + pad * 2, int(size * 1.6) + pad * 2
        mask = Image.new("L", (w, h), 0)
        d = ImageDraw.Draw(mask)
        if spacing:
            x = pad
            for ch, cw in zip(s, widths):
                d.text((x, h / 2), ch, font=f, fill=255, anchor="lm")
                x += cw
        else:
            d.text((w / 2, h / 2), s, font=f, fill=255, anchor="mm")
        halo = mask.filter(ImageFilter.GaussianBlur(max(3, size // 9))).point(lambda v: min(255, int(v * 2.2)))
        img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        img.paste((0, 0, 0, 255), (0, 0), halo)
        top = Image.new("RGBA", (w, h), COLORS[color] + (0,))
        top.putalpha(mask)
        img.alpha_composite(top)
        _text[key] = img
    return _text[key]

def draw(img, layer, cx, cy, alpha):
    if alpha <= 0.004:
        return
    if alpha < 0.996:
        layer = layer.copy()
        layer.putalpha(layer.getchannel("A").point(lambda v: int(v * alpha)))
    img.paste(layer, (int(cx - layer.width / 2), int(cy - layer.height / 2)), layer)

def wrap(s, f, width):
    lines = [""]
    for word in s.split():
        trial = (lines[-1] + " " + word).strip()
        if f.getlength(trial) > width and lines[-1]:
            lines.append(word)
        else:
            lines[-1] = trial
    return lines

def clamp(v):
    return max(0.0, min(1.0, v))

def frame(shot, i, fps, W, H, source, cues):
    k = H / 1080.0
    t, dur = i / fps, shot["dur"]
    n = int(round(dur * fps))
    bar = max(0, int((H - W / 2.39) / 2))
    if source is None:
        a = np.zeros((H, W, 3), np.float32)
    else:
        if source.size != (W, H):
            source = source.resize((W, H), Image.LANCZOS)
        a = np.asarray(source, np.float32).copy()
    if shot["flash"] and i < 4:
        # A short burst of colour separation and light on the hard hits.
        off = int((4 - i) * 6 * k)
        if off:
            a[..., 0] = np.roll(a[..., 0], off, axis=1)
            a[..., 2] = np.roll(a[..., 2], -off, axis=1)
        a = a * (1 + 0.18 * (4 - i)) + 6 * (4 - i)
    fade = 1.0
    if shot["fi"] > 0:
        fade *= clamp(t / shot["fi"])
    if shot["fo"] > 0:
        fade *= clamp((n - 1 - i) / fps / shot["fo"])
    if t < shot["bu"]:
        fade = 0.0
    card = shot["type"] == "card"
    if not card:
        a *= fade
    if bar:
        a[:bar] = 0
        a[H - bar:] = 0
    img = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))
    for line in shot["text"]:
        alpha = clamp((t - line["at"]) / 0.7) * (fade if card else clamp((dur - t) / 0.8))
        if card and line["at"] == 0:
            alpha = fade
        push = 1.0 + 0.035 * t / dur
        layer = text_layer(line["s"], line["font"], int(line["size"] * k), line["color"], int(line["spacing"] * k))
        if push > 1.001:
            layer = layer.resize((int(layer.width * push), int(layer.height * push)), Image.BICUBIC)
        draw(img, layer, W / 2, H / 2 + line["y"] * k, alpha)
    now = shot["start"] + t
    for c in cues:
        if c["start"] <= now <= c["start"] + c["dur"] + 0.3:
            alpha = clamp((now - c["start"]) / 0.2) * clamp((c["start"] + c["dur"] + 0.3 - now) / 0.3)
            role, color, size = {"hale": ("hand", "ember", 60), "wren": ("child", "wren", 46)}.get(c["who"], ("italic", "bone", 40))
            y = H - bar - 62 * k
            if c["who"] == "wren" and shot["type"] == "black":
                y = H / 2
            px = int(size * k)
            lines = wrap(c["text"], font(role, px), W * 0.82)
            for n_, line in enumerate(lines):
                up = (len(lines) - 1 - n_) * px * 1.25
                if shot["type"] == "black" and c["who"] == "wren":
                    up -= (len(lines) - 1) * px * 0.6
                draw(img, text_layer(line, role, px, color, 0), W / 2, y - up, alpha)
            break
    return img

def encode(shot, a, cues, first=0, end=None):
    W, H, fps = a.width, a.height, a.fps
    n = int(round(shot["dur"] * fps))
    out = os.path.join(a.out, "seg_%03d_%05d.mp4" % (shot["index"], first))
    p = subprocess.Popen(["ffmpeg", "-y", "-loglevel", "error", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", "%dx%d" % (W, H),
                          "-r", str(fps), "-i", "-", "-c:v", "libx264", "-preset", "slow", "-crf", "17", "-pix_fmt", "yuv420p",
                          "-video_track_timescale", "15360", out], stdin=subprocess.PIPE)
    for i in range(first, n if end is None else end):
        source = None
        if shot["type"] == "3d":
            path = os.path.join(a.frames, "frames", shot["id"], "%05d.jpg" % i)
            if os.path.exists(path):
                source = Image.open(path).convert("RGB")
            elif a.animatic:
                source = Image.new("RGB", (W, H), (14, 20, 30))
                draw(source, text_layer("SHOT  " + shot["id"].upper(), "ui", max(10, int(54 * H / 1080)), "bone", 2), W / 2, H * 0.4, 0.55)
            else:
                raise SystemExit("missing frame " + path)
        p.stdin.write(frame(shot, i, fps, W, H, source, cues).tobytes())
    p.stdin.close()
    if p.wait():
        raise SystemExit("ffmpeg failed on " + shot["id"])

def contact_sheet(folder, out):
    tl = load()
    rows = [s for s in tl["shots"] if s["type"] == "3d"]
    tw, th, per = 480, 270, 8
    for page in range((len(rows) + per - 1) // per):
        part = rows[page * per:(page + 1) * per]
        sheet = Image.new("RGB", (tw * 3, (th + 34) * len(part)), (40, 40, 40))
        d = ImageDraw.Draw(sheet)
        for r, s in enumerate(part):
            y = r * (th + 34)
            d.text((10, y + 6), "%s   (%.1f s, at %d:%04.1f)" % (s["id"], s["dur"], s["start"] // 60, s["start"] % 60), font=font("ui", 22), fill=(255, 255, 255))
            for k in range(3):
                path = os.path.join(folder, "preview_%s_%d.jpg" % (s["id"], k))
                if os.path.exists(path):
                    sheet.paste(Image.open(path).convert("RGB").resize((tw, th)), (k * tw, y + 34))
        sheet.save(os.path.join(out, "contact_%02d.jpg" % (page + 1)), quality=86)

if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("--frames", default="render-raw")
    ap.add_argument("--out", default="render-out")
    ap.add_argument("--shots", default="")
    ap.add_argument("--width", type=int, default=1920)
    ap.add_argument("--height", type=int, default=1080)
    ap.add_argument("--fps", type=int, default=30)
    ap.add_argument("--max-secs", type=float, default=0)
    ap.add_argument("--animatic", action="store_true", help="draw placeholders for shots that were not rendered")
    ap.add_argument("--contact", action="store_true")
    a = ap.parse_args()
    os.makedirs(a.out, exist_ok=True)
    if a.contact:
        contact_sheet(a.frames, a.out)
    else:
        tl = load(a.max_secs)
        cues = voice_cues(tl)
        # "--shots id,id:first:end" (no range means the whole shot)
        wanted = []
        for item in a.shots.split(","):
            if item:
                p = item.split(":")
                wanted.append((p[0], (int(p[1]), int(p[2])) if len(p) == 3 else (0, None)))
        for shot in tl["shots"]:
            ranges = [r for i, r in wanted if i == shot["id"]] if wanted else [(0, None)]
            for first, end in ranges:
                encode(shot, a, cues, first, end)
                print("composed", shot["id"], flush=True)
