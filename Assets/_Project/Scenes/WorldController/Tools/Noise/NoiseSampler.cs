using System.Collections.Generic;
using UnityEngine;

namespace BitCraft
{
    public static class NoiseSampler
    {
        // ====== PUBLIC ENTRY POINT ======
        public static float SampleNoise(float xWorld, float zWorld, NoiseSettings s)
        {
            // Map world -> scaled domain once
            var nx = (xWorld * s.NoiseScale) + s.NoiseOffset.x;
            var nz = (zWorld * s.NoiseScale) + s.NoiseOffset.y;

            switch (s.NoiseFunction)
            {
                case NoiseFunctionTypeCode.Perlin: return Mathf.Clamp01(Mathf.PerlinNoise(nx, nz));
                case NoiseFunctionTypeCode.FBM: return FBMNoise(xWorld, zWorld, s);
                case NoiseFunctionTypeCode.Simplex: return To01(Simplex2D(nx, nz, s.Seed));
                case NoiseFunctionTypeCode.Value: return Mathf.Clamp01(ValueNoise2D(nx, nz, s.Seed));
                case NoiseFunctionTypeCode.Worley:
                    {
                        var d = Worley2D(nx, nz, s.WorleyMetric, s.WorleyJitter, s.Seed);
                        var v = Mathf.Clamp01(d);
                        return s.WorleyInvert ? 1f - v : v;
                    }
                case NoiseFunctionTypeCode.RidgedFBM: return RidgedFBMNoise(xWorld, zWorld, s);
                case NoiseFunctionTypeCode.TurbulenceFBM: return TurbulenceFBMNoise(xWorld, zWorld, s);
                case NoiseFunctionTypeCode.DomainWarpedSimplex: return DomainWarpedSimplex(xWorld, zWorld, s);
                case NoiseFunctionTypeCode.WorleyF2MinusF1:
                    {
                        var v = WorleyF2MinusF1(nx, nz, s.WorleyMetric, s.WorleyJitter, s.Seed);
                        v = Mathf.Clamp01(v);
                        return s.WorleyEdgesInvert ? 1f - v : v;
                    }
                case NoiseFunctionTypeCode.White: return WhiteHash2D(nx, nz, s.Seed);
                case NoiseFunctionTypeCode.Checker: return Checker2D(nx, nz, s);
                case NoiseFunctionTypeCode.Sinusoidal: return SinPattern(nx, nz, s);
                case NoiseFunctionTypeCode.CurlMagnitude: return CurlMag2D(nx, nz, s);
                case NoiseFunctionTypeCode.AnisoFBM: return AnisoFBM(nx, nz, s);
                case NoiseFunctionTypeCode.NaturalPlacement:
                    return NaturalPlacementNoise(xWorld, zWorld, s);
                default: return 0f;
            }
        }

        // ====== HELPERS ======

        static float FBMNoise(float x, float z, NoiseSettings s)
        {
            var nx = (x * s.NoiseScale) + s.NoiseOffset.x;
            var nz = (z * s.NoiseScale) + s.NoiseOffset.y;

            var amp = 1f;
            var freq = 1f;
            var sum = 0f;
            var norm = 0f;

            for (var i = 0; i < s.NoiseOctaves; i++)
            {
                sum += To01(Simplex2D(nx * freq, nz * freq, s.Seed + i * 31)) * amp;
                norm += amp;
                amp *= s.NoisePersistence;
                freq *= s.NoiseLacunarity;
            }

            return sum / Mathf.Max(1e-5f, norm);
        }

        static float RidgedFBMNoise(float x, float z, NoiseSettings s)
        {
            var nx = (x * s.NoiseScale) + s.NoiseOffset.x;
            var nz = (z * s.NoiseScale) + s.NoiseOffset.y;

            var amp = 0.5f;
            var freq = 1f;
            var sum = 0f;
            var norm = 0f;

            for (var i = 0; i < s.NoiseOctaves; i++)
            {
                var v = Simplex2D(nx * freq, nz * freq, s.Seed + i * 101); // [-1,1]
                var r = 1f - Mathf.Abs(v); // [0,1]
                r = Mathf.Pow(r, Mathf.Lerp(2f, 6f, s.RidgeSharpness));
                sum += r * amp;
                norm += amp;
                amp *= s.NoisePersistence;
                freq *= s.NoiseLacunarity;
            }

            return Mathf.Clamp01(sum / Mathf.Max(1e-5f, norm));
        }

