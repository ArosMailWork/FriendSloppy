using FriendSloppy.Core;
using UnityEngine;

namespace FriendSloppy.Networking
{
    public class SeededRandomManager : NetworkSingleton<SeededRandomManager>, IRandomSource
    {
        private System.Random _random;
        private int _currentSeed;
        private int _mysteryBoxCounter;
        private int _angelsReelCounter;
        private int _devilsReelCounter;

        public int MysteryBoxCounter => ++_mysteryBoxCounter;
        public int AngelsReelCounter => ++_angelsReelCounter;
        public int DevilsReelCounter => ++_devilsReelCounter;
        public int CurrentSeed => _currentSeed;

        public float value
        {
            get
            {
                if (_random == null)
                {
                    Debug.LogError("[SeededRandomManager] Random not initialized! Seed should be loaded from save file. Using Unity Random as fallback.");
                    return UnityEngine.Random.value;
                }

                return (float)_random.NextDouble();
            }
        }

        public Vector2 insideUnitCircle
        {
            get
            {
                float angle = Range(0f, Mathf.PI * 2f);
                float radius = Mathf.Sqrt(value);
                return new Vector2(radius * Mathf.Cos(angle), radius * Mathf.Sin(angle));
            }
        }

        public Vector3 insideUnitSphere
        {
            get
            {
                float u = value;
                float v = value;
                float azimuth = Mathf.PI * 2f * u;
                float polar = Mathf.Acos(2f * v - 1f);
                float radius = Mathf.Pow(value, 1f / 3f);

                return new Vector3(
                    radius * Mathf.Sin(polar) * Mathf.Cos(azimuth),
                    radius * Mathf.Sin(polar) * Mathf.Sin(azimuth),
                    radius * Mathf.Cos(polar)
                );
            }
        }

        public Quaternion rotation => Quaternion.Euler(Range(0f, 360f), Range(0f, 360f), Range(0f, 360f));

        public Color color => new Color(value, value, value, 1f);

        public Color colorWithAlpha => new Color(value, value, value, value);

        protected override void OnAwake()
        {
            base.OnAwake();
            // A duplicate is destroyed by NetworkSingleton.Awake; only the surviving instance becomes the source.
            if (Instance == this) FathF.RandomSource = this;
        }

        protected override void OnDestroy()
        {
            if (ReferenceEquals(FathF.RandomSource, this)) FathF.RandomSource = null;
            base.OnDestroy();
        }

        public void InitializeSeed(int seed)
        {
            _currentSeed = seed;
            _random = new System.Random(seed);
            Debug.Log($"[SeededRandomManager] Initialized with seed: {seed}");
        }

        public int Range(int min, int max)
        {
            if (_random == null)
            {
                Debug.LogError("[SeededRandomManager] Random not initialized! Seed should be loaded from save file. Using Unity Random as fallback.");
                return UnityEngine.Random.Range(min, max);
            }

            if (min >= max) return min;
            return _random.Next(min, max);
        }

        public float Range(float min, float max)
        {
            if (_random == null)
            {
                Debug.LogError("[SeededRandomManager] Random not initialized! Seed should be loaded from save file. Using Unity Random as fallback.");
                return UnityEngine.Random.Range(min, max);
            }

            if (min >= max) return min;

            double span = max - min;
            double sample = _random.NextDouble();
            return (float)(min + sample * span);
        }

        public System.Random GetRandomInstance()
        {
            if (_random == null)
            {
                Debug.LogWarning("[SeededRandomManager] Random not initialized, creating new instance");
                InitializeSeed(UnityEngine.Random.Range(int.MinValue, int.MaxValue));
            }

            return _random;
        }

        private int GetContextualSeed(int context) => _currentSeed * 31 + context;

        public int RangeWithContext(int min, int max, int context)
        {
            if (_random == null)
            {
                Debug.LogError("[SeededRandomManager] Random not initialized! Seed should be loaded from save file. Using Unity Random as fallback.");
                return UnityEngine.Random.Range(min, max);
            }

            if (min >= max) return min;
            return new System.Random(GetContextualSeed(context)).Next(min, max);
        }

        public float RangeWithContext(float min, float max, int context)
        {
            if (_random == null)
            {
                Debug.LogError("[SeededRandomManager] Random not initialized! Seed should be loaded from save file. Using Unity Random as fallback.");
                return UnityEngine.Random.Range(min, max);
            }

            if (min >= max) return min;

            System.Random contextualRandom = new System.Random(GetContextualSeed(context));
            double span = max - min;
            double sample = contextualRandom.NextDouble();
            return (float)(min + sample * span);
        }

        public float ValueWithContext(int context)
        {
            if (_random == null)
            {
                Debug.LogError("[SeededRandomManager] Random not initialized! Seed should be loaded from save file. Using Unity Random as fallback.");
                return UnityEngine.Random.value;
            }

            return (float)new System.Random(GetContextualSeed(context)).NextDouble();
        }

        public System.Random GetContextualRandomInstance(int context)
        {
            if (_random == null)
            {
                Debug.LogError("[SeededRandomManager] Random not initialized! Seed should be loaded from save file. Cannot create contextual random.");
                return new System.Random(UnityEngine.Random.Range(int.MinValue, int.MaxValue));
            }

            return new System.Random(GetContextualSeed(context));
        }
    }
}