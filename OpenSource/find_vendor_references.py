#!/usr/bin/env python3
"""List third-party assets that BitCraft's own files reference.

Scans every tracked text asset outside the excluded folders (publish-exclude.txt) for GUIDs that belong to
files inside them, skipping scripts (handled by the shims and #if guards). Prints one line per vendor asset:
"<vendor asset>\t<number of our files>\t<one example>". See VendorReferences.md for how each is handled.
Run with the vendor folders present.
"""
import collections, os, re, subprocess

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
EXTS = (".mat", ".prefab", ".unity", ".asset", ".controller", ".anim", ".overrideController", ".shadergraph",
        ".shadersubgraph", ".vfx", ".playable", ".mixer", ".spriteatlas", ".terrainlayer", ".lighting", ".preset")


def git(*args):
    return subprocess.run(["git", "-c", "core.checkStat=minimal", *args], cwd=REPO, capture_output=True,
                          text=True, errors="replace").stdout


def main():
    excluded = [l.strip() for l in open(os.path.join(REPO, "OpenSource", "publish-exclude.txt"))
                if l.strip() and not l.startswith("#")]
    vendor = {}
    for path in git("ls-files", "-z", "--", *excluded).split("\0"):
        if path.endswith(".meta"):
            m = re.search(r"^guid: ([0-9a-f]{32})", open(os.path.join(REPO, path), errors="replace").read(), re.M)
            if m and not path[:-5].endswith((".cs", ".dll")):
                vendor[m.group(1)] = path[:-5]
    prefixes = tuple(e + "/" for e in excluded)
    guid = re.compile(r'guid(?:\\?"?:\s*\\?"?|: )([0-9a-f]{32})')
    refs = collections.defaultdict(set)
    for path in git("ls-files", "-z").split("\0"):
        if not path.endswith(EXTS) or path.startswith(prefixes) or not os.path.exists(os.path.join(REPO, path)):
            continue
        for g in set(guid.findall(open(os.path.join(REPO, path), errors="replace").read())):
            if g in vendor:
                refs[vendor[g]].add(path)
    for asset, users in sorted(refs.items()):
        print(f"{asset}\t{len(users)}\t{sorted(users)[0]}")


if __name__ == "__main__":
    main()
