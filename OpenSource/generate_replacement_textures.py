#!/usr/bin/env python3
"""Generate original stand-ins for the third-party textures that BitCraft's own assets reference.

The public repository does not include the Asset Store packages (see publish-exclude.txt), but some of our
materials use textures from them (noise, caustics, foam, smoke puffs, normal maps...). This script draws
procedural replacements with the same import settings (at most 512 px; 256 for normal maps, 1024 for sprite sheets), writes them to
Assets/_Project/StaticAssets/Textures/OpenReplacements/, and records the mapping in
OpenSource/texture-replacements.json. publish_transform.py ("textures" step) then points our assets at
the replacements. The private project keeps using the originals.

Everything is generated from fixed seeds, so re-running produces identical files.
Usage: python3 OpenSource/generate_replacement_textures.py   (run with the vendor folders present,
       or with them moved aside to _VendorAside/, which is where the original .meta files are read from)
"""
import hashlib, json, os, re, sys
import numpy as np
from PIL import Image

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT_DIR = "Assets/_Project/StaticAssets/Textures/OpenReplacements"

# vendor texture path -> (kind, options). Sizes and import settings come from the original .meta/image.
TEXTURES = {
    "Assets/GPUInstancer/Demos/_SharedResources/Textures/smoke.tif": ("puff", {}),
    "Assets/GPUInstancer/Demos/_SharedResources/Textures/smokeB.tif": ("puff", {"seed": 2}),
    "Assets/GPUInstancer/Resources/Textures/Noise/Fractal_Simplex_normal.png": ("normal", {"beta": 2.0, "strength": 3}),
    "Assets/FlatKit/[Render Pipeline] URP/Water/Textures/water_texture_16_2.png": ("cells", {"cells": 16}),
    "Assets/FlatKit/[Render Pipeline] URP/Water/Textures/water_texture_16_3.png": ("cells", {"cells": 16, "seed": 3}),
    "Assets/Kyeoms_FX/Textures/T_fx_ParticleSet_01_UV.png": ("uvgrid", {"grid": 4}),
    "Assets/Kyeoms_FX/Textures/T_fx_ParticleSet_Stretch_02_UV.png": ("uvgrid", {"grid": 4}),
    "Assets/Kyeoms_FX/Textures/T_fx_ParticleSet_01.tga": ("puffsheet", {"grid": 4}),
    "Assets/Kyeoms_FX/Textures/T_fx_ParticleSet_Stretch_02.tga": ("puffsheet", {"grid": 4, "stretch": 3}),
    "Assets/VFX_Klaus/Textures/Tex_fx_particle_set.tga": ("puffsheet", {"grid": 4, "seed": 5}),
    "Assets/LazyEti/FakePointLight/_ExampleScenes/_Textures/PerlinNoiseTex.png": ("noise", {"beta": 2.2}),
    "Assets/OrdossFX/SelectionBasesFX/Textures/Expl.png": ("puff", {"seed": 7, "hot": True}),
    "Assets/OrdossFX/SelectionBasesFX/Textures/HexParticle.png": ("hex", {}),
    "Assets/OrdossFX/SelectionBasesFX/Textures/Mask.png": ("radial", {}),
    "Assets/OrdossFX/SelectionBasesFX/Textures/Noise1.png": ("noise", {"beta": 1.8, "seed": 11}),
    "Assets/OrdossFX/SelectionBasesFX/Textures/Noise3.png": ("noise", {"beta": 2.4, "seed": 13}),
    "Assets/OrdossFX/SelectionBasesFX/Textures/Noise5.png": ("noise", {"beta": 2.0, "seed": 15}),
    "Assets/OrdossFX/SelectionBasesFX/Textures/Particle 1.png": ("radial", {"soft": True}),
    "Assets/OrdossFX/SelectionBasesFX/Textures/QuadParticle.png": ("radial", {"square": True}),
    "Assets/Plugins/RootMotion/FinalIK/_DEMOS/Assets/Environments/Textures/Sand 3.png": ("sand", {"tint": (0.86, 0.78, 0.62)}),
    "Assets/Plugins/RootMotion/FinalIK/_DEMOS/Assets/Environments/Textures/Sand_bw_style.png": ("sand", {"tint": (1, 1, 1), "seed": 17}),
    "Assets/Stylized Water For URP/Textures/Caustics/Caustics 2.png": ("caustics", {}),
    "Assets/Stylized Water For URP/Textures/Caustics/Caustics 3.png": ("caustics", {"seed": 19}),
    "Assets/Stylized Water For URP/Textures/Foam/Foam 4.png": ("foam", {}),
    "Assets/Stylized Water For URP/Textures/Foam/Foam 5.png": ("foam", {"seed": 23}),
    "Assets/Stylized Water For URP/Textures/Normals/Normals 1.png": ("normal", {"beta": 2.4, "strength": 2}),
    "Assets/StylizedWater2/Materials/Effects/Textures/WaterRipple.png": ("ring", {}),
    "Assets/StylizedWater2/Materials/Effects/Textures/WaterRipple_normal.png": ("ringnormal", {}),
    "Assets/StylizedWater2/Materials/Effects/Textures/WaterSplashUp_6x6.png": ("splashsheet", {"grid": 6}),
    "Assets/StylizedWater2/Materials/Textures/IntersectionNoise.png": ("noise", {"beta": 1.6, "seed": 29}),
    "Assets/StylizedWater2/Materials/Textures/RoughWaves.png": ("normal", {"beta": 2.0, "strength": 4, "seed": 31}),
    "Assets/StylizedWater2/Materials/Textures/SWS_Caustics1.png": ("caustics", {"seed": 37}),
    "Assets/StylizedWater2/Materials/Textures/SWS_Caustics2.png": ("caustics", {"seed": 41}),
    "Assets/StylizedWater2/Materials/Textures/SWS_FoamSea.png": ("foam", {"seed": 43}),
    "Assets/StylizedWater2/Materials/Textures/SWS_Windwaker.png": ("foam", {"seed": 47, "cartoon": True}),
    "Assets/StylizedWater2/Materials/Textures/SmoothWaves.png": ("normal", {"beta": 3.0, "strength": 2, "seed": 53}),
    "Assets/_Project/StaticAssets/Staggart Grass/GustNoise.png": ("noise", {"beta": 2.6, "seed": 59}),
    "Assets/_Project/StaticAssets/Staggart Grass/Materials/Textures/FlowerAtlas.png": ("flowers", {"grid": 4}),
    "Assets/_Project/StaticAssets/Staggart Grass/Materials/Textures/GrassField.png": ("grass", {}),
    "Assets/_Project/StaticAssets/Staggart Grass/_Demo/DemoAssets/Textures/SGS_TerrainCliff_Normals.png": ("normal", {"beta": 1.8, "strength": 3, "seed": 61}),
    "Assets/_Project/StaticAssets/Staggart Grass/_Demo/DemoAssets/Textures/SGS_TerrainDirt_Normals.png": ("normal", {"beta": 1.6, "strength": 2, "seed": 67}),
}


