# Vendor patches

BitCraft modifies a few paid Asset Store packages (shader tweaks for fog, floating origin, outlines,
GPU instancing, etc.). Those packages cannot be redistributed, so our changes are kept here as patches
against the exact version we imported.

## Using them

1. Import each package you own from the Asset Store into its usual folder (see `manifest.json` for the
   folder and vendor of each).
2. In Unity: **Tools ▸ Vendor Patches ▸ Apply All**. Line endings of the patched files are normalised
   to LF first. Derivatives (our modified copies of a vendor file, e.g. a GPU-instanced shader variant)
   are created from their source file and then patched; their `.meta` files (kept under `Meta/`) are restored so
   GUID references to them stay valid.
3. **Tools ▸ Vendor Patches ▸ Verify** reports, per package: not installed / applied / not applied /
   drift (a different package version, or local edits).

Requires `git` on the PATH (patches are applied with `git apply`; the project does not need to be a git
repository).

## Packages

| Patch | Package | Files | Notes |
|-------|---------|-------|-------|
| AmplifyImpostors | Amplify Impostors | 3 shader files | Fog on impostors |
| AtmosphericHeightFog | BOXOPHOBIC Atmospheric Height Fog | HeightFogGlobal.cs + 2 shaders | |
| FlatKit | Flat Kit | 5 shader files + `StylizedSurface_GPUI.shader` derivative | Spec maps, outlines, GPU Instancer variant |
| OrdossFX | Selection Bases FX | 1 shader + `SelectionBases_Unlit_DistanceCulled.shader` derivative | |
| StylizedWater2 | Stylized Water 2 | 9 shader/editor files | Floating origin, fog, waterfalls |
| GPUInstancer | GPU Instancer | runtime handler + 2 generated shaders | Generated shaders: patch after GPU Instancer regenerates them |
| StaggartStylizedGrass | Stylized Grass Shader 1.3.2 | 5 shader files | See caveat in manifest.json |

FMOD for Unity is not patched; see `documentedOnly` in manifest.json.

## Maintaining

After changing a vendor file, add it to `manifest.json` if needed and run
`python3 OpenSource/VendorPatches/generate_patches.py` from the repository root. Baselines are the git
commits that imported each package version.
