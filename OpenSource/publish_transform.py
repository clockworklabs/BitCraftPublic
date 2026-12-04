#!/usr/bin/env python3
"""Transformations applied to the tree that is published to the public repository.

The private repository keeps its paid third-party packages; the public one excludes them
(publish-exclude.txt). A few project files refer to those packages in ways C# defines cannot switch
off, so the published copies are adjusted here:

  defines    Remove vendor scripting define symbols from ProjectSettings.asset so every
             ThirdPartyShims/ stand-in and #if BITCRAFT_* guard takes its vendor-free branch.
  overrides  Copy PublishOverrides/<path> over <path> (e.g. shader includes).
  renderers  Remove URP renderer features implemented by excluded packages from renderer assets
             (URP renders nothing if a renderer has missing features).
  materials  Point materials (.mat files and materials embedded in scenes/prefabs/assets) that use a
             shader from an excluded package at an open fallback shader
             (Assets/_Project/StaticAssets/Shaders/Fallback), chosen by the original shader's name.
             Unmapped vendor shaders fall back to "Invisible" and are listed.
  textures   Point references to vendor textures at the generated open replacements
             (texture-replacements.json, made by generate_replacement_textures.py).
  placeholders  Replace models nested from excluded packages with simple primitives (PLACEHOLDERS),
             e.g. the MOBA Heroes practice dummy.
  fonts      Point text that uses a font we may not redistribute (left out by publish-allowlist.txt)
             at an open (OFL) font from the project (FONT_REPLACEMENTS).
  addressables  Drop Addressables entries whose asset lives in an excluded package or is left out by
             publish-allowlist.txt.
  packages   Drop excluded embedded packages from Packages/packages-lock.json.
  scrub      Blank internal hosts that are not public (INTERNAL_HOSTS), e.g. the staging SpacetimeDB host.

See VendorReferences.md for every vendor asset our files use and how the public build handles it.

Usage (from the repository root, on the tree to publish - never on your working copy unless testing):
  python3 OpenSource/publish_transform.py [--root DIR] [step ...]
With no step names, all steps run. Script GUIDs of excluded packages are read from git (HEAD), so the
excluded folders need not be present in DIR.
"""
import argparse, os, re, subprocess, sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, ".."))

VENDOR_DEFINES = {
    "GPU_INSTANCER", "LETAI_TRUESHADOW", "BITCRAFT_FMOD", "BITCRAFT_FINALIK", "BITCRAFT_DISCORD",
    "BITCRAFT_HEIGHTFOG", "BITCRAFT_LINEWORK", "BITCRAFT_MESHCOMBINER",
}
VENDOR_DEFINE_PREFIXES = ("ODIN_INSPECTOR", "ODIN_VALIDATOR")


# Absolute paths of every file a step rewrote (publish.py turns these into RestoreVendorReferences.patch).
MODIFIED = set()


def excluded_paths():
    with open(os.path.join(HERE, "publish-exclude.txt")) as f:
        return [l.strip() for l in f if l.strip() and not l.startswith("#")]


def git(*args):
    return subprocess.run(["git", "-C", REPO, "-c", "core.checkStat=minimal", *args],
                          capture_output=True, text=True, check=True).stdout


def excluded_script_guids():
    guids = set()
    files = git("ls-files", "-z", "--", *excluded_paths()).split("\0")
    for path in files:
        if path.endswith(".cs.meta"):
            m = re.search(r"^guid: ([0-9a-f]{32})", git("show", f"HEAD:{path}"), re.M)
            if m:
                guids.add(m.group(1))
    return guids


def step_defines(root):
    path = os.path.join(root, "ProjectSettings", "ProjectSettings.asset")
    lines = open(path, newline="").read().split("\n")
    start = next(i for i, l in enumerate(lines) if l.startswith("  scriptingDefineSymbols:"))
    changed = 0
    for i in range(start + 1, len(lines)):
        if not lines[i].startswith("    "):
            break
        key, sep, value = lines[i].partition(": ")
        if not sep:
            continue
        eol = "\r" if value.endswith("\r") else ""
        kept = [d for d in value.rstrip("\r").split(";")
                if d and d not in VENDOR_DEFINES and not d.startswith(VENDOR_DEFINE_PREFIXES)]
        new = f"{key}: {';'.join(kept)}{eol}"
        if new != lines[i]:
            lines[i] = new
            changed += 1
    MODIFIED.add(os.path.abspath(path))
    open(path, "w", newline="").write("\n".join(lines))
    print(f"defines: updated {changed} platform define lists")