        static float TurbulenceFBMNoise(float x, float z, NoiseSettings s)
        {
            var nx = (x * s.NoiseScale) + s.NoiseOffset.x;
            var nz = (z * s.NoiseScale) + s.NoiseOffset.y;

            var amp = 0.5f;
            var freq = 1f;
            var sum = 0f;
            var norm = 0f;

            for (var i = 0; i < s.NoiseOctaves; i++)
            {
                var v = Mathf.Abs(Simplex2D(nx * freq, nz * freq, s.Seed + i * 67)); // [0,1]
                sum += v * amp;
                norm += amp;
                amp *= s.NoisePersistence;
                freq *= s.NoiseLacunarity;
            }

            return Mathf.Clamp01(sum / Mathf.Max(1e-5f, norm));
        }

        static float DomainWarpedSimplex(float x, float z, NoiseSettings s)
        {
            var nx = (x * s.NoiseScale) + s.NoiseOffset.x;
            var nz = (z * s.NoiseScale) + s.NoiseOffset.y;

            var qx = 0f;
            var qz = 0f;
            var amp = 1f;
            var freq = 1f;
            for (var i = 0; i < Mathf.Max(1, s.WarpOctaves); i++)
            {
                qx += Simplex2D(nx * freq + 19.19f, nz * freq + 7.23f, s.Seed + 200 + i) * amp;
                qz += Simplex2D(nx * freq - 11.07f, nz * freq - 3.31f, s.Seed + 400 + i) * amp;
                amp *= 0.5f;
                freq *= 2.0f;
            }

            var ax = nx + qx * s.WarpStrength;
            var az = nz + qz * s.WarpStrength;
            ax += Simplex2D(ax + 5.2f, az + 1.3f, s.Seed + 911) * s.WarpStrength2;
            az += Simplex2D(ax - 9.7f, az - 2.1f, s.Seed + 977) * s.WarpStrength2;

            return To01(Simplex2D(ax, az, s.Seed + 1337));
        }

        static float Worley2D(float x, float y, WorleyDistance metric, float jitter, int seed)
        {
            var xi = Mathf.FloorToInt(x);
            var yi = Mathf.FloorToInt(y);

            var best = float.MaxValue;

            for (var j = -1; j <= 1; j++)
                for (var i = -1; i <= 1; i++)
                {
                    var cx = xi + i;
                    var cy = yi + j;

                    var rnd = Hash2(cx, cy, seed);
                    var fx = cx + (rnd.x * jitter);
                    var fy = cy + (rnd.y * jitter);

                    var dx = fx - x;
                    var dy = fy - y;

                    var d = metric switch
                    {
                        WorleyDistance.Manhattan => Mathf.Abs(dx) + Mathf.Abs(dy),
                        WorleyDistance.Chebyshev => Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)),
                        _ => Mathf.Sqrt(dx * dx + dy * dy)
                    };

                    if (d < best) best = d;
                }