def periodic_noise(n, beta, rng):
    """Tileable 1/f^beta noise in [0, 1] (filtering white noise in frequency space keeps it periodic)."""
    f = np.fft.fftfreq(n)
    r = np.sqrt(f[:, None] ** 2 + f[None, :] ** 2)
    r[0, 0] = 1
    spec = np.fft.fft2(rng.standard_normal((n, n))) / r ** (beta / 2)
    spec[0, 0] = 0
    x = np.real(np.fft.ifft2(spec))
    return (x - x.min()) / (x.max() - x.min())


def worley(n, cells, rng):
    """Tileable distance-to-nearest-point field (cells x cells jittered points), normalised to [0, 1]."""
    pts = (np.stack(np.meshgrid(np.arange(cells), np.arange(cells), indexing="ij"), -1).reshape(-1, 2) + rng.random((cells * cells, 2))) / cells
    y, x = (np.mgrid[0:n, 0:n] + 0.5) / n
    d = np.full((n, n), 9.0)
    d2 = np.full((n, n), 9.0)
    for px, py in pts:
        dx = np.abs(x - px); dx = np.minimum(dx, 1 - dx)
        dy = np.abs(y - py); dy = np.minimum(dy, 1 - dy)
        dist = np.sqrt(dx * dx + dy * dy)
        d2 = np.where(dist < d, d, np.minimum(d2, dist))
        d = np.minimum(d, dist)
    return d * cells, (d2 - d) * cells


def to_normal(h, strength):
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * strength * h.shape[0] / 64
    dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * strength * h.shape[0] / 64
    nrm = np.stack([-dx, -dy, np.ones_like(h)], -1)
    nrm /= np.linalg.norm(nrm, axis=-1, keepdims=True)
    return nrm * 0.5 + 0.5


def centred(n):
    y, x = (np.mgrid[0:n, 0:n] + 0.5) / n * 2 - 1
    return x, y


def puff(n, rng, hot=False):
    x, y = centred(n)
    r = np.sqrt(x * x + y * y)
    shape = np.clip(1 - r, 0, 1) ** 1.5
    detail = periodic_noise(n, 2.0, rng)
    a = np.clip(shape * (0.55 + 0.9 * detail) - 0.05, 0, 1)
    return a if not hot else np.clip(a * 1.3, 0, 1)