def step_overrides(root):
    base = os.path.join(HERE, "PublishOverrides")
    n = 0
    for dirpath, _, files in os.walk(base):
        for f in files:
            if f == "README.md" and dirpath == base:
                continue
            src = os.path.join(dirpath, f)
            dst = os.path.join(root, os.path.relpath(src, base))
            os.makedirs(os.path.dirname(dst), exist_ok=True)
            MODIFIED.add(os.path.abspath(dst))
            with open(src, "rb") as a, open(dst, "wb") as b:
                b.write(a.read())
            n += 1
    print(f"overrides: copied {n} files")


def step_renderers(root):
    guids = excluded_script_guids()
    total = 0
    for dirpath, _, files in os.walk(os.path.join(root, "Assets")):
        for f in files:
            if not f.endswith(".asset"):
                continue
            path = os.path.join(dirpath, f)
            text = open(path, encoding="utf-8", errors="surrogateescape", newline="").read()
            if "m_RendererFeatures:" not in text:
                continue
            docs = re.split(r"(?m)^(?=--- !u!)", text)
            removed = set()
            kept_docs = []
            for d in docs:
                h = re.match(r"--- !u!114 &(-?\d+)", d)
                s = re.search(r"m_Script: \{fileID: 11500000, guid: ([0-9a-f]{32})", d)
                if h and s and s.group(1) in guids:
                    removed.add(int(h.group(1)))
                    continue
                kept_docs.append(d)
            if not removed:
                continue
            text = "".join(kept_docs)
            text = re.sub(r"(?m)^  - \{fileID: (-?\d+)\}\r?\n",
                          lambda m: "" if int(m.group(1)) in removed else m.group(0), text)

            def fix_map(m):
                hexs = m.group(2)
                chunks = [hexs[i:i + 16] for i in range(0, len(hexs), 16)]
                keep = [c for c in chunks
                        if int.from_bytes(bytes.fromhex(c), "little", signed=True) not in removed]
                return m.group(1) + "".join(keep)

            text = re.sub(r"(m_RendererFeatureMap: )([0-9a-f]*)", fix_map, text)
            MODIFIED.add(os.path.abspath(path))
            open(path, "w", encoding="utf-8", errors="surrogateescape", newline="").write(text)
            total += len(removed)
            print(f"renderers: {os.path.relpath(path, root)}: removed {len(removed)} vendor feature(s)")
    print(f"renderers: removed {total} features in total")


FALLBACK_DIR = "Assets/_Project/StaticAssets/Shaders/Fallback"
# Original shader name (exact, or prefix ending in "/") -> fallback shader file.
SHADER_FALLBACKS = {
    "FlatKit/Stylized Surface": "StylizedSurfaceFallback.shader",
    "GPUInstancer/FlatKit/Stylized Surface": "StylizedSurfaceFallback.shader",
    "Universal Render Pipeline/Nature/Stylized Grass": "StylizedGrassFallback.shader",
    "Universal Render Pipeline/FX/Stylized Water 2": "WaterFallback.shader",
    "SelectionBases/": "UnlitScrollingFallback.shader",
}
DEFAULT_FALLBACK = "InvisibleFallback.shader"


def meta_guid(text):
    m = re.search(r"^guid: ([0-9a-f]{32})", text, re.M)
    return m.group(1) if m else None


def excluded_shaders():
    """guid -> shader name for every shader / shader graph in the excluded packages."""
    shaders = {}
    for path in git("ls-files", "-z", "--", *excluded_paths()).split("\0"):
        if path.endswith((".shader", ".shadergraph")):
            guid = meta_guid(git("show", f"HEAD:{path}.meta"))
            if path.endswith(".shader"):
                m = re.search(r'Shader\s+"([^"]+)"', git("show", f"HEAD:{path}"))
                name = m.group(1) if m else os.path.basename(path)
            else:
                name = "Shader Graphs/" + os.path.splitext(os.path.basename(path))[0]
            shaders[guid] = name
    return shaders


