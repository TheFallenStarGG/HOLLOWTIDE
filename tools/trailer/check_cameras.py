#!/usr/bin/env python3
"""Rough sanity check of the trailer cameras against the island terrain (no Unity needed).
It ports World.H() from World.cs; Perlin noise is approximated, so treat clearances under ~0.5 m with suspicion."""
import json, math, os, random, re

ROOT = os.path.dirname(os.path.abspath(__file__))
SRC = open(os.path.join(ROOT, "../../Assets/Scripts/World.cs"), encoding="utf-8").read()

def num(s): return float(s.strip().rstrip("f"))
PADS = [[num(v) for v in m.split(",")] for m in re.findall(r"new Pad\(([^)]*)\)", SRC.split("static readonly Pad[] pads")[1].split("};")[0])]
PATHS = []
for line in SRC.split("static readonly PathDef[] paths")[1].split("\n    };")[0].split("\n"):
    m = re.search(r"new PathDef\(([\d.]+)f", line)
    if m:
        PATHS.append((float(m.group(1)), [[num(v) for v in p.split(",")] for p in re.findall(r"V\(([^)]*)\)", line)]))

_p = list(range(256)); random.Random(0).shuffle(_p)
_p = [151,160,137,91,90,15,131,13,201,95,96,53,194,233,7,225,140,36,103,30,69,142,8,99,37,240,21,10,23,190,6,148,247,120,234,75,0,26,197,62,94,252,219,203,117,35,11,32,57,177,33,88,237,149,56,87,174,20,125,136,171,168,68,175,74,165,71,134,139,48,27,166,77,146,158,231,83,111,229,122,60,211,133,230,220,105,92,41,55,46,245,40,244,102,143,54,65,25,63,161,1,216,80,73,209,76,132,187,208,89,18,169,200,196,135,130,116,188,159,86,164,100,109,198,173,186,3,64,52,217,226,250,124,123,5,202,38,147,118,126,255,82,85,212,207,206,59,227,47,16,58,17,182,189,28,42,223,183,170,213,119,248,152,2,44,154,163,70,221,153,101,155,167,43,172,9,129,22,39,253,19,98,108,110,79,113,224,232,178,185,112,104,218,246,97,228,251,34,242,193,238,210,144,12,191,179,162,241,81,51,145,235,249,14,239,107,49,192,214,31,181,199,106,157,184,84,204,176,115,121,50,45,127,4,150,254,138,236,205,93,222,114,67,29,24,72,243,141,128,195,78,66,215,61,156,180]
P = _p * 2
def perlin(x, y):
    X, Y = int(math.floor(x)) & 255, int(math.floor(y)) & 255
    x -= math.floor(x); y -= math.floor(y)
    f = lambda t: t*t*t*(t*(t*6-15)+10)
    def g(h, a, b):
        h &= 7; u, v = (a, b) if h < 4 else (b, a)
        return (-u if h & 1 else u) + (-2*v if h & 2 else 2*v)
    l = lambda a, b, t: a + (b-a)*t
    u, v = f(x), f(y); A, B = P[X]+Y, P[X+1]+Y
    r = l(l(g(P[A], x, y), g(P[B], x-1, y), u), l(g(P[A+1], x, y-1), g(P[B+1], x-1, y-1), u), v)
    return min(1, max(0, r*0.33 + 0.5))

clamp = lambda v, a=0.0, b=1.0: max(a, min(b, v))
smooth = lambda t: t*t*(3-2*t)
def gauss(x, z, cx, cz, sx, sz): return math.exp(-(((x-cx)/sx)**2 + ((z-cz)/sz)**2)*0.5)
def ell(x, z, cx, cz, rx, rz): return math.hypot((x-cx)/rx, (z-cz)/rz)
def smin(a, b, k):
    h = max(k-abs(a-b), 0)/k; return min(a, b) - h*h*k*0.25
def H(x, z):
    d = ell(x, z, 0, 55, 60, 72)
    for e in ((-90, 76, 46, 52), (100, 82, 42, 56), (6, 160, 74, 58)): d = smin(d, ell(x, z, *e), 0.4)
    d += (perlin(x*0.04+50, z*0.04+50)*2-1)*0.09
    land = smooth(clamp((1-d)/0.38))
    h = -2.4 + 5.6*land
    h += (perlin(x*0.07+9, z*0.07+3)-0.5)*2.4*land + (perlin(x*0.23+2, z*0.23+8)-0.5)*0.5*land
    for g in ((0,30,16,8,2.5),(6,98,16,15,8.5),(-34,36,9,12,3),(34,22,8,10,2.2),(-60,120,14,10,3.5),(70,140,16,12,3),(98,114,20,8,9),(128,84,8,22,8),(68,84,8,22,6)):
        h += gauss(x, z, *g[:4])*g[4]
    marsh = gauss(x, z, -96, 78, 26, 30)
    h += ((0.5 + (perlin(x*0.13+31, z*0.13+17)-0.5)*1.1) - h)*marsh*0.9
    tr = (math.hypot(x+114, z-96)-17)/4.2
    h -= math.exp(-tr*tr)*3.4*clamp(marsh*3)
    for px, pz, r, fall, y in PADS:
        dist = math.hypot(x-px, z-pz)
        if dist < r+fall:
            w = 1 - smooth(clamp((dist-r)/fall))
            h += (y-h)*w
    for width, pts in PATHS:
        best, py = 1e9, 0
        for a, b in zip(pts, pts[1:]):
            ax, az, bx, bz = a[0], a[2], b[0], b[2]
            t = clamp(((x-ax)*(bx-ax)+(z-az)*(bz-az))/max(1e-4, (bx-ax)**2+(bz-az)**2))
            dd = math.hypot(x-(ax+(bx-ax)*t), z-(az+(bz-az)*t))
            if dd < best: best, py = dd, a[1]+(b[1]-a[1])*t
        w = 1 - smooth(clamp((best-width)/2.6))
        if w > 0: h += (py-h)*w
    return h

def main():
    tl = json.load(open(os.path.join(ROOT, "timeline.json"), encoding="utf-8"))
    bad = 0
    for s in tl["shots"]:
        if s["type"] != "3d" or s["space"] != "world" or s["lookSpace"] != "world" or s["action"] in ("fpv", "stairs"):
            continue
        notes = []
        for i, k in enumerate(s["keys"]):
            x, y, z, lx, ly, lz, _ = k["v"]
            g = H(x, z)
            cy = max(g, 0) + y if s["gp"] else y
            ty = max(H(lx, lz), 0) + ly if s["gl"] else ly
            clear = cy - max(g, 0)
            if clear < 0.35: notes.append(f"key{i}: camera only {clear:.2f} m above ground/water")
            for j in range(1, 60):
                t = j/64
                px, py, pz = x+(lx-x)*t, cy+(ty-cy)*t, z+(lz-z)*t
                if H(px, pz) > py:
                    notes.append(f"key{i}: terrain blocks the view {t*100:.0f}% of the way to the target"); break
        if notes: bad += 1; print(s["id"], "->", "; ".join(notes))
    print("shots with warnings:", bad)

if __name__ == "__main__": main()
