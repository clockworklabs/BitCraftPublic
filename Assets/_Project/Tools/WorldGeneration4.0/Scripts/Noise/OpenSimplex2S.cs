//
// Noise Shader Library for Unity - https://github.com/keijiro/NoiseShader
//

//
// The original shader was created by KdotJPG and released into the public
// domain (Unlicense). Refer to the following GitHub repository for the details
// of the original work.
//
// https://github.com/KdotJPG/New-Simplex-Style-Gradient-Noise
//

using UnityEngine;
using Unity.Mathematics;
using static Unity.Mathematics.math;

namespace Noise
{
    public static class OpenSimplex2S
    {
        ////////////////// K.jpg's Smooth Re-oriented 8-Point BCC Noise //////////////////
        //////////////////// Output: float4(dF/dx, dF/dy, dF/dz, value) ////////////////////

        static float4 bcc8_mod(float4 x, float4 y)
        {
            return x - y * floor(x / y);
        }

        // Borrowed from Stefan Gustavson's noise code
        static float4 bcc8_permute(float4 t)
        {
            return t * (t * 34.0f + 133.0f);
        }

        // Gradient set is a normalized expanded rhombic dodecahedron
        static float3 bcc8_grad(float hash)
        {
            // Random vertex of a cube, +/- 1 each
            float3 cube = frac(floor(hash / float3(1, 2, 4)) * 0.5f) * 4f - 1f;

            // Random edge of the three edges connected to that vertex
            // Also a cuboctahedral vertex
            // And corresponds to the face of its dual, the rhombic dodecahedron
            float3 cuboct = cube;
            cuboct *= (float3)(int3(0, 1, 2) != (int)(hash / 16));

            // In a funky way, pick one of the four points on the rhombic face
            float type = frac(floor(hash / 8f) * 0.5f) * 2f;
            float3 rhomb = (1.0f - type) * cube + type * (cuboct + cross(cube, cuboct));

            // Expand it so that the new edges are the same length
            // as the existing ones
            float3 grad = cuboct * 1.22474487139f + rhomb;

            // To make all gradients the same length, we only need to shorten the
            // second type of vector. We also put in the whole noise scale constant.
            // The compiler should reduce it into the existing floats. I think.
            grad *= (1.0f - 0.042942436724648037f * type) * 3.5946317686139184f;

            return grad;
        }

        static float Bcc8NoiseBaseNoGrad(float3 X)
        {
            float3 b = floor(X);
            float4 i4 = float4(X - b, 2.5f);

            // Pick between each pair of oppposite corners in the cube.
            float3 v1 = b + floor(dot(i4, .25f));
            float3 v2 = b + float3(1, 0, 0) + float3(-1, 1, 1) * floor(dot(i4, float4(-.25f, .25f, .25f, .35f)));
            float3 v3 = b + float3(0, 1, 0) + float3(1, -1, 1) * floor(dot(i4, float4(.25f, -.25f, .25f, .35f)));
            float3 v4 = b + float3(0, 0, 1) + float3(1, 1, -1) * floor(dot(i4, float4(.25f, .25f, -.25f, .35f)));

            // Gradient hashes for the four vertices in this half-lattice.
            float4 hashes = bcc8_permute(bcc8_mod(float4(v1.x, v2.x, v3.x, v4.x), 289.0f));
            hashes = bcc8_permute(bcc8_mod(hashes + float4(v1.y, v2.y, v3.y, v4.y), 289.0f));
            hashes = bcc8_mod(bcc8_permute(bcc8_mod(hashes + float4(v1.z, v2.z, v3.z, v4.z), 289.0f)), 48.0f);

            // Gradient extrapolations & kernel function
            float3 d1 = X - v1;
            float3 d2 = X - v2;
            float3 d3 = X - v3;
            float3 d4 = X - v4;
            float4 a = max(0.75f - float4(dot(d1, d1), dot(d2, d2), dot(d3, d3), dot(d4, d4)), 0.0f);
            float4 aa = a * a;
            float4 aaaa = aa * aa;
            float3 g1 = bcc8_grad(hashes.x);
            float3 g2 = bcc8_grad(hashes.y);
            float3 g3 = bcc8_grad(hashes.z);
            float3 g4 = bcc8_grad(hashes.w);
            float4 extrapolations = float4(dot(d1, g1), dot(d2, g2), dot(d3, g3), dot(d4, g4));

            return dot(aaaa, extrapolations);
        }

        static public float Get(Vector3 position) => Get(position.x, position.y, position.z);

        static public float Get(float x, float y, float z)
        {
            var X = float3(x, y, z);
            X = dot(X, 2.0f / 3.0f) - X;

            float result = Bcc8NoiseBaseNoGrad(X) + Bcc8NoiseBaseNoGrad(X + 144.5f);

            return result;
        }

        static public float Get01(Vector3 position) => Get01(position.x, position.y, position.z);
        static public float Get01(float x, float y, float z) => (Get(x, y, z) + 1) / 2;

        static public float ModOctave(Vector3 position, float scale, float power, int octaves, float lacunarity,
            float powerity)
        {
            float frequency = 1;
            float height = 1;

            for (int i = 0; i < octaves; i++)
            {
                Vector3 sample = position * scale * frequency + Vector3.one * 100000 * i;

                float noise = Get01(sample);
                float value = pow(noise, power);

                height *= value;

                power *= powerity;
                frequency *= lacunarity;
            }

            return height;
        }
    }
}