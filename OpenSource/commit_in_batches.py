#!/usr/bin/env python3
"""Commit and push the changes in a working copy in batches small enough for GitHub.

    python3 OpenSource/commit_in_batches.py REPO_DIR MESSAGE_FILE [--max-mb 1500] [--no-push]

GitHub rejects pushes larger than 2 GB, and the first publish of the full game is several GB. Changed
paths are grouped (in path order) into batches of at most --max-mb of file content; each batch becomes
one commit ("<first line of message> (part i/n)") and is pushed before the next. A normal release fits
in one batch and gets a single commit with the full message. Deletions go in the first batch.
"""
import argparse, os, subprocess, sys


def git(repo, *args, **kw):
    return subprocess.run(["git", "-C", repo, *args], check=True, capture_output=True, text=True, **kw).stdout


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("repo")
    ap.add_argument("message_file")
    ap.add_argument("--max-mb", type=int, default=1500)
    ap.add_argument("--no-push", action="store_true")
    a = ap.parse_args()
    message = open(a.message_file, encoding="utf-8").read()
    git(a.repo, "reset", "-q")  # compare the work tree with HEAD, whatever was staged before
    status = git(a.repo, "status", "--porcelain=v1", "-z", "--untracked-files=all").split("\0")
    changed, deleted = [], []
    i = 0
    while i < len(status):
        entry = status[i]
        i += 1
        if not entry:
            continue
        code, path = entry[:2], entry[3:]
        if code.startswith("R"):
            i += 1  # the rename source follows
        (deleted if "D" in code else changed).append(path)
    if not changed and not deleted:
        print("No changes to publish.")
        return
    batches, current, size = [], [], 0
    limit = a.max_mb * 1024 * 1024
    for path in sorted(changed):
        s = os.path.getsize(os.path.join(a.repo, path)) if os.path.isfile(os.path.join(a.repo, path)) else 0
        if current and size + s > limit:
            batches.append(current)
            current, size = [], 0
        current.append(path)
        size += s
    if current or not batches:
        batches.append(current)
    title, _, body = message.partition("\n")
    for n, batch in enumerate(batches, 1):
        paths = batch + (deleted if n == 1 else [])
        for k in range(0, len(batch), 500):
            git(a.repo, "add", "-A", "--", *batch[k:k + 500])
        if n == 1:
            for k in range(0, len(deleted), 500):
                git(a.repo, "rm", "-q", "--cached", "--ignore-unmatch", "--", *deleted[k:k + 500])
        msg = message if len(batches) == 1 else f"{title} (part {n}/{len(batches)})\n{body}"
        git(a.repo, "commit", "-q", "-F", "-", input=msg)
        print(f"committed part {n}/{len(batches)}: {len(paths)} paths")
        if not a.no_push:
            subprocess.run(["git", "-C", a.repo, "push", "origin", "HEAD"], check=True)
    leftover = git(a.repo, "status", "--porcelain")
    if leftover.strip():
        sys.exit("uncommitted changes remain:\n" + leftover[:2000])


if __name__ == "__main__":
    main()
