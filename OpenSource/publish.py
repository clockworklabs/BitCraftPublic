#!/usr/bin/env python3
"""Build the public (BitCraftPublic) tree from a commit of this repository.

    python3 OpenSource/publish.py DEST [--ref HEAD]          # everything (used by CI)
    python3 OpenSource/publish.py DEST --stage-only [--resume] [--budget SECONDS]
    python3 OpenSource/publish.py DEST --finish                # front matter + transform + guard
    python3 OpenSource/publish.py DEST --guard-only

1. Stage: write every committed file selected by publish-allowlist.txt, minus the third-party packages
   in publish-exclude.txt, into DEST (read from git objects at --ref, so local edits never leak in).
   Git LFS files are written with their content (git lfs smudge), so the public repo needs no LFS.
2. Front matter: copy OpenSource/PublicRoot/* (README, LICENSE, ...) to the root of DEST.
3. Transform: run publish_transform.py on DEST (defines, renderer features, fallback shaders...) and
   write OpenSource/RestoreVendorReferences.patch, which undoes it for people who own the packages.
4. Guard: fail if anything in DEST looks like it should not be published (see guard()).

DEST is wiped first, except for a .git directory, so it can be the working copy of the public repo.
Used by .github/workflows/open-source.yaml; run it locally for a dry run and open DEST in Unity.
"""
import argparse, fnmatch, os, re, shutil, stat, subprocess, sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(HERE)
sys.path.insert(0, HERE)
import publish_transform  # noqa: E402

LFS_HEADER = b"version https://git-lfs.github.com/spec/v1"
MAX_FILE_BYTES = 100 * 1024 * 1024  # GitHub rejects larger files.
# Only these top-level entries may appear under Assets/ in the public tree. A package imported at
# Assets/<Vendor>/ is not on this list, so it fails the guard instead of being published silently.
EXPECTED_ASSETS_FILE = os.path.join(HERE, "public-assets-entries.txt")
# Text found in Asset Store packages' licence files. Assembled at runtime so this file does not
# contain it verbatim (otherwise the guard flags publish.py itself).
EULA_MARKERS = (b"Asset Store " + b"EULA", b"Unity Asset Store End User " + b"License")
SECRET_PATTERNS = {
    "private key": re.compile(rb"-----BEGIN (?:RSA |EC |OPENSSH |DSA |)PRIVATE KEY-----"),
    "AWS access key": re.compile(rb"\bAKIA[0-9A-Z]{16}\b"),
    "GitHub token": re.compile(rb"\bgh[pousr]_[A-Za-z0-9]{36,}\b"),
    "Slack token": re.compile(rb"\bxox[abprs]-[A-Za-z0-9-]{10,}"),
    "Google API key": re.compile(rb"\bAIza[0-9A-Za-z_\-]{35}\b"),
    "Stripe live key": re.compile(rb"\bsk_live_[0-9A-Za-z]{20,}"),
    "internal host": re.compile(publish_transform.INTERNAL_HOSTS.pattern.encode()),
}


def git(*args, **kw):
    return subprocess.run(["git", "-C", REPO, "-c", "core.checkStat=minimal", "-c", "core.quotepath=off", *args],
                          capture_output=True, check=True, **kw).stdout


def read_list(path):
    with open(path, encoding="utf-8") as f:
        return [l.strip() for l in f if l.strip() and not l.lstrip().startswith("#")]


def selected_files(ref):
    rules = read_list(os.path.join(HERE, "publish-allowlist.txt"))
    include = [r for r in rules if not r.startswith("!")]
    skip = [r[1:] for r in rules if r.startswith("!")]
    vendor = read_list(os.path.join(HERE, "publish-exclude.txt"))
    out = []
    for entry in git("ls-tree", "-r", "-l", "-z", "--full-tree", ref).split(b"\0"):
        if not entry:
            continue
        meta, path = entry.split(b"\t", 1)
        mode, kind, oid, size = meta.decode().split()
        path = path.decode("utf-8", "surrogateescape")
        if kind != "blob":
            continue
        if not any(path == i or path.startswith(i + "/") for i in include):
            continue
        if any(path == v or path == v + ".meta" or path.startswith(v + "/") for v in vendor):
            continue
        if any(fnmatch.fnmatchcase(path, s) for s in skip):
            continue
        out.append((mode, oid, path, int(size)))
    return out


