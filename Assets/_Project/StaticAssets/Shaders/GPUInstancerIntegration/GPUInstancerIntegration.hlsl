// Public-repository version: GPU Instancer is not installed.
// setupGPUI is referenced by the sub-graph's "procedural:setupGPUI" instancing option but only runs in the
// procedural variant, which only GPU Instancer's indirect draws use. Regular GPU instancing is unaffected.
#ifndef BITCRAFT_GPUI_INTEGRATION_INCLUDED
#define BITCRAFT_GPUI_INTEGRATION_INCLUDED
void setupGPUI() { }

void BitCraftGPUInstancerSetup_float(float3 Input, out float3 Output) { Output = Input; }
void BitCraftGPUInstancerSetup_half(half3 Input, out half3 Output) { Output = Input; }
#endif