def fallback_for(name):
    for key, target in SHADER_FALLBACKS.items():
        if name == key or (key.endswith("/") and name.startswith(key)):
            return target, False
    return DEFAULT_FALLBACK, True


def step_materials(root):
    vendor = excluded_shaders()
    fallback_guids = {}
    for f in set(SHADER_FALLBACKS.values()) | {DEFAULT_FALLBACK}:
        fallback_guids[f] = meta_guid(open(os.path.join(root, FALLBACK_DIR, f + ".meta")).read())
    excluded = [os.path.join(root, p) for p in excluded_paths()]
    # Unity wraps long flow mappings, so "type: 3}" may be on the next line.
    pattern = re.compile(r"m_Shader: \{fileID: -?\d+, guid: ([0-9a-f]{32}),\s+type: 3\}")
    counts, defaulted = {}, {}
    for dirpath, dirs, files in os.walk(os.path.join(root, "Assets")):
        if any(dirpath == e or dirpath.startswith(e + os.sep) for e in excluded):
            dirs[:] = []
            continue
        for f in files:
            # Materials can also be embedded in scenes, prefabs and other assets.
            if not f.endswith((".mat", ".unity", ".prefab", ".asset")):
                continue
            path = os.path.join(dirpath, f)
            text = open(path, encoding="utf-8", errors="surrogateescape", newline="").read()
            if "m_Shader:" not in text:
                continue

            def replace(m):
                if m.group(1) not in vendor:
                    return m.group(0)
                name = vendor[m.group(1)]
                target, is_default = fallback_for(name)
                counts[(name, target)] = counts.get((name, target), 0) + 1
                if is_default:
                    defaulted.setdefault(name, []).append(os.path.relpath(path, root))
                return f"m_Shader: {{fileID: 4800000, guid: {fallback_guids[target]}, type: 3}}"

            new_text = pattern.sub(replace, text)
            if new_text != text:
                MODIFIED.add(os.path.abspath(path))
                open(path, "w", encoding="utf-8", errors="surrogateescape", newline="").write(new_text)
    for (name, target), n in sorted(counts.items(), key=lambda x: -x[1]):
        print(f"materials: {n:5d} x {name} -> {target}")
    for name, paths in defaulted.items():
        print(f"materials: no specific fallback for '{name}' (made invisible): {', '.join(paths[:3])}{' ...' if len(paths) > 3 else ''}")


def unpublished_guids(packages=True):
    """GUIDs of committed assets that are not published: allowlist "!" rules and, with packages, excluded packages."""
    import fnmatch
    skip = [l.strip()[1:] for l in open(os.path.join(HERE, "publish-allowlist.txt"), encoding="utf-8")
            if l.strip().startswith("!")]
    paths = [p for p in git("ls-files", "-z", "--", "*.meta").split("\0")
             if any(fnmatch.fnmatchcase(p, s) for s in skip)]
    if packages:
        paths += [p for p in git("ls-files", "-z", "--", *excluded_paths()).split("\0") if p.endswith(".meta")]
    guids = set()
    for path in paths:
        g = meta_guid(git("show", f"HEAD:{path}"))
        if g:
            guids.add(g)
    return guids


def step_addressables(root):
    guids = unpublished_guids()
    groups = os.path.join(root, "Assets", "AddressableAssetsData", "AssetGroups")
    total = 0
    for f in sorted(os.listdir(groups)):
        if not f.endswith(".asset"):
            continue
        path = os.path.join(groups, f)
        text = open(path, encoding="utf-8", errors="surrogateescape", newline="").read()
        # Each entry starts with "  - m_GUID: <guid>" and runs until the next entry or the next top-level key.
        entry = re.compile(r"(?m)^  - m_GUID: ([0-9a-f]{32})\r?\n(?:    .*\r?\n)*")
        removed = [m.group(1) for m in entry.finditer(text) if m.group(1) in guids]
        if removed:
            text = entry.sub(lambda m: "" if m.group(1) in guids else m.group(0), text)
            MODIFIED.add(os.path.abspath(path))
            open(path, "w", encoding="utf-8", errors="surrogateescape", newline="").write(text)
            total += len(removed)
            print(f"addressables: {f}: removed {len(removed)} entries")
    print(f"addressables: removed {total} entries in total")