def sheet(n, grid, rng, fn):
    cell = n // grid
    out = np.zeros((n, n))
    for i in range(grid):
        for j in range(grid):
            out[i * cell:(i + 1) * cell, j * cell:(j + 1) * cell] = fn(cell, i * grid + j, rng)
    return out


def generate(kind, n, opt):
    rng = np.random.default_rng(opt.get("seed", 1))
    if kind == "noise":
        return periodic_noise(n, opt["beta"], rng)
    if kind == "normal":
        return to_normal(periodic_noise(n, opt["beta"], rng), opt["strength"])
    if kind == "cells":
        d, _ = worley(n, opt["cells"], rng)
        return np.clip(1 - d, 0, 1) ** 2
    if kind == "caustics":
        _, edge = worley(n, 8, rng)
        warp = periodic_noise(n, 2.5, rng)
        return np.clip(1 - edge * 3.5 + (warp - 0.5) * 0.3, 0, 1) ** 3
    if kind == "foam":
        _, edge = worley(n, 10, rng)
        base = periodic_noise(n, 1.8, rng)
        v = np.clip(1 - edge * 2.5, 0, 1) * (0.4 + base)
        return (v > 0.45).astype(float) if opt.get("cartoon") else np.clip(v, 0, 1)
    if kind == "sand":
        v = 0.75 + 0.25 * periodic_noise(n, 1.2, rng) - 0.1 * periodic_noise(n, 2.8, rng)
        return np.clip(v[..., None] * np.array(opt["tint"])[None, None, :], 0, 1)
    if kind == "puff":
        return puff(n, rng, opt.get("hot", False))
    if kind == "radial":
        x, y = centred(n)
        r = np.maximum(np.abs(x), np.abs(y)) if opt.get("square") else np.sqrt(x * x + y * y)
        return np.clip(1 - r, 0, 1) ** (2.0 if opt.get("soft") else 1.0)
    if kind == "hex":
        x, y = centred(n)
        q = np.maximum(np.abs(x) * 0.866 + np.abs(y) * 0.5, np.abs(y))
        return np.exp(-((q - 0.8) / 0.06) ** 2) + 0.15 * np.clip(0.8 - q, 0, 1)
    if kind == "ring":
        x, y = centred(n)
        r = np.sqrt(x * x + y * y)
        return np.exp(-((r - 0.75) / 0.08) ** 2)
    if kind == "ringnormal":
        x, y = centred(n)
        r = np.sqrt(x * x + y * y)
        return to_normal(np.exp(-((r - 0.75) / 0.08) ** 2), 1.5)
    if kind == "uvgrid":
        g = opt["grid"]
        y, x = (np.mgrid[0:n, 0:n] + 0.5) / n * g
        return np.stack([x % 1, y % 1, np.zeros((n, n))], -1)
    if kind == "puffsheet":
        stretch = opt.get("stretch", 1)
        def cellfn(c, idx, r):
            p = puff(c, r)
            if stretch > 1:
                x, y = centred(c)
                p = p * np.clip(1 - np.abs(y) * stretch, 0, 1) ** 0.5
            return p
        return sheet(n, opt["grid"], rng, cellfn)
    if kind == "splashsheet":
        g = opt["grid"]
        def cellfn(c, idx, r):
            t = idx / (g * g - 1)
            x, y = centred(c)
            out = np.zeros((c, c))
            for k in range(12):
                a = 2 * np.pi * k / 12 + r.random() * 0.3
                px, py = np.cos(a) * 0.6 * t, 0.7 - 1.4 * (t * 1.2 - 0.6 * t * t) - np.sin(a) * 0.1
                out += np.exp(-((x - px) ** 2 + (y - py) ** 2) / (0.02 + 0.03 * (1 - t)))
            return np.clip(out, 0, 1) * (1 - t) ** 0.5
        return sheet(n, g, rng, cellfn)
    if kind == "flowers":
        def cellfn(c, idx, r):
            x, y = centred(c)
            ang = np.arctan2(y, x)
            rad = np.sqrt(x * x + y * y)
            petals = 5 + idx % 3
            edge = 0.55 + 0.25 * np.cos(petals * ang)
            return np.clip((edge - rad) * 12, 0, 1)
        a = sheet(n, opt["grid"], rng, cellfn)
        hue = np.array([[1.0, 0.85, 0.3], [0.95, 0.5, 0.6], [0.7, 0.6, 1.0], [1.0, 1.0, 1.0]])
        g = opt["grid"]; cell = n // g
        rgb = np.ones((n, n, 3))
        for i in range(g):
            rgb[i * cell:(i + 1) * cell] = hue[i % 4]
        return np.concatenate([rgb, a[..., None]], -1)
    if kind == "grass":
        y, x = (np.mgrid[0:n, 0:n] + 0.5) / n
        a = np.zeros((n, n))
        for k in range(24):
            bx = rng.random(); h = 0.5 + 0.5 * rng.random(); w = 0.01 + 0.015 * rng.random(); lean = (rng.random() - 0.5) * 0.2
            t = np.clip((1 - y) / h, 0, 1)
            cx = bx + lean * t * t
            dx = np.abs(x - cx); dx = np.minimum(dx, 1 - dx)
            a = np.maximum(a, ((dx < w * (1 - t)) & (1 - y < h)).astype(float))
        col = np.stack([0.35 + 0.3 * (1 - y), 0.6 + 0.3 * (1 - y), 0.2 * np.ones_like(y)], -1)
        return np.concatenate([col, a[..., None]], -1)
    raise ValueError(kind)


