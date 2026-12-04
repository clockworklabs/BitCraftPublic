using UnityEngine;

namespace BitCraft.WorldGeneration_4_0
{
    public class NoisePreview
    {
        private int Step { get; }

        private readonly Texture2D _texture;
        public Texture2D Texture
        {
            get
            {
                if (Dirty && Step > 0)
                {
                    Dirty = false;

                    var width = _texture.width;
                    var depth = _texture.height;

                    var noiseMap =
                        NoiseHelper.GetMap(width, depth, Seed, Scale * Step, Octaves, Persistance, Lacunarity,
                                                            Vector2.zero);

                    for (var i = 0; i < width; i++)
                    {
                        for (var j = 0; j < depth; j++)
                        {
                            var value = noiseMap[i, j];
                            _texture.SetPixel(i, j, new Color(value, value, value));
                        }
                    }
                    _texture.Apply();
                }

                return _texture;
            }
        }

        private int _seed;
        private int Seed
        {
            get => _seed;
            set
            {
                if (_seed == value)
                {
                    return;
                }

                _seed = value;
                Dirty = true;
            }
        }

        private float _scale;
        private float Scale
        {
            get => _scale;
            set
            {
                if (Mathf.Approximately(_scale, value))
                {
                    return;
                }

                _scale = value;
                Dirty = true;
            }
        }

        private int _octaves;
        private int Octaves
        {
            get => _octaves;
            set
            {
                if (_octaves == value)
                {
                    return;
                }

                _octaves = value;
                Dirty = true;
            }
        }

        private float _persistance;
        private float Persistance
        {
            get => _persistance;
            set
            {
                if (Mathf.Approximately(_persistance, value))
                {
                    return;
                }

                _persistance = value;
                Dirty = true;
            }
        }

        private float _lacunarity;
        private float Lacunarity
        {
            get => _lacunarity;
            set
            {
                if (Mathf.Approximately(_lacunarity, value))
                {
                    return;
                }

                _lacunarity = value;
                Dirty = true;
            }
        }

        private bool Dirty { get; set; } = true;

        public NoisePreview(int width, int depth, int step)
        {
            Step = step;
            if (step <= 0)
            {
                return;
            }
            _texture = new Texture2D(width / step, depth / step);
        }

        public void Destroy()
        {
            Object.DestroyImmediate(Texture);
        }

        public void Update(int seed, float scale, int octaves, float persistance, float lacunarity)
        {
            Seed = seed;
            Scale = scale;
            Octaves = octaves;
            Persistance = persistance;
            Lacunarity = lacunarity;
        }
    }
}