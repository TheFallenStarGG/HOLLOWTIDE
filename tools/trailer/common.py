"""Timing shared by the compositor, the soundtrack and the render jobs. Everything comes from timeline.json."""
import json, os, subprocess

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "../.."))
INTRO = os.path.join(ROOT, "Assets/Resources/Intro")
VOICE = os.path.join(ROOT, "Assets/Resources/Trailer")

def load(max_secs=0):
    tl = json.load(open(os.path.join(HERE, "timeline.json"), encoding="utf-8"))
    t = 0.0
    for i, s in enumerate(tl["shots"]):
        s["index"], s["start"] = i, t
        t += s["dur"]
    if max_secs > 0:
        tl["shots"] = [s for s in tl["shots"] if s["start"] < max_secs]
    tl["length"] = tl["shots"][-1]["start"] + tl["shots"][-1]["dur"]
    return tl

def duration(path):
    out = subprocess.check_output(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", path])
    return float(out.decode().strip())

def intro_text(clip):
    """Subtitle text of an existing intro line, read from Intro.cs so it can never drift."""
    import re
    src = open(os.path.join(ROOT, "Assets/Scripts/Intro.cs"), encoding="utf-8").read()
    m = re.search(r'AddBeat\("%s", "\w+", "((?:[^"\\]|\\.)*)"' % clip, src)
    return m.group(1).replace("\\u2014", "\u2014") if m else ""

def voice_cues(tl, verbose=False):
    """Every voice line that has audio: new recordings in Assets/Resources/Trailer/ win, then the named intro fallback."""
    start = {s["id"]: s["start"] for s in tl["shots"]}
    cues = []
    for v in tl["vo"]:
        if v["shot"] not in start:
            continue
        path, text = None, v["text"]
        for ext in ("mp3", "wav", "ogg", "m4a"):
            p = os.path.join(VOICE, v["id"] + "." + ext)
            if os.path.exists(p):
                path = p
                break
        if not path and os.path.exists(os.path.join(INTRO, v["id"] + ".mp3")):
            path = os.path.join(INTRO, v["id"] + ".mp3")
        if not path and v["fallback"]:
            path, text = os.path.join(INTRO, v["fallback"] + ".mp3"), intro_text(v["fallback"])
        if not path:
            if verbose:
                print("voice: no recording yet for", v["id"])
            continue
        cues.append(dict(start=start[v["shot"]] + v["at"], dur=duration(path), path=path, text=text, who=v["who"], id=v["id"]))
    cues.sort(key=lambda c: c["start"])
    if verbose:
        for a, b in zip(cues, cues[1:]):
            if a["start"] + a["dur"] > b["start"] + 0.15:
                print("voice: WARNING %s overlaps %s by %.1f s" % (a["id"], b["id"], a["start"] + a["dur"] - b["start"]))
    return cues

def pieces(tl, fps, size=48, limit=250):
    """Full renders: many small jobs that idle machines pick up in turn. Each piece is (shot, first frame, end frame)."""
    frames = {s["id"]: int(round(s["dur"] * fps)) for s in tl["shots"]}
    scenes = [s for s in tl["shots"] if s["type"] == "3d"]
    flat = [(s, 0, frames[s["id"]]) for s in tl["shots"] if s["type"] != "3d"]
    while sum(-(-frames[s["id"]] // size) for s in scenes) > limit:
        size += 8
    jobs = [flat] if flat else []
    for s in scenes:
        n = frames[s["id"]]
        parts = -(-n // size)
        jobs += [[(s, n * i // parts, n * (i + 1) // parts)] for i in range(parts)]
    return jobs

def split(tl, shards):
    """Whole shots per render job, balanced by expected cost, so there are never seams inside a shot."""
    jobs, load_ = [[] for _ in range(shards)], [0.0] * shards
    def cost(s):
        if s["type"] != "3d":
            return 0.05 * s["dur"]
        return s["dur"] + (1.8 if s["action"] == "fpv" else 0.2)
    for s in sorted(tl["shots"], key=cost, reverse=True):
        j = load_.index(min(load_))
        jobs[j].append(s)
        load_[j] += cost(s)
    return jobs