TEXT_ASSET_EXTS = (".mat", ".prefab", ".unity", ".asset", ".controller", ".anim", ".overrideController", ".shadergraph",
                   ".shadersubgraph", ".vfx", ".playable", ".mixer", ".spriteatlas", ".terrainlayer", ".lighting", ".preset")


def step_textures(root):
    """Point our assets at the open replacement textures (see generate_replacement_textures.py)."""
    import json
    mapping = json.load(open(os.path.join(root, "OpenSource", "texture-replacements.json"), encoding="utf-8"))
    pattern = re.compile(r"guid: (" + "|".join(mapping) + r")\b")
    excluded = [os.path.join(root, p) for p in excluded_paths()]
    files = changed = 0
    for dirpath, dirs, names in os.walk(os.path.join(root, "Assets")):
        if any(dirpath == e or dirpath.startswith(e + os.sep) for e in excluded):
            dirs[:] = []
            continue
        for f in names:
            if not f.endswith(TEXT_ASSET_EXTS):
                continue
            path = os.path.join(dirpath, f)
            text = open(path, encoding="utf-8", errors="surrogateescape", newline="").read()
            new, n = pattern.subn(lambda m: "guid: " + mapping[m.group(1)]["guid"], text)
            if n:
                MODIFIED.add(os.path.abspath(path))
                open(path, "w", encoding="utf-8", errors="surrogateescape", newline="").write(new)
                files += 1
                changed += n
    print(f"textures: {changed} references in {files} files now use open replacements")


# Fonts left out of the public repository (publish-allowlist.txt) because their licences do not allow
# redistribution -> the open font asset that replaces them. Keys and values are (guid, fileID) of a
# TextMesh Pro font asset (11400000) or of the material / atlas embedded in it.
LEXEND_REGULAR = "bf61a2ba3dbc24be09d89c2338d98a68"
LEXEND_REGULAR_SHADOW = "3c18b65f2e9104499a266b1896f8eac1"
LEXEND_BOLD = "753bd2e9274ba5b4db5f671d55695c83"
FONT_REPLACEMENTS = {
    # Brandon Grotesque (the TextMesh Pro default font)
    ("666de534bcf7e4fe78e9de49824efd59", "11400000"): (LEXEND_REGULAR, "11400000"),
    ("666de534bcf7e4fe78e9de49824efd59", "-8586889359213063871"): (LEXEND_REGULAR, "-9144662852854913053"),
    ("c590aba2ba5517b4cb7894129770ef17", "11400000"): (LEXEND_REGULAR_SHADOW, "11400000"),
    ("c590aba2ba5517b4cb7894129770ef17", "-8586889359213063871"): (LEXEND_REGULAR_SHADOW, "4866704283664327212"),
    # SF Pro Display
    ("c2f54609a02c94c8d82d4e9d15359ab9", "11400000"): (LEXEND_REGULAR, "11400000"),
    ("4a9450c54c6c84d29b63e73a80b341e7", "11400000"): (LEXEND_REGULAR, "11400000"),
    ("ec9b6b98c6a6f41928c326fdfcca1f6e", "11400000"): (LEXEND_BOLD, "11400000"),
    ("ec9b6b98c6a6f41928c326fdfcca1f6e", "5645305716222982236"): (LEXEND_BOLD, "-8882206201589471709"),
}
# Materials made for a replaced font's atlas: atlas properties of the replacement.
FONT_MATERIAL_PROPERTIES = {
    "Assets/_Project/StaticAssets/Materials/UI/SF-Pro-Display-Bold SDF-Underlay.mat":
        {"_GradientScale": "9", "_TextureWidth": "1024", "_TextureHeight": "1024"},
}
FONT_REF = re.compile(r"fileID: (-?\d+),(\s+)guid: (" + "|".join({g for g, _ in FONT_REPLACEMENTS}) + r")\b")


