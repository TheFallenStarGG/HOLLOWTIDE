import json, os, subprocess
import common

fps = int(os.environ.get("RT_FPS", "30"))
sha = os.environ["OLD_SHA"]
extra = {s.strip() for s in os.environ.get("EXTRA_SHOTS", "").split(",") if s.strip()}


def signatures(tl):
    cues = common.voice_cues(tl)
    out = {}
    for s in tl["shots"]:
        a, b = s["start"], s["start"] + s["dur"]
        shot = {k: v for k, v in s.items() if k not in ("start", "index")}
        subs = [(round(c["start"] - a, 3), round(c["dur"], 3), c["text"], c["who"]) for c in cues if c["start"] < b and c["start"] + c["dur"] + 0.3 > a]
        out[s["id"]] = json.dumps([shot, subs], sort_keys=True)
    return out


new_tl = common.load()
new = signatures(new_tl)
path = os.path.join(common.HERE, "timeline.json")
current = open(path, "rb").read()
open(path, "wb").write(subprocess.check_output(["git", "show", sha + ":tools/trailer/timeline.json"], cwd=common.ROOT))
old_tl = common.load()
old = signatures(old_tl)
open(path, "wb").write(current)

if [(s["id"], s["dur"]) for s in old_tl["shots"]] != [(s["id"], s["dur"]) for s in new_tl["shots"]]:
    raise SystemExit("Shot list or shot lengths changed: run the full render workflow instead.")
unknown = extra - set(new)
if unknown:
    raise SystemExit("Unknown shot names: " + ", ".join(sorted(unknown)))

redo = {i for i in new if new[i] != old[i]} | extra
jobs = common.pieces(new_tl, fps)
picked = [0] + [n for n, job in enumerate(jobs) if n and any(s["id"] in redo for s, _, _ in job)]
print("redoing shots:", ", ".join(s["id"] for s in new_tl["shots"] if s["id"] in redo))
print(len(picked), "render jobs instead of", len(jobs))
with open(os.environ["GITHUB_OUTPUT"], "a") as f:
    f.write("list=%s\n" % picked)
