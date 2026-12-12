using UnityEngine;
using ZombieCore;

namespace ZombieGame
{
    /// <summary>Визуал жижи, которая ползёт от краёв к центру.</summary>
    public sealed class SludgeSystem : MonoBehaviour
    {
        public static SludgeSystem I;

        private SludgeField _field;
        private Transform[] _bands;
        private Renderer[] _bandRenderers;
        private Transform[] _fronts;
        private Transform[] _bubbles;
        private float _pulse;

        public static SludgeSystem Create(Transform parent, SludgeField field)
        {
            GameObject go = new GameObject("SludgeSystem");
            go.transform.SetParent(parent, false);
            SludgeSystem sys = go.AddComponent<SludgeSystem>();
            sys._field = field;
            sys.Build();
            return sys;
        }

        private void Build()
        {
            I = this;
            _bands = new Transform[4];
            _bandRenderers = new Renderer[4];
            _fronts = new Transform[4];
            Material mat = Palette.SludgeMat;

            for (int i = 0; i < 4; i++)
            {
                GameObject band = GameObject.CreatePrimitive(PrimitiveType.Cube);
                band.name = "SludgeBand" + i;
                band.transform.SetParent(transform, false);
                Geo.RemoveColliders(band);
                Renderer r = band.GetComponent<Renderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                _bands[i] = band.transform;
                _bandRenderers[i] = r;

                GameObject front = Geo.Box(transform, "SludgeFront" + i, Vector3.zero, new Vector3(1f, 0.06f, 0.4f), Mat.Emissive(new Color(0.45f, 0.95f, 0.2f), 2.4f), 0f, false);
                _fronts[i] = front.transform;
            }

            _bubbles = new Transform[24];
            Material bubbleMat = Mat.Emissive(new Color(0.4f, 0.8f, 0.15f), 2.2f);
            for (int i = 0; i < _bubbles.Length; i++)
            {
                GameObject b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                b.name = "SludgeBubble";
                b.transform.SetParent(transform, false);
                Geo.RemoveColliders(b);
                b.GetComponent<Renderer>().sharedMaterial = bubbleMat;
                _bubbles[i] = b.transform;
            }

            Sync();
        }

        private void Update()
        {
            _pulse += Time.deltaTime;
            Sync();
            if (Palette.SludgeMat != null)
            {
                Color c = Palette.Sludge;
                c.a = 0.72f + Mathf.Sin(_pulse * 1.3f) * 0.05f;
                Palette.SludgeMat.SetColor("_BaseColor", c);
                Palette.SludgeMat.SetColor("_EmissionColor", Palette.SludgeGlow * (0.35f + Mathf.Sin(_pulse * 2f) * 0.08f));
            }
        }

        public void Sync()
        {
            if (_field == null || _bands == null) return;
            float safe = _field.SafeHalfSize;
            float half = 100f;
            float depth = half - safe;
            bool visible = depth > 0.05f;

            // 0: север (+Z), 1: юг (-Z), 2: восток (+X), 3: запад (-X)
            SetBand(0, new Vector3(0f, 0.06f, (safe + half) * 0.5f), new Vector3(half * 2f, 0.12f, depth), visible);
            SetBand(1, new Vector3(0f, 0.06f, -(safe + half) * 0.5f), new Vector3(half * 2f, 0.12f, depth), visible);
            SetBand(2, new Vector3((safe + half) * 0.5f, 0.07f, 0f), new Vector3(depth, 0.14f, safe * 2f), visible);
            SetBand(3, new Vector3(-(safe + half) * 0.5f, 0.07f, 0f), new Vector3(depth, 0.14f, safe * 2f), visible);

            _fronts[0].position = new Vector3(0f, 0.1f, safe);
            _fronts[0].localScale = new Vector3(half * 2f, 0.08f, 0.35f);
            _fronts[1].position = new Vector3(0f, 0.1f, -safe);
            _fronts[1].localScale = new Vector3(half * 2f, 0.08f, 0.35f);
            _fronts[2].position = new Vector3(safe, 0.1f, 0f);
            _fronts[2].localScale = new Vector3(0.35f, 0.08f, safe * 2f);
            _fronts[3].position = new Vector3(-safe, 0.1f, 0f);
            _fronts[3].localScale = new Vector3(0.35f, 0.08f, safe * 2f);

            for (int i = 0; i < _bubbles.Length; i++)
            {
                float t = (i + 0.5f) / _bubbles.Length;
                float angle = t * 360f + _pulse * 12f;
                float inward = (i % 4) / 3f;
                float radius = safe + 0.5f + inward * Mathf.Max(0.1f, depth - 1f) + Mathf.Sin(_pulse * 1.5f + i) * 0.5f;
                float y = 0.15f + Mathf.Abs(Mathf.Sin(_pulse * 1.8f + i * 1.7f)) * 0.35f;
                Vector3 dir = new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad), 0f, Mathf.Sin(angle * Mathf.Deg2Rad));
                float boxX = Mathf.Clamp(dir.x * radius, -half, half);
                float boxZ = Mathf.Clamp(dir.z * radius, -half, half);
                if (Mathf.Max(Mathf.Abs(boxX), Mathf.Abs(boxZ)) <= safe + 0.1f)
                {
                    _bubbles[i].gameObject.SetActive(false);
                    continue;
                }
                _bubbles[i].gameObject.SetActive(visible);
                _bubbles[i].position = new Vector3(boxX, y, boxZ);
                float s = 0.25f + Mathf.PerlinNoise(_pulse * 2f + i, i) * 0.5f;
                _bubbles[i].localScale = Vector3.one * s;
            }
        }

        private void SetBand(int index, Vector3 position, Vector3 scale, bool visible)
        {
            _bands[index].gameObject.SetActive(visible);
            if (!visible) return;
            _bands[index].position = position;
            _bands[index].localScale = scale;
        }
    }
}
