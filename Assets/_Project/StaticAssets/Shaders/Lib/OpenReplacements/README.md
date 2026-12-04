# Open replacements for third-party shader sub-graphs

BitCraft's own shader graphs used to call two sub-graphs that ship inside paid packages:

| Sub-graph here | Replaces | Used by |
|---|---|---|
| `Outline Color.shadersubgraph` | Linework (`dev.ameye.linework`) *Outline Color* | Character Cel Shader (+ Double Sided), bitcraft_rock, bitcraft_celshader_update, bitcraft_Material_01_2Sided, Fish |
| `Main Light.shadersubgraph` | Stylized Water For URP *Main Light* | bitcraft_leaf, BiomeAmbience/Particle Shader, Hexite, HexiteMeteor |

They are written from scratch and keep the same inputs and outputs (property GUIDs and slot IDs), so the
graphs behave exactly as before in the private project and still compile when those packages are absent.

- *Outline Color* returns `Outline` while the global `_OUTLINE_COLOR` keyword is enabled (Linework enables
  it when it draws outlines) and `Default` otherwise.
- *Main Light* returns URP's main light direction and colour (`MainLight.hlsl`); `Attenuation` is 0, as
  in the original.