def save(arr, mode, size, path):
    arr = np.asarray(arr, dtype=float)
    if arr.shape[0] != size[1] or arr.shape[1] != size[0]:
        img = Image.fromarray((np.clip(arr, 0, 1) * 255).astype(np.uint8)).resize(size, Image.BILINEAR)
        arr = np.asarray(img, dtype=float) / 255
    if arr.ndim == 2:
        # Single-channel data goes into every channel, so shaders reading .r, .rgb or .a all see it.
        arr = {"RGB": np.repeat(arr[..., None], 3, -1), "RGBA": np.repeat(arr[..., None], 4, -1)}.get(mode, arr)
    elif arr.shape[-1] == 3 and mode == "RGBA":
        arr = np.concatenate([arr, np.ones(arr.shape[:2] + (1,))], -1)
    elif arr.shape[-1] == 4 and mode == "RGB":
        arr = arr[..., :3] * arr[..., 3:]
    elif arr.shape[-1] in (3, 4) and mode == "L":
        arr = arr[..., :3].mean(-1)
    Image.fromarray((np.clip(arr, 0, 1) * 255 + 0.5).astype(np.uint8)).save(path, optimize=True)


def stable_guid(text):
    return hashlib.md5(("bitcraft-open-replacement:" + text).encode()).hexdigest()


def main():
    out_dir = os.path.join(REPO, OUT_DIR)
    os.makedirs(out_dir, exist_ok=True)
    mapping = {}
    for src, (kind, opt) in TEXTURES.items():
        base = next((b for b in (REPO, os.path.join(REPO, "_VendorAside")) if os.path.exists(os.path.join(b, src + ".meta"))), None)
        if base is None:
            sys.exit(f"missing original (needed for its size and import settings): {src}")
        meta = open(os.path.join(base, src + ".meta"), encoding="utf-8").read()
        src_guid = re.search(r"^guid: ([0-9a-f]{32})", meta, re.M).group(1)
        im = Image.open(os.path.join(base, src))
        mode = {"L": "L", "I;16": "L", "I": "L", "RGB": "RGB"}.get(im.mode, "RGBA")
        if getattr(im, "tag_v2", None) and im.tag_v2.get(277, 3) >= 4:
            mode = "RGBA"  # TIFF with an "unspecified" extra sample: PIL reads RGB, Unity uses it as alpha.
        vendor = src.split("/")[1] if not src.startswith("Assets/_Project/StaticAssets/Staggart Grass") else "StaggartGrass"
        vendor = re.sub(r"[^A-Za-z0-9]", "", vendor)
        name = f"{vendor}_{re.sub(r'[^A-Za-z0-9_]+', '_', os.path.splitext(os.path.basename(src))[0])}.png"
        path = os.path.join(out_dir, name)
        # Keep the repository small: stand-ins are capped at 512 px (256 for tiling normal maps, 1024 for
        # sprite sheets), keeping the original aspect ratio. They are sampled by UV, so the lower resolution
        # does not change behaviour.
        cap = 1024 if kind.endswith("sheet") or kind == "flowers" else 256 if kind == "normal" else 512
        scale = min(1.0, cap / max(im.size))
        size = (max(1, round(im.size[0] * scale)), max(1, round(im.size[1] * scale)))
        save(generate(kind, max(size), opt), mode, size, path)
        guid = stable_guid(src)
        # Import settings (texture type, sRGB, wrap, compression...) are copied from the original .meta.
        open(path + ".meta", "w", encoding="utf-8", newline="\n").write(re.sub(r"^guid: [0-9a-f]{32}", f"guid: {guid}", meta, count=1, flags=re.M))
        mapping[src_guid] = {"original": src, "replacement": f"{OUT_DIR}/{name}", "guid": guid, "kind": kind}
        print(f"{kind:12s} {im.size[0]}x{im.size[1]} {mode:4s} {name}")
    with open(os.path.join(REPO, "OpenSource", "texture-replacements.json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(mapping, f, indent=2, sort_keys=True)
        f.write("\n")


if __name__ == "__main__":
    main()