def remap_fonts(text, rel=None):
    """Return text with references to replaced fonts pointed at their replacements, and the count."""
    def sub(m):
        new = FONT_REPLACEMENTS.get((m.group(3), m.group(1)))
        if new is None:
            raise ValueError(f"unmapped reference to a replaced font: fileID {m.group(1)} guid {m.group(3)} in {rel}")
        return f"fileID: {new[1]},{m.group(2)}guid: {new[0]}"
    text, n = FONT_REF.subn(sub, text)
    for name, value in FONT_MATERIAL_PROPERTIES.get(rel, {}).items():
        text = re.sub(rf"(?m)^(\s*- {name}: ).*$", lambda m: m.group(1) + value, text)
    return text, n


def step_fonts(root):
    files = changed = 0
    for top in ("Assets", "ProjectSettings"):
        for dirpath, _, names in os.walk(os.path.join(root, top)):
            for f in names:
                if not f.endswith(TEXT_ASSET_EXTS):
                    continue
                path = os.path.join(dirpath, f)
                rel = os.path.relpath(path, root).replace(os.sep, "/")
                text = open(path, encoding="utf-8", errors="surrogateescape", newline="").read()
                new, n = remap_fonts(text, rel)
                if new != text:
                    MODIFIED.add(os.path.abspath(path))
                    open(path, "w", encoding="utf-8", errors="surrogateescape", newline="").write(new)
                    files += 1
                    changed += n
    print(f"fonts: {changed} references in {files} files now use open fonts")


# Prefabs that nest a model from an excluded package: the nested model instance is replaced by a simple
# hierarchy of Unity primitives (same GameObject/Transform IDs, so components and references stay valid).
PLACEHOLDER_MATERIAL = "Assets/_Project/StaticAssets/Materials/NPCs/PracticeDummyPlaceholder.mat"
BUILTIN_MESH = {"cube": 10202, "cylinder": 10206, "sphere": 10207, "capsule": 10208}
PLACEHOLDERS = {
    # MOBA Heroes practice dummy model -> post, body, arms and head (about 11 units tall, like the original).
    "Assets/_Project/StaticAssets/_AddressedAssets/Prefabs/NPCs/PracticeDummy.prefab": {
        "source_guid": "12d73897040e99b438b94dbece8ba836",
        "parts": [  # name, mesh, position, scale
            ("Post", "cylinder", (0, 3.5, 0), (0.5, 3.5, 0.5)),
            ("Base", "cylinder", (0, 0.15, 0), (2.4, 0.15, 2.4)),
            ("Body", "capsule", (0, 6.8, 0), (2.4, 2.4, 1.6)),
            ("Arms", "cube", (0, 7.3, 0), (6.0, 0.5, 0.5)),
            ("Head", "sphere", (0, 10.0, 0), (2.0, 2.0, 2.0)),
        ],
    },
}


def _file_id(seed):
    import hashlib
    return int(hashlib.md5(seed.encode()).hexdigest()[:15], 16)


