# OpenSource: how BitCraft is published

The private repository keeps the paid third-party packages. The public repository (BitCraftPublic) is
generated from it by `publish.py`: same code and content, packages removed, a few files adjusted so the
project still builds and runs without them. Everything that decides what gets published lives here.

## Publishing

The **Open source BitCraft** workflow (`.github/workflows/open-source.yaml`) runs on a `release/<date>`
branch. Always run it with target **dry-run** first (pushes to the private mirror), check the mirror,
then run it with target **public**. The first publish is split into several commits because GitHub rejects
pushes over 2 GB; later releases are one squashed commit.

Locally, the same thing without pushing (a dry run you can open in Unity):

```sh
python3 OpenSource/publish.py publish/BitCraft-public      # publish/ is git-ignored
```

On slow file systems, stage in steps: `--stage-only --resume --budget 120` (repeat until it reports
complete), then `--finish`.

## Files

| File | Purpose |
|---|---|
| `publish-allowlist.txt` | Top-level folders/files that are published, and exceptions (`!glob`) |
| `publish-exclude.txt` | Paid packages that are never published. **Single source of truth** for the scripts below |
| `publish.py` | Builds the public tree: stage from git objects, front matter, transform, restore patch, guard |
| `publish_transform.py` | Adjusts the staged tree to work without the packages (defines, renderer features, fallback shaders, texture replacements, placeholder models, replaced fonts, Addressables, packages-lock) |
| `public-assets-entries.txt` | Top-level `Assets/` entries allowed in the public tree (the guard fails on anything else) |
| `PublicRoot/` | README, DEVELOP, LICENSE, NOTICE, BITCRAFT-COMMUNITY-LICENSE, CONTRIBUTING, SECURITY, THIRD-PARTY-NOTICES, copied to the public root |
| `PublishOverrides/` | Files that replace their private version in the public tree (e.g. the GPU Instancer include) |
| `restore_vendor_references.py` | In the public repo: undoes the transform for people who own the packages |
| `VendorPatches/` | Our modifications to vendor files, as patches (Unity: Tools > Vendor Patches) |
| `VendorReferences.md`, `find_vendor_references.py` | Every vendor asset our files reference, and how the public build handles it |
| `generate_replacement_textures.py`, `texture-replacements.json` | Open stand-ins for vendor textures |
| `commit_in_batches.py` | Commits/pushes the public tree in batches under GitHub's push limit |
| `vendor_free_compile_tree.py` | Used by `./compilation-check.sh --without-vendors` |
| `DeletedAssets.md` | Review log of the unused-asset cleanup (not published) |

## When something changes

- **New Asset Store package**: import it under `Assets/<Vendor>/` (not inside `_Project`), add the folder to
  `publish-exclude.txt`, guard any code that uses it with a `BITCRAFT_<NAME>` define (add the define to
  `VENDOR_DEFINES` in `publish_transform.py`), and run `./compilation-check.sh --without-vendors`. If our
  assets use its shaders or textures, add fallbacks (`SHADER_FALLBACKS`, `generate_replacement_textures.py`).
  The publish guard fails until the new folder is either excluded or listed in `public-assets-entries.txt`.
- **Changed a vendor file**: regenerate the patches (`VendorPatches/generate_patches.py`).
- **Before a release**: `./compilation-check.sh --without-vendors`, then `python3 OpenSource/find_vendor_references.py`
  and compare with `VendorReferences.md` for new references to vendor assets.
