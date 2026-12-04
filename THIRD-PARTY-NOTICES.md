# Third-party notices

BitCraft includes or depends on the third-party software below. Each component is distributed under its
own licence, not under the BitCraft licences (see [NOTICE](./NOTICE)). Where a component ships a licence file, it is kept next to
the component in this repository.

Paid Asset Store packages that BitCraft *uses but does not include* are listed in
[DEVELOP.md](./DEVELOP.md#closed-source-dependencies).

## Included in this repository

| Component | Location | Licence |
|---|---|---|
| Kyub Emoji Search (Kyub Interactive) | `Assets/com.kyub.emojisearch@7a7620d3a7` | MIT (`LICENSE.md`) |
| URP Shader Graph Custom Lighting (Cyanilux) | `Assets/URP_ShaderGraphCustomLighting-main` | MIT (`LICENSE`) |
| Procedural UI Image | `Assets/ProceduralUIImage` | MIT |
| Facepunch.Steamworks | `Assets/Plugins/Facepunch.Steamworks` | MIT |
| Steamworks SDK redistributables (Valve) | `Assets/Plugins/Facepunch.Steamworks/redistributable_bin` | Steamworks SDK Access Agreement |
| AWS SDK for .NET (AWSSDK.Core, AWSSDK.S3) | `Assets/Packages/AWSSDK.*` | Apache 2.0 |
| C5 Generic Collection Library | `Assets/Packages/C5.2.5.3` | MIT |
| SharpZipLib | `Assets/Packages/SharpZipLib.1.4.2` | MIT |
| Nullability | `Assets/Packages/Nullability.2.3.0` | MIT |
| System.Buffers, System.Memory, System.Runtime.CompilerServices.Unsafe, System.Threading.Channels, System.Threading.Tasks.Extensions (.NET Foundation / Microsoft) | `Assets/Packages/`, `Assets/SpacetimeDB/Packages/` | MIT, or the Microsoft .NET Library License included with the package |
| TextMesh Pro resources (Unity Technologies) | `Assets/TextMesh Pro` | Unity Companion License |

### Fonts

| Font | Location | Licence |
|---|---|---|
| Noto Sans, Noto Sans Mono, Noto Sans JP/KR/SC/TC/Thai, Noto Emoji, Noto Color Emoji (Noto Project Authors) | `Assets/_Project/StaticAssets/Resources/Fonts/Noto` | SIL Open Font License 1.1 |
| Lexend (Lexend Project Authors) | `Assets/_Project/StaticAssets/Resources/Fonts/Lexend` | SIL Open Font License 1.1 |
| Illinois Mono (MadSimple) | `Assets/_Project/StaticAssets/Resources/Fonts/Lexend` | SIL Open Font License 1.1 |
| Josefin Sans (Josefin Sans Project Authors) | `Assets/_Project/StaticAssets/Resources/Fonts/JosefinSans`, `WorldMapClient/WorldMapClientCommon/Resources/Fonts` | SIL Open Font License 1.1 |
| Liberation Sans | `Assets/TextMesh Pro/Fonts` | SIL Open Font License 1.1 (`LiberationSans - OFL.txt`) |

## Fetched by Unity's Package Manager (not included)

These are declared in `Packages/manifest.json` and downloaded when the project is opened.

| Package | Source | Licence |
|---|---|---|
| Unity packages (`com.unity.*`) | Unity registry | Unity Companion License / Unity Package Distribution License |
| Motion, Rish, Roots, Sappy Events (Clockwork Labs) | github.com/clockworklabs | See each repository |
| SpacetimeDB C# SDK (Clockwork Labs) | github.com/clockworklabs/com.clockworklabs.spacetimedbsdk | See repository |
| UIEffect (mob-sakai) | github.com/mob-sakai/UIEffect | MIT |
| NuGetForUnity | github.com/GlitchEnzo/NuGetForUnity | MIT |
| DevAccelerationSystem | github.com/FoxsterDev/DevAccelerationSystem | See repository |
| lisandroct Core | github.com/lisandroct/Core | See repository |
| Reorderable List (cfoulston) | github.com/cfoulston/Unity-Reorderable-List | MIT |
| UnityShell | github.com/wlgys8/UnityShell | See repository |
| CsvHelper | package.openupm.com | MS-PL / Apache 2.0 |

## Server and services

The Rust crates used by `BitCraftServer/` are listed in its `Cargo.toml`/`Cargo.lock` files and the
NuGet packages used by the .NET services in their `.csproj` files; they are downloaded at build time.
