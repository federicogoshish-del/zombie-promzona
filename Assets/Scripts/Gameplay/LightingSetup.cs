using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace ZombieGame
{
    /// <summary>Ночной свет, туман, мерцание ламп и случайные вспышки.</summary>
    public sealed class LightingSetup : MonoBehaviour
    {
        public Color FogColor = new Color(0.045f, 0.05f, 0.065f);
        public float FogDensity = 0.0115f;
        public Color MoonColor = new Color(0.52f, 0.58f, 0.72f);
        public float MoonIntensity = 0.55f;

        private Light _moon;
        private Light[] _flicker;
        private float[] _phases;
        private float[] _baseIntensity;

        private void Awake()
        {
            Apply();
        }

        public void Apply()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = FogColor;
            RenderSettings.fogDensity = FogDensity;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.09f, 0.1f, 0.12f);

            if (_moon == null)
            {
                GameObject go = new GameObject("MoonLight");
                go.transform.SetParent(transform, false);
                go.transform.rotation = Quaternion.Euler(58f, 148f, 0f);
                _moon = go.AddComponent<Light>();
                _moon.type = LightType.Directional;
                _moon.shadows = LightShadows.Soft;
                _moon.shadowStrength = 0.82f;
                _moon.shadowBias = 0.04f;
            }

            _moon.color = MoonColor;
            _moon.intensity = MoonIntensity;
        }

        public void RegisterFlicker(Light light)
        {
            if (light == null) return;
            int index = _flicker == null ? 0 : _flicker.Length;
            Array.Resize(ref _flicker, index + 1);
            Array.Resize(ref _phases, index + 1);
            Array.Resize(ref _baseIntensity, index + 1);
            _flicker[index] = light;
            _phases[index] = UnityEngine.Random.value * 10f;
            _baseIntensity[index] = light.intensity;
        }

        private void Update()
        {
            if (_flicker == null) return;
            float t = Time.time;
            for (int i = 0; i < _flicker.Length; i++)
            {
                Light l = _flicker[i];
                if (l == null) continue;
                float phase = _phases[i];
                float noise = Mathf.PerlinNoise(t * 3.1f + phase, phase * 1.7f);
                float dip = noise < 0.32f ? 0.25f : 1f;
                l.intensity = _baseIntensity[i] * (0.78f + noise * 0.35f) * dip;
            }

            if (_moon != null)
            {
                _moon.intensity = MoonIntensity + Mathf.Sin(Time.time * 0.11f) * 0.03f;
            }
        }
    }
}
