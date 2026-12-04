# Third-party shims

BitCraft was developed with several paid Unity Asset Store packages. They are not
redistributable, so the public repository ships without them. The folders here let
the project compile and run when a package is absent.

| Shim | Active when | What you lose without the real package |
|------|-------------|-----------------------------------------|
| `FMOD/` | `BITCRAFT_FMOD` is **not** defined | All audio: the stubs report every event as invalid, so the game runs silently. Audio references in assets keep FMOD's serialized layout and are preserved. |
| `OdinInspector/` | `ODIN_INSPECTOR` is **not** defined | Custom inspector layout, buttons and editor-time validation. No runtime effect: the stubs are inert attribute types. |

If you own a package, import it at the version listed in `THIRD-PARTY-NOTICES.md`.
The package defines its own scripting symbol on import, which disables the matching shim.

FMOD for Unity has no scripting define of its own, so the project defines `BITCRAFT_FMOD`
when the integration is installed (Project Settings ▸ Player ▸ Scripting Define Symbols).
