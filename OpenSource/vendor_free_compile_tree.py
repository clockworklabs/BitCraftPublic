#!/usr/bin/env python3
"""Make a scripts-only copy of the public (vendor-free) project for a quick compile check.

    python3 OpenSource/vendor_free_compile_tree.py DEST

Writes to DEST (wiped first) the files the C# compiler needs from the tree that publish.py would
publish: scripts, assembly definitions, response files, native/managed plugins with their .meta files,
Packages/ and ProjectSettings/ (vendor scripting defines stripped), plus the compilation-check config.
No art is copied, so Unity opens it in minutes. Used by `compilation-check.sh --without-vendors`.
"""
import os, shutil, sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import publish, publish_transform  # noqa: E402

CODE_EXTS = (".cs", ".asmdef", ".asmref", ".rsp", ".dll", ".so", ".dylib", ".a", ".jslib", ".jspre", ".xml")
EXTRA = ("Assets/link.xml", "Assets/_Project/Tools/BuildTools/Editor/DevAccelerationSystem/ProjectCompilationConfig.asset")


def wanted(path):
    if path.startswith(("Packages/", "ProjectSettings/")):
        return True
    if not path.startswith("Assets/"):
        return False
    base = path[:-5] if path.endswith(".meta") else path
    return base.endswith(CODE_EXTS) or base in EXTRA or ".bundle/" in base or base.endswith(".bundle")


def main():
    dest = os.path.abspath(sys.argv[1])
    files = [f for f in publish.selected_files("HEAD") if wanted(f[2])]
    if os.path.isdir(dest):
        shutil.rmtree(dest)
    publish.stage(dest, files)
    publish_transform.step_defines(dest)
    print(f"vendor-free compile tree: {len(files)} files in {dest}")


if __name__ == "__main__":
    main()
