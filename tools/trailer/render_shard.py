#!/usr/bin/env python3
"""One CI render job: run the trailer player for this job's shots under a virtual display, then compose them."""
import os, shutil, subprocess, sys
from common import HERE, ROOT, load, split, pieces

env = os.environ.get
W, H, FPS = int(env("RT_WIDTH", "1920")), int(env("RT_HEIGHT", "1080")), int(env("RT_FPS", "30"))
SHARD = int(env("RT_SHARD", "0"))
PREVIEW = env("RT_PREVIEW", "false") == "true"
MAX = float(env("RT_MAX_SECS", "0") or 0)
PLAYER = os.path.abspath(env("RT_PLAYER", "build/Trailer/trailer.x86_64"))
RAW, OUT = os.path.abspath("render-raw"), os.path.abspath("render-out")

def jobs():
    """Preview: 20 jobs of whole shots. Full video: many short pieces."""
    tl = load(MAX)
    if PREVIEW:
        return [[(s, 0, int(round(s["dur"] * FPS))) for s in job] for job in split(tl, 20)]
    return pieces(tl, FPS)

def plan():
    n = len(jobs())
    with open(os.environ["GITHUB_OUTPUT"], "a") as out:
        out.write("count=%d\nlist=%s\n" % (n, list(range(n))))
    print(n, "render jobs")

def main():
    os.makedirs(RAW, exist_ok=True)
    os.makedirs(OUT, exist_ok=True)
    mine = jobs()[SHARD]
    scene = ["%s:%d:%d" % (s["id"], a, b) for s, a, b in mine if s["type"] == "3d"]
    print("pieces:", ", ".join("%s %d-%d" % (s["id"], a, b) for s, a, b in mine), flush=True)
    if scene or SHARD == 0:
        log = os.path.join(OUT, "player-%d.log" % SHARD)
        cmd = ["xvfb-run", "-a", "-s", "-screen 0 1280x720x24", PLAYER, "-force-glcore", "-screen-fullscreen", "0",
               "-screen-width", "640", "-screen-height", "360", "-logFile", log,
               "-rtOut", RAW, "-rtW", str(W), "-rtH", str(H), "-rtFps", str(FPS), "-rtPreview", "1" if PREVIEW else "0",
               "-rtTimeline", os.path.join(HERE, "timeline.json"), "-rtShots", ",".join(scene) or "none",
               "-rtSfx", "1" if SHARD == 0 else "0"]
        gl = dict(os.environ, LIBGL_ALWAYS_SOFTWARE="1", MESA_GL_VERSION_OVERRIDE="4.5", MESA_GLSL_VERSION_OVERRIDE="450")
        with open(os.path.join(OUT, "xvfb-%d.log" % SHARD), "w") as x:
            code = subprocess.call(cmd, env=gl, stdout=x, stderr=subprocess.STDOUT)
        text = open(log, errors="replace").read() if os.path.exists(log) else ""
        print("\n".join(l for l in text.splitlines() if "TRAILER" in l))
        if code != 0 or not os.path.exists(os.path.join(RAW, "done.txt")):
            print("\n".join(text.splitlines()[-150:]))
            sys.exit("the trailer player failed (exit code %d)" % code)
        report = os.path.join(RAW, "report.txt")
        if os.path.exists(report):
            shutil.copy(report, os.path.join(OUT, "report-%d.txt" % SHARD))
        if os.path.isdir(os.path.join(RAW, "sfx")):
            shutil.copytree(os.path.join(RAW, "sfx"), os.path.join(OUT, "sfx"), dirs_exist_ok=True)
    if PREVIEW:
        for f in os.listdir(RAW):
            if f.startswith("preview_"):
                shutil.copy(os.path.join(RAW, f), OUT)
    elif mine:
        subprocess.check_call([sys.executable, os.path.join(HERE, "compose.py"), "--frames", RAW, "--out", OUT,
                               "--shots", ",".join("%s:%d:%d" % (s["id"], a, b) for s, a, b in mine), "--width", str(W), "--height", str(H),
                               "--fps", str(FPS), "--max-secs", str(MAX)])

if __name__ == "__main__":
    plan() if sys.argv[1:] == ["plan"] else main()