def step_placeholders(root):
    mat_guid = meta_guid(open(os.path.join(root, PLACEHOLDER_MATERIAL + ".meta"), encoding="utf-8").read())
    for rel, spec in PLACEHOLDERS.items():
        path = os.path.join(root, rel)
        text = open(path, encoding="utf-8", newline="").read()
        docs = re.split(r"\n(?=--- !u!)", text)
        header = lambda d: re.match(r"--- !u!(\d+) &(-?\d+)", d)
        inst = next(d for d in docs if header(d) and header(d).group(1) == "1001"
                    and re.search(r"m_SourcePrefab: \{fileID: 100100000, guid: " + spec["source_guid"], d))
        inst_id = header(inst).group(2)
        parent = re.search(r"m_TransformParent: \{fileID: (-?\d+)\}", inst).group(1)
        name_m = re.search(r"propertyPath: m_Name\n\s+value: (.*)", inst)
        name = name_m.group(1).strip() if name_m else "Placeholder"
        added = re.findall(r"addedObject: \{fileID: (-?\d+)\}", inst)
        if "m_AddedGameObjects: []" not in inst:
            sys.exit(f"placeholders: {rel}: nested model has added GameObjects; not supported")
        stripped = [d for d in docs if header(d) and f"m_PrefabInstance: {{fileID: {inst_id}}}" in d and " stripped" in d.split("\n", 1)[0]]
        go_id = next(header(d).group(2) for d in stripped if header(d).group(1) == "1")
        tr_id = next(header(d).group(2) for d in stripped if header(d).group(1) == "4")
        if len(stripped) != 2:
            sys.exit(f"placeholders: {rel}: other objects reference the nested model; not supported")

        def gameobject(gid, comps, gname):
            return (f"--- !u!1 &{gid}\nGameObject:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {{fileID: 0}}\n"
                    f"  m_PrefabInstance: {{fileID: 0}}\n  m_PrefabAsset: {{fileID: 0}}\n  serializedVersion: 6\n  m_Component:\n"
                    + "".join(f"  - component: {{fileID: {c}}}\n" for c in comps)
                    + f"  m_Layer: 0\n  m_Name: {gname}\n  m_TagString: Untagged\n  m_Icon: {{fileID: 0}}\n  m_NavMeshLayer: 0\n"
                    f"  m_StaticEditorFlags: 0\n  m_IsActive: 1")

        def transform(tid, gid, father, pos, scale, children):
            return (f"--- !u!4 &{tid}\nTransform:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {{fileID: 0}}\n"
                    f"  m_PrefabInstance: {{fileID: 0}}\n  m_PrefabAsset: {{fileID: 0}}\n  m_GameObject: {{fileID: {gid}}}\n"
                    f"  serializedVersion: 2\n  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}\n"
                    f"  m_LocalPosition: {{x: {pos[0]}, y: {pos[1]}, z: {pos[2]}}}\n  m_LocalScale: {{x: {scale[0]}, y: {scale[1]}, z: {scale[2]}}}\n"
                    f"  m_ConstrainProportionsScale: 0\n  m_Children:" + ("".join(f"\n  - {{fileID: {c}}}" for c in children) if children else " []")
                    + f"\n  m_Father: {{fileID: {father}}}\n  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}")

        new_docs, part_transforms = [], []
        for pname, mesh, pos, scale in spec["parts"]:
            ids = {k: _file_id(f"{rel}:{pname}:{k}") for k in ("go", "tr", "mf", "mr")}
            part_transforms.append(ids["tr"])
            new_docs.append(gameobject(ids["go"], [ids["tr"], ids["mf"], ids["mr"]], pname))
            new_docs.append(transform(ids["tr"], ids["go"], tr_id, pos, scale, []))
            new_docs.append(f"--- !u!33 &{ids['mf']}\nMeshFilter:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {{fileID: 0}}\n"
                            f"  m_PrefabInstance: {{fileID: 0}}\n  m_PrefabAsset: {{fileID: 0}}\n  m_GameObject: {{fileID: {ids['go']}}}\n"
                            f"  m_Mesh: {{fileID: {BUILTIN_MESH[mesh]}, guid: 0000000000000000e000000000000000, type: 0}}")
            new_docs.append(f"--- !u!23 &{ids['mr']}\nMeshRenderer:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {{fileID: 0}}\n"
                            f"  m_PrefabInstance: {{fileID: 0}}\n  m_PrefabAsset: {{fileID: 0}}\n  m_GameObject: {{fileID: {ids['go']}}}\n"
                            f"  m_Enabled: 1\n  m_CastShadows: 1\n  m_ReceiveShadows: 1\n  m_DynamicOccludee: 1\n  m_StaticShadowCaster: 0\n"
                            f"  m_MotionVectors: 1\n  m_LightProbeUsage: 1\n  m_ReflectionProbeUsage: 1\n  m_RayTracingMode: 2\n"
                            f"  m_RayTraceProcedural: 0\n  m_RenderingLayerMask: 1\n  m_RendererPriority: 0\n  m_Materials:\n"
                            f"  - {{fileID: 2100000, guid: {mat_guid}, type: 2}}\n  m_StaticBatchInfo:\n    firstSubMesh: 0\n    subMeshCount: 0\n"
                            f"  m_StaticBatchRoot: {{fileID: 0}}\n  m_ProbeAnchor: {{fileID: 0}}\n  m_LightProbeVolumeOverride: {{fileID: 0}}\n"
                            f"  m_ScaleInLightmap: 1\n  m_ReceiveGI: 1\n  m_PreserveUVs: 0\n  m_IgnoreNormalsForChartDetection: 0\n"
                            f"  m_ImportantGI: 0\n  m_StitchLightmapSeams: 1\n  m_SelectedEditorRenderState: 3\n  m_MinimumChartSize: 4\n"
                            f"  m_AutoUVMaxDistance: 0.5\n  m_AutoUVMaxAngle: 89\n  m_LightmapParameters: {{fileID: 0}}\n"
                            f"  m_SortingLayerID: 0\n  m_SortingLayer: 0\n  m_SortingOrder: 0\n  m_AdditionalVertexStreams: {{fileID: 0}}")
        new_docs = [gameobject(go_id, [tr_id] + added, name + " (placeholder)"),
                    transform(tr_id, go_id, parent, (0, 0, 0), (1, 1, 1), part_transforms)] + new_docs
        drop = {id(inst)} | {id(d) for d in stripped}
        out, inserted = [], False
        for d in docs:
            if id(d) in drop:
                if not inserted:
                    out.extend(new_docs)
                    inserted = True
                continue
            out.append(d)
        result = "\n".join(out)
        if not result.endswith("\n"):
            result += "\n"
        MODIFIED.add(os.path.abspath(path))
        open(path, "w", encoding="utf-8", newline="").write(result)
        print(f"placeholders: {rel}: replaced nested model with {len(spec['parts'])} primitives")