            return best / 1.25f; // soft normalize
        }

        static float WorleyF2MinusF1(float x, float y, WorleyDistance metric, float jitter, int seed)
        {
            var xi = Mathf.FloorToInt(x);
            var yi = Mathf.FloorToInt(y);
            var f1 = float.MaxValue;
            var f2 = float.MaxValue;

            for (var j = -1; j <= 1; j++)
                for (var i = -1; i <= 1; i++)
                {
                    var cx = xi + i;
                    var cy = yi + j;

                    var rnd = Hash2(cx, cy, seed);
                    var fx = cx + (rnd.x * jitter);
                    var fy = cy + (rnd.y * jitter);

                    var dx = fx - x;
                    var dy = fy - y;

                    var d = metric switch
                    {
                        WorleyDistance.Manhattan => Mathf.Abs(dx) + Mathf.Abs(dy),
                        WorleyDistance.Chebyshev => Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)),
                        _ => Mathf.Sqrt(dx * dx + dy * dy)
                    };

                    if (d < f1)
                    {
                        f2 = f1;
                        f1 = d;
                    }
                    else if (d < f2) { f2 = d; }
                }

            return Mathf.Clamp01((f2 - f1) / 1.25f);
        }

        static float WhiteHash2D(float x, float y, int seed)
        {
            var xi = Mathf.FloorToInt(x);
            var yi = Mathf.FloorToInt(y);
            return Hash2(xi, yi, seed).x; // [0,1)
        }

        static float Checker2D(float x, float y, NoiseSettings s)
        {
            var cell = Mathf.Max(1e-5f, s.CheckerCellSize);
            var xi = Mathf.FloorToInt(x / cell);
            var yi = Mathf.FloorToInt(y / cell);
            var on = ((xi + yi) & 1) == 0;
            return on ? s.CheckerOnValue : s.CheckerOffValue;
        }

        static float SinPattern(float x, float y, NoiseSettings s)
        {
            var dir = s.StripeDir.sqrMagnitude < 1e-6f ? new Vector2(1, 0) : s.StripeDir.normalized;
            var p = x * dir.x + y * dir.y;
            var s0 = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * (p * s.StripeFrequency));
            if (s.StripeNoiseMix > 0f)
            {
                var n = To01(Simplex2D(x + 12.34f, y - 56.78f, s.Seed + 55));
                s0 = Mathf.Lerp(s0, n, s.StripeNoiseMix);
            }

            return Mathf.Clamp01(s0);
        }

        static float CurlMag2D(float x, float y, NoiseSettings s)
        {
            Vector2 V(float u, float v) => new Vector2(
                Simplex2D(u + 31.4f, v + 17.0f, s.Seed + 777),
                Simplex2D(u - 23.7f, v - 11.9f, s.Seed + 888)
            );

            var e = Mathf.Max(1e-4f, s.CurlEpsilon);
            var v_y1 = V(x, y + e);
            var v_y0 = V(x, y - e);
            var v_x1 = V(x + e, y);
            var v_x0 = V(x - e, y);

            var dVdx = (v_x1 - v_x0) * (0.5f / e);
            var dVdy = (v_y1 - v_y0) * (0.5f / e);

            var curlZ = dVdx.y - dVdy.x;
            return Mathf.Clamp01(Mathf.Abs(curlZ) * 0.6f);
        }

        static float AnisoFBM(float x, float y, NoiseSettings s)
        {
            var theta = s.AnisoAngleDeg * Mathf.Deg2Rad;
            var dir = new Vector2(Mathf.Cos(theta), Mathf.Sin(theta));

            var sum = 0f;
            var norm = 0f;
            var amp = 0.5f;
            var freq = s.AnisoFrequency;

            for (var i = 0; i < Mathf.Max(1, s.AnisoOctaves); i++)
            {
                var u = x * freq * dir.x + y * freq * dir.y;
                var o = 0.15f * i;
                var v = To01(Simplex2D(u + o, (x + y) * 0.05f + o, s.Seed + 600 + i));
                sum += v * amp;
                norm += amp;
                amp *= s.NoisePersistence;
                freq *= s.NoiseLacunarity;
            }

            return Mathf.Clamp01(sum / Mathf.Max(1e-5f, norm));
        }

        // ====== PRIMS ======

        static float ValueNoise2D(float x, float y, int seed)
        {
            var xi = Mathf.FloorToInt(x);
            var yi = Mathf.FloorToInt(y);
            var xf = x - xi;
            var yf = y - yi;

            float H(int ix, int iy)
            {
                // 2D integer hash -> [0,1)
                var n = (ix * 374761393) ^ (iy * 668265263) ^ seed;
                n = (n ^ (n >> 13)) * 1274126177;
                n ^= (n >> 16);
                return (n & 0x7FFFFFFF) / 2147483648f;
            }

            static float Smooth(float t) => t * t * (3f - 2f * t);

            var v00 = H(xi, yi);
            var v10 = H(xi + 1, yi);
            var v01 = H(xi, yi + 1);
            var v11 = H(xi + 1, yi + 1);

            var u = Smooth(xf);
            var v = Smooth(yf);

            var i1 = Mathf.Lerp(v00, v10, u);
            var i2 = Mathf.Lerp(v01, v11, u);
            return Mathf.Lerp(i1, i2, v);
        }

        // Simplex 2D (seeded): returns ~[-1,1]
        static readonly Dictionary<int, int[]> _permCache = new();

        static int[] GetPerm(int seed)
        {
            if (_permCache.TryGetValue(seed, out var perm)) return perm;

            var p = new int[256];
            for (var i = 0; i < 256; i++) p[i] = i;

            var rng = new System.Random(seed);
            for (var i = 255; i > 0; i--)
            {
                var j = rng.Next(i + 1);
                (p[i], p[j]) = (p[j], p[i]);
            }

            perm = new int[512];
            for (var i = 0; i < 512; i++) perm[i] = p[i & 255];

            _permCache[seed] = perm;
            return perm;
        }

        static float Simplex2D(float xin, float yin, int seed)
        {
            var F2 = 0.5f * (Mathf.Sqrt(3f) - 1f);
            var G2 = (3f - Mathf.Sqrt(3f)) / 6f;

            var s = (xin + yin) * F2;
            var i = Mathf.FloorToInt(xin + s);
            var j = Mathf.FloorToInt(yin + s);
            var t = (i + j) * G2;
            var X0 = i - t;
            var Y0 = j - t;
            var x0 = xin - X0;
            var y0 = yin - Y0;

            int i1, j1;
            if (x0 > y0)
            {
                i1 = 1;
                j1 = 0;
            }
            else
            {
                i1 = 0;
                j1 = 1;
            }

            var x1 = x0 - i1 + G2;
            var y1 = y0 - j1 + G2;
            var x2 = x0 - 1f + 2f * G2;
            var y2 = y0 - 1f + 2f * G2;

            var perm = GetPerm(seed);
            var ii = i & 255;
            var jj = j & 255;

            static Vector2 Grad(int h)
            {
                switch (h & 7)
                {
                    case 0: return new Vector2(1, 1);
                    case 1: return new Vector2(-1, 1);
                    case 2: return new Vector2(1, -1);
                    case 3: return new Vector2(-1, -1);
                    case 4: return new Vector2(1, 0);
                    case 5: return new Vector2(-1, 0);
                    case 6: return new Vector2(0, 1);
                    default: return new Vector2(0, -1);
                }
            }

            var h0 = perm[(ii + perm[jj]) & 511];
            var h1 = perm[(ii + i1 + perm[(jj + j1) & 511]) & 511];
            var h2 = perm[(ii + 1 + perm[(jj + 1) & 511]) & 511];

            float n0, n1, n2;

            var t0 = 0.5f - x0 * x0 - y0 * y0;
            if (t0 < 0) n0 = 0f;
            else
            {
                t0 *= t0;
                n0 = t0 * t0 * Vector2.Dot(Grad(h0), new Vector2(x0, y0));
            }

            var t1 = 0.5f - x1 * x1 - y1 * y1;
            if (t1 < 0) n1 = 0f;
            else
            {
                t1 *= t1;
                n1 = t1 * t1 * Vector2.Dot(Grad(h1), new Vector2(x1, y1));
            }

            var t2 = 0.5f - x2 * x2 - y2 * y2;
            if (t2 < 0) n2 = 0f;
            else
            {
                t2 *= t2;
                n2 = t2 * t2 * Vector2.Dot(Grad(h2), new Vector2(x2, y2));
            }

            return 70f * (n0 + n1 + n2);
        }

        static Vector2 Hash2(int x, int y, int seed)
        {
            var n = x * 374761393 + y * 668265263 + seed * 1442695049;
            n = (n ^ (n >> 13)) * 1274126177;
            n ^= (n >> 16);

            var m = y * 374761393 + x * 1442695049 + seed * 374761393;
            m = (m ^ (m >> 13)) * 1274126177;
            m ^= (m >> 16);

            var fx = (n & 0x7FFFFFFF) / 2147483648f;
            var fy = (m & 0x7FFFFFFF) / 2147483648f;
            return new Vector2(fx, fy);
        }

        static float To01(float v) => Mathf.Clamp01(0.5f * (v + 1f));

        static float NaturalPlacementNoise(float x, float z, NoiseSettings s)
        {
            // Base scaled domain
            var nx = x * s.NoiseScale + s.NoiseOffset.x;
            var nz = z * s.NoiseScale + s.NoiseOffset.y;

            // --- A) Gentle domain warp to de-grid patterns ---
            float W(float u, float v, int so) => Simplex2D(u, v, s.Seed + so); // [-1,1]
            var w1 = W(nx * 0.8f, nz * 0.8f, 101);
            var w2 = W(nx * 0.8f + 7.3f, nz * 0.8f - 4.9f, 202);
            var ax = nx + w1 * s.NP_WarpStrength;
            var az = nz + w2 * s.NP_WarpStrength;

            // --- B) Low-frequency “habitat” mask (multi-octave simplex, low lacunarity) ---
            float Habitat(float u, float v)
            {
                var freq = Mathf.Max(0.01f, s.NP_HabitatFreq);
                var a = 0f;
                var nrm = 0f;
                var amp = 1f;
                for (int i = 0; i < 3; i++)
                {
                    var v0 = Simplex2D(u * freq, v * freq, s.Seed + 311 + i); // [-1,1]
                    a += (0.5f * (v0 + 1f)) * amp; // 0..1
                    nrm += amp;
                    // “patchiness” controls lacunarity/persistence
                    freq *= Mathf.Lerp(1.6f, 2.2f, s.NP_Patchiness);
                    amp *= Mathf.Lerp(0.75f, 0.45f, s.NP_Patchiness);
                }

                return Mathf.Clamp01(a / Mathf.Max(1e-5f, nrm));
            }

            var habitat = Habitat(ax, az); // 0..1

            // --- C) Voronoi edge bias (optional) ---
            // Use Worley F2-F1 (edges high). Mix depending on NP_EdgeBias sign.
            var edges = WorleyF2MinusF1(ax * 0.6f, az * 0.6f, s.WorleyMetric, 1f, s.Seed + 777); // ~0..1

            float EdgeMix(float baseMask, float edge)
            {
                // map bias -1..1 to [avoid, neutral, prefer]
                if (s.NP_EdgeBias < 0f)
                {
                    // Avoid edges: damp where edges are strong
                    var k = Mathf.Abs(s.NP_EdgeBias);
                    return Mathf.Lerp(baseMask, baseMask * (1f - edge), k);
                }
                else if (s.NP_EdgeBias > 0f)
                {
                    // Prefer edges: lift near edges
                    var k = s.NP_EdgeBias;
                    return Mathf.Lerp(baseMask, Mathf.Max(baseMask, edge), k);
                }

                return baseMask;
            }

            var biased = EdgeMix(habitat, edges);

            // --- D) Micro-variation (small-scale jitter) ---
            var micro = To01(Simplex2D(ax * 4.0f + 12.3f, az * 4.0f - 9.1f, s.Seed + 909)); // 0..1
            var mixed = Mathf.Lerp(biased, biased * (0.6f + 0.8f * micro), s.NP_MicroVar);

            // --- E) Final shaping ---
            var shaped = Mathf.Pow(Mathf.Clamp01(mixed), Mathf.Max(0.01f, s.NP_Gamma));

            return Mathf.Clamp01(shaped);
        }
    }
}