def stage(dest, files, resume=False, budget=None):
    import time
    start = time.time()
    if os.path.isdir(dest) and not resume:
        for name in os.listdir(dest):
            if name != ".git":
                p = os.path.join(dest, name)
                shutil.rmtree(p) if os.path.isdir(p) and not os.path.islink(p) else os.remove(p)
    os.makedirs(dest, exist_ok=True)
    from concurrent.futures import ThreadPoolExecutor
    proc = subprocess.Popen(["git", "-C", REPO, "cat-file", "--batch"], stdin=subprocess.PIPE, stdout=subprocess.PIPE)
    lfs = []
    written = skipped = 0

    def write(mode, path, target, data):
        os.makedirs(os.path.dirname(target), exist_ok=True)
        if mode == "120000":
            os.symlink(data.decode(), target)
            return
        with open(target, "wb") as f:
            f.write(data)
        if mode == "100755":
            os.chmod(target, os.stat(target).st_mode | stat.S_IXUSR | stat.S_IXGRP | stat.S_IXOTH)

    # Writing many small files is latency-bound (especially on network or virtualised file systems),
    # so blobs are read sequentially and written by a pool of threads.
    pending = []
    with ThreadPoolExecutor(max_workers=16) as pool:
        for mode, oid, path, size in files:
            target = os.path.join(dest, path)
            if resume and os.path.lexists(target) and os.path.getsize(target) == size:
                skipped += 1
                continue
            if budget and time.time() - start > budget:
                break
            proc.stdin.write(oid.encode() + b"\n")
            proc.stdin.flush()
            length = int(proc.stdout.readline().split()[2])
            data = proc.stdout.read(length)
            proc.stdout.read(1)
            if data.startswith(LFS_HEADER):
                lfs.append((path, data))
            pending.append(pool.submit(write, mode, path, target, data))
            written += 1
            if written % 10000 == 0:
                print(f"stage: {written + skipped}/{len(files)} files ({time.time() - start:.0f}s)", flush=True)
            if len(pending) > 256:
                pending = [f for f in pending if not f.done()]
                if len(pending) > 256:
                    pending[0].result()
        for f in pending:
            f.result()
    proc.stdin.close()
    proc.wait()
    resolve_lfs(dest, lfs)
    if budget and time.time() - start > budget and written + skipped < len(files):
        print(f"stage: time budget reached after {written} files ({skipped} already present); run again with --resume")
        return None
    print(f"stage: complete ({written} written, {skipped} already present, {len(files)} total)")
    return lfs


def resolve_lfs(dest, pointers):
    """Replace staged Git LFS pointers with their content, downloading objects missing from the local store.
    A pointer that cannot be resolved is left in place and fails the guard."""
    for path, pointer in pointers:
        r = subprocess.run(["git", "-C", REPO, "lfs", "smudge", "--", path], input=pointer, capture_output=True)
        if r.returncode != 0 or r.stdout.startswith(LFS_HEADER):
            print(f"stage: could not resolve Git LFS file {path}: {r.stderr.decode(errors='replace').strip()}")
            continue
        with open(os.path.join(dest, path), "wb") as f:
            f.write(r.stdout)
    if pointers:
        print(f"stage: resolved {len(pointers)} Git LFS files")


def lfs_pointers(dest, files):
    out = []
    for _, _, path, _ in files:
        target = os.path.join(dest, path)
        if os.path.isfile(target) and os.path.getsize(target) < 1024:
            with open(target, "rb") as f:
                if f.read(len(LFS_HEADER)) == LFS_HEADER:
                    out.append(path)
    return out


RESTORE_PATCH = "OpenSource/RestoreVendorReferences.patch"
TEXT_EXTS = (".mat", ".unity", ".prefab", ".asset", ".hlsl", ".shader", ".json")


def write_restore_patch(dest, files, modified=None):
    """Write DEST/OpenSource/RestoreVendorReferences.patch: the reverse of every change the transform made.

    Someone who owns the third-party packages imports them and applies this patch (see
    OpenSource/restore_vendor_references.py) to get the original materials, renderer features, defines
    and prefabs back. It contains our own project files only (references to vendor GUIDs), no vendor code.
    `modified` is the set of absolute paths the transform wrote; without it, candidate text files are
    compared with the committed versions (slower).
    """
    import difflib
    by_path = {path: oid for _, oid, path, _ in files}
    if modified is None:
        candidates = [p for p in by_path if p.endswith(TEXT_EXTS)]
    else:
        candidates = sorted(os.path.relpath(m, dest) for m in modified)
    proc = subprocess.Popen(["git", "-C", REPO, "cat-file", "--batch"], stdin=subprocess.PIPE, stdout=subprocess.PIPE)
    chunks, count = [], 0
    for rel in candidates:
        oid = by_path.get(rel)
        if oid is None:
            continue
        proc.stdin.write(oid.encode() + b"\n")
        proc.stdin.flush()
        length = int(proc.stdout.readline().split()[2])
        original = proc.stdout.read(length)
        proc.stdout.read(1)
        current = open(os.path.join(dest, rel), "rb").read()
        # Replaced fonts stay replaced: their originals are not available to anyone restoring.
        original = publish_transform.remap_fonts(original.decode("utf-8", "surrogateescape"), rel)[0]
        # Scrubbed internal hosts stay scrubbed: the patch is published.
        original = publish_transform.scrub_internal(original)[0].encode("utf-8", "surrogateescape")
        if current == original:
            continue
        diff = difflib.unified_diff(current.decode("utf-8", "surrogateescape").splitlines(True),
                                    original.decode("utf-8", "surrogateescape").splitlines(True),
                                    f"a/{rel}", f"b/{rel}", n=2)
        text = "".join(line if line.endswith("\n") else line + "\n\\ No newline at end of file\n" for line in diff)
        chunks.append(f"diff --git a/{rel} b/{rel}\n" + text)
        count += 1
    proc.stdin.close()
    proc.wait()
    target = os.path.join(dest, RESTORE_PATCH)
    os.makedirs(os.path.dirname(target), exist_ok=True)
    with open(target, "w", encoding="utf-8", errors="surrogateescape", newline="") as f:
        f.write("".join(chunks))
    print(f"restore patch: {count} files -> {RESTORE_PATCH}")


def front_matter(dest):
    base = os.path.join(HERE, "PublicRoot")
    n = 0
    for dirpath, _, names in os.walk(base):
        for name in names:
            src = os.path.join(dirpath, name)
            dst = os.path.join(dest, os.path.relpath(src, base))
            os.makedirs(os.path.dirname(dst), exist_ok=True)
            shutil.copyfile(src, dst)
            n += 1
    print(f"front matter: copied {n} files")


def guard(dest, lfs_files):
    problems = []
    for p in lfs_files:
        problems.append(f"Git LFS pointer instead of file content: {p}")
    vendor = read_list(os.path.join(HERE, "publish-exclude.txt"))
    for v in vendor:
        if os.path.lexists(os.path.join(dest, v)):
            problems.append(f"third-party package present: {v}")
    expected = set(read_list(EXPECTED_ASSETS_FILE))
    for name in sorted(os.listdir(os.path.join(dest, "Assets"))):
        if name.endswith(".meta"):
            name = name[:-5]
        if name not in expected:
            problems.append(f"unexpected top-level entry Assets/{name} (new package? add it to "
                            f"publish-exclude.txt, or to public-assets-entries.txt if it may be published)")
    defines = open(os.path.join(dest, "ProjectSettings", "ProjectSettings.asset"), encoding="utf-8", errors="replace").read()
    for d in sorted(publish_transform.VENDOR_DEFINES) + list(publish_transform.VENDOR_DEFINE_PREFIXES):
        if re.search(r"[:;]\s*" + re.escape(d), defines):
            problems.append(f"vendor scripting define still set in ProjectSettings: {d}")
    # Files left out by publish-allowlist.txt (e.g. fonts we may not redistribute) must not be referenced.
    unpublished = re.compile(("guid: (" + "|".join(sorted(publish_transform.unpublished_guids(packages=False))) + ")").encode())
    for dirpath, dirs, names in os.walk(dest):
        dirs[:] = [d for d in dirs if d != ".git"]
        for name in names:
            path = os.path.join(dirpath, name)
            rel = os.path.relpath(path, dest)
            if os.path.islink(path):
                continue
            size = os.path.getsize(path)
            if size > MAX_FILE_BYTES:
                problems.append(f"file larger than 100 MiB (GitHub limit): {rel}")
            if size > 20 * 1024 * 1024 or name.endswith((".png", ".fbx", ".tga", ".psd", ".bank", ".dll", ".so", ".exr")):
                continue
            data = open(path, "rb").read()
            if name.endswith(publish_transform.TEXT_ASSET_EXTS) and unpublished.search(data):
                problems.append(f"references a file left out by publish-allowlist.txt: {rel}")
            if any(marker in data for marker in EULA_MARKERS):
                problems.append(f"contains Asset Store licence text (third-party content?): {rel}")
            for label, pattern in SECRET_PATTERNS.items():
                if pattern.search(data):
                    problems.append(f"possible {label}: {rel}")
    if problems:
        print("guard: FAILED")
        for p in problems:
            print("  - " + p)
        return False
    print("guard: ok")
    return True


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("dest")
    ap.add_argument("--ref", default="HEAD")
    ap.add_argument("--stage-only", action="store_true", help="only write the selected files")
    ap.add_argument("--resume", action="store_true", help="keep files already staged (same size)")
    ap.add_argument("--budget", type=float, help="stop staging after this many seconds (exit code 3)")
    ap.add_argument("--finish", action="store_true", help="front matter, transform and guard on a staged DEST")
    ap.add_argument("--guard-only", action="store_true", help="only run the guard on an existing DEST")
    ap.add_argument("--restore-patch-only", action="store_true",
                    help="(re)write the restore patch for an already transformed DEST")
    ap.add_argument("--since", help="with --restore-patch-only: only compare files modified after this file")
    a = ap.parse_args()
    dest = os.path.abspath(a.dest)
    if os.path.commonpath([dest, REPO]) == REPO and not dest.startswith(os.path.join(REPO, "publish") + os.sep):
        sys.exit("DEST must be outside this repository (or under its git-ignored publish/ folder)")
    files = selected_files(a.ref)
    print(f"selected {len(files)} files from {a.ref}", flush=True)
    if a.restore_patch_only:
        modified = None
        if a.since:
            ref_time = os.path.getmtime(a.since)
            modified = {os.path.join(dest, p) for _, _, p, _ in files
                        if p.endswith(TEXT_EXTS) and os.path.getmtime(os.path.join(dest, p)) > ref_time}
        write_restore_patch(dest, files, modified)
        return
    if not (a.finish or a.guard_only):
        if stage(dest, files, resume=a.resume, budget=a.budget) is None:
            sys.exit(3)
        if a.stage_only:
            return
    if not a.guard_only:
        import time
        front_matter(dest)
        for name, step in publish_transform.STEPS.items():
            t = time.time()
            step(dest)
            print(f"  ({name}: {time.time() - t:.0f}s)", flush=True)
        write_restore_patch(dest, files, publish_transform.MODIFIED)
    sys.exit(0 if guard(dest, lfs_pointers(dest, files)) else 1)


if __name__ == "__main__":
    main()