def step_packages(root):
    """Drop embedded packages that are excluded (e.g. Packages/dev.ameye.linework) from packages-lock.json."""
    import json
    names = {p.split("/", 1)[1] for p in excluded_paths() if p.startswith("Packages/")}
    path = os.path.join(root, "Packages", "packages-lock.json")
    lock = json.load(open(path, encoding="utf-8"))
    removed = [n for n in names if lock.get("dependencies", {}).pop(n, None) is not None]
    if removed:
        MODIFIED.add(os.path.abspath(path))
        open(path, "w", encoding="utf-8", newline="").write(json.dumps(lock, indent=2) + "\n")
    print(f"packages: removed {len(removed)} excluded embedded package(s) from packages-lock.json")


# Matched by pattern so the hosts themselves never appear in the published scripts.
INTERNAL_HOSTS = re.compile(r"https://bitcraft-staging\.[a-z0-9]{16,}\.com")
SCRUB_EXTS = (".cs", ".unity", ".prefab", ".asset", ".json")


def scrub_internal(text):
    """Return (text with internal hosts blanked, number of hosts blanked)."""
    return INTERNAL_HOSTS.subn("", text)


def step_scrub(root):
    """Blank internal hosts. Not added to MODIFIED: the restore patch must not bring them back."""
    count = 0
    for dirpath, dirs, names in os.walk(root):
        dirs[:] = [d for d in dirs if d != ".git"]
        for name in names:
            if not name.endswith(SCRUB_EXTS):
                continue
            path = os.path.join(dirpath, name)
            if os.path.getsize(path) > 20 * 1024 * 1024:
                continue
            data = open(path, "rb").read()
            if b"https://bitcraft-staging." not in data:
                continue
            text, n = scrub_internal(data.decode("utf-8", "surrogateescape"))
            if n:
                count += n
                open(path, "wb").write(text.encode("utf-8", "surrogateescape"))
                print(f"scrub: {os.path.relpath(path, root)}: blanked {n} internal host(s)")
    print(f"scrub: blanked {count} internal host(s)")


STEPS = {"defines": step_defines, "overrides": step_overrides, "renderers": step_renderers,
         "materials": step_materials, "textures": step_textures, "placeholders": step_placeholders,
         "fonts": step_fonts, "addressables": step_addressables, "packages": step_packages,
         "scrub": step_scrub}


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--root", default=REPO)
    ap.add_argument("steps", nargs="*", choices=[*STEPS, []] and list(STEPS))
    a = ap.parse_args()
    for name in a.steps or list(STEPS):
        STEPS[name](os.path.abspath(a.root))


if __name__ == "__main__":
    sys.exit(main())
