// Ritual feature: local burn effect (rising embers, a flash of light, a generated whoosh). Change the look or sound here;
// colour and length come from RitualSettings.
using UnityEngine;

namespace FriendSloppy.Features.Ritual
{
    public class BurnEffect : MonoBehaviour
    {
        private const int Embers = 14;          // cubes per burn
        private const float EmberSize = 0.09f;  // edge (m) at the start
        private const float RiseSpeed = 1.6f;   // m/s upwards
        private const int SampleRate = 22050;   // of the generated sound
        private const float Volume = 0.6f;

        private static AudioClip _clip;

        private readonly Transform[] _embers = new Transform[Embers];
        private readonly Vector3[] _velocities = new Vector3[Embers];
        private Light _light;
        private Material _material;
        private float _age, _life;

        public static void Play(Vector3 position, RitualSettings settings)
        {
            var effect = new GameObject("Burn").AddComponent<BurnEffect>();
            effect.transform.position = position;
            effect.Build(settings);
            if (!_clip) _clip = CreateClip(settings.burnSeconds);
            AudioSource.PlayClipAtPoint(_clip, position, Volume);
        }

        private void Build(RitualSettings settings)
        {
            _life = Mathf.Max(0.1f, settings.burnSeconds);
            _light = gameObject.AddComponent<Light>();
            _light.color = settings.burnColor;
            _light.range = 5f;

            for (int i = 0; i < Embers; i++)
            {
                GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(cube.GetComponent<Collider>());
                _embers[i] = cube.transform;
                _embers[i].SetParent(transform, false);
                var renderer = cube.GetComponent<MeshRenderer>();
                if (!_material)
                {
                    _material = new Material(renderer.sharedMaterial) { color = settings.burnColor };
                    _material.EnableKeyword("_EMISSION");
                    _material.SetColor("_EmissionColor", settings.burnColor * 2f);
                }

                renderer.sharedMaterial = _material;
                Vector2 spread = Random.insideUnitCircle;
                _embers[i].localPosition = new Vector3(spread.x * 0.3f, 0f, spread.y * 0.3f);
                _velocities[i] = new Vector3(spread.x * 0.5f, RiseSpeed * Random.Range(0.4f, 1f), spread.y * 0.5f);
            }
        }

        private void Update()
        {
            _age += Time.deltaTime;
            float left = 1f - _age / _life;
            if (left <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            _light.intensity = 4f * left;
            for (int i = 0; i < Embers; i++)
            {
                _embers[i].localPosition += _velocities[i] * Time.deltaTime;
                _embers[i].localScale = Vector3.one * (EmberSize * left);
            }
        }

        private void OnDestroy()
        {
            if (_material) Destroy(_material);
        }

        // Low-passed noise with a falling tone under it, fading out.
        private static AudioClip CreateClip(float seconds)
        {
            var samples = new float[Mathf.CeilToInt(SampleRate * Mathf.Max(0.1f, seconds))];
            var noise = new System.Random(1);
            float smooth = 0f, phase = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / samples.Length;
                smooth = Mathf.Lerp(smooth, (float)noise.NextDouble() * 2f - 1f, 0.15f);
                phase += Mathf.Lerp(320f, 70f, t) * 2f * Mathf.PI / SampleRate;
                float envelope = Mathf.Min(1f, t * 20f) * (1f - t) * (1f - t);
                samples[i] = (smooth * 0.8f + Mathf.Sin(phase) * 0.3f) * envelope;
            }

            AudioClip clip = AudioClip.Create("RitualBurn", samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
