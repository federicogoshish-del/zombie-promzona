using UnityEngine;
using UnityEngine.Rendering;

namespace ZombieGame
{
    /// <summary>Ночной свет, туман и мерцающие лампы. Всё создаётся кодом.</summary>
    public static class LightingSetup
    {
        public static void Apply(Transform root)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.0085f;
            RenderSettings.fogColor = new Color(0.055f, 0.07f, 0.06f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.10f, 0.13f, 0.18f);
            RenderSettings.ambientEquatorColor = new Color(0.07f, 0.08f, 0.09f);
            RenderSettings.ambientGroundColor = new Color(0.035f, 0.035f, 0.04f);
            RenderSettings.reflectionIntensity = 0.15f;
            RenderSettings.skybox = null;

            GameObject moonGo = new GameObject("MoonLight");
            moonGo.transform.SetParent(root, false);
            moonGo.transform.rotation = Quaternion.Euler(46f, -38f, 0f);
            Light moon = moonGo.AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.50f, 0.62f, 0.85f);
            moon.intensity = 0.55f;
            moon.shadows = LightShadows.Soft;
            moon.shadowStrength = 0.85f;

            GameObject fillGo = new GameObject("FillLight");
            fillGo.transform.SetParent(root, false);
            fillGo.transform.rotation = Quaternion.Euler(70f, 150f, 0f);
            Light fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.35f, 0.20f, 0.18f);
            fill.intensity = 0.16f;
            fill.shadows = LightShadows.None;

            Point(root, "LampGas1", new Vector3(-62f, 4.6f, -52f), new Color(1f, 0.66f, 0.30f), 6.5f, 24f, true, 2.1f);
            Point(root, "LampGas2", new Vector3(-54f, 4.6f, -52f), new Color(1f, 0.66f, 0.30f), 6.5f, 24f, true, 3.4f);
            Point(root, "ShopLight", new Vector3(-58f, 3.2f, -63f), new Color(1f, 0.72f, 0.38f), 3.4f, 15f, true, 0f);
            Point(root, "HangarRed1", new Vector3(50f, 5f, -58f), new Color(1f, 0.13f, 0.10f), 5.5f, 26f, true, 1.2f);
            Point(root, "HangarRed2", new Vector3(63f, 5f, -58f), new Color(1f, 0.13f, 0.10f), 5.5f, 26f, true, 2.7f);
            Point(root, "HouseLightA", new Vector3(-54f, 3.4f, 54f), new Color(0.55f, 0.75f, 1f), 3.6f, 18f, true, 0.4f);
            Point(root, "HouseLightB", new Vector3(58f, 3.6f, 50f), new Color(1f, 0.55f, 0.30f), 4.2f, 18f, true, 1.9f);
            Point(root, "TruckLight", new Vector3(0f, 3.2f, 6f), new Color(0.75f, 0.88f, 1f), 5.5f, 22f, false, 0f);
            Point(root, "SludgeGlow1", new Vector3(-80f, 1.4f, 0f), new Color(0.45f, 0.9f, 0.25f), 2.2f, 22f, false, 0f);
            Point(root, "SludgeGlow2", new Vector3(80f, 1.4f, 0f), new Color(0.45f, 0.9f, 0.25f), 2.2f, 22f, false, 0f);
            Point(root, "SludgeGlow3", new Vector3(0f, 1.4f, 80f), new Color(0.45f, 0.9f, 0.25f), 2.2f, 22f, false, 0f);
            Point(root, "SludgeGlow4", new Vector3(0f, 1.4f, -80f), new Color(0.45f, 0.9f, 0.25f), 2.2f, 22f, false, 0f);
        }

        public static Light Point(Transform parent, string name, Vector3 position, Color color, float intensity, float range, bool flicker, float seed)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            Light light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
            if (flicker)
            {
                FlickerLight f = go.AddComponent<FlickerLight>();
                f.Setup(intensity, seed);
            }
            return light;
        }
    }

    public sealed class FlickerLight : MonoBehaviour
    {
        private Light _light;
        private float _base;
        private float _seed;

        public void Setup(float baseIntensity, float seed)
        {
            _base = baseIntensity;
            _seed = seed;
            _light = GetComponent<Light>();
        }

        private void Update()
        {
            if (_light == null) return;
            float n = Mathf.PerlinNoise(Time.time * 2.4f + _seed, _seed * 3.1f);
            float spike = Mathf.PerlinNoise(Time.time * 17f + _seed, 1.7f) > 0.82f ? 0.25f : 1f;
            _light.intensity = _base * Mathf.Lerp(0.55f, 1.1f, n) * spike;
        }
    }
}
