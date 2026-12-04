#!/usr/bin/env python3
"""Regenerate <Package>.patch files from manifest.json.

Each patch is the exact diff between the vendor file at its baseline commit and the current file,
after normalising both to LF line endings (this repository stores text with LF; vendor packages often
ship CRLF, so the apply step normalises the vendor file first). Derivatives (our modified copies of a vendor file) are diffs from the source file at the
baseline to the derivative, written as a patch on the derivative's own path.

Run from the repository root: python3 OpenSource/VendorPatches/generate_patches.py
"""
import json, os, subprocess, sys, tempfile

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
GIT = ["git", "-C", ROOT, "-c", "core.checkStat=minimal"]


def show(commit, path):
    return subprocess.run(GIT + ["show", f"{commit}:{path}"], capture_output=True, check=True).stdout


def lf(data):
    return data.replace(b"\r\n", b"\n")


def diff_bytes(path, old, new):
    old, new = lf(old), lf(new)
    with tempfile.TemporaryDirectory() as tmp:
        a = os.path.join(tmp, "a", path); b = os.path.join(tmp, "b", path)
        os.makedirs(os.path.dirname(a)); os.makedirs(os.path.dirname(b))
        open(a, "wb").write(old); open(b, "wb").write(new)
        out = subprocess.run(["git", "diff", "--no-index", "--no-prefix", "--no-color", "a/" + path, "b/" + path],
                             cwd=tmp, capture_output=True).stdout
    return out


def main():
    manifest = json.load(open(os.path.join(HERE, "manifest.json")))
    for pkg in manifest["packages"]:
        folder = pkg["folder"]
        chunks = []
        files = [(f, pkg["baseline"]) for f in pkg.get("files", [])] + list(pkg.get("fileBaselines", {}).items())
        for rel, base in files:
            path = f"{folder}/{rel}"
            chunks.append(diff_bytes(path, show(base, path), open(os.path.join(ROOT, path), "rb").read()))
        for d in pkg.get("derivatives", []):
            target = f"{folder}/{d['target']}"; source = f"{folder}/{d['source']}"
            chunks.append(diff_bytes(target, show(pkg["baseline"], source), open(os.path.join(ROOT, target), "rb").read()))
            # Keep the derivative's .meta (ours) so its GUID - and every reference to it - survives re-creation.
            meta_out = os.path.join(HERE, "Meta", target + ".meta")
            os.makedirs(os.path.dirname(meta_out), exist_ok=True)
            open(meta_out, "wb").write(open(os.path.join(ROOT, target + ".meta"), "rb").read())
        data = b"".join(c for c in chunks if c)
        out = os.path.join(HERE, f"{pkg['name']}.patch")
        open(out, "wb").write(data)
        print(f"{pkg['name']}: {len(files)} files, {len(pkg.get('derivatives', []))} derivatives, {data.count(b'@@ ') // 2} hunks -> {os.path.relpath(out, ROOT)}")


if __name__ == "__main__":
    sys.exit(main())
