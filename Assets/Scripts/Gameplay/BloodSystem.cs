using System.Collections.Generic;
using UnityEngine;

namespace ZombieGame
{
    /// <summary>Кровь: пятна, куски, искры, вспышки. Всё на примитивах и материале.</summary>
    public sealed class BloodSystem : MonoBehaviour
    {
        public static BloodSystem I;

        private const int DecalCount = 96;
        private const int ParticleCount = 220;

        private sealed class Decal
        {
            public GameObject Go;
            public Renderer Renderer;
            public MaterialPropertyBlock Block;
            public float Life;
            public float MaxLife;
            public Color Color;
        }

        private sealed class Bit
        {
            public GameObject Go;
            public Renderer Renderer;
            public MaterialPropertyBlock Block;
            public Vector3 Velocity;
            public Vector3 Spin;
            public float Life;
            public float MaxLife;
            public float GroundY;
            public bool IsGib;
            public bool IsGhost;
            public Color Color;
        }

        private Decal[] _decals;
        private Bit[] _bits;
        private int _decalCursor;
        private int _bitCursor;
        private Material _bloodMat;
        private Material _gibMat;
        private Material _sparkMat;
        private Material _ghostMat;

        public static BloodSystem Create(Transform parent)
        {
            GameObject go = new GameObject("BloodSystem");
            go.transform.SetParent(parent, false);
            BloodSystem sys = go.AddComponent<BloodSystem>();
            sys.Build();
            return sys;
        }

        private void Build()
        {
            I = this;
            _bloodMat = Palette.BloodMat;
            _gibMat = Mat.Solid(new Color(0.30f, 0.04f, 0.04f), 0.25f);
            _sparkMat = Mat.Emissive(new Color(1f, 0.65f, 0.25f), 3f);
            _ghostMat = Mat.Transparent(new Color(0.55f, 0.75f, 1f, 0.35f), true);

            _decals = new Decal[DecalCount];
            for (int i = 0; i < DecalCount; i++)
            {
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "BloodDecal";
                go.transform.SetParent(transform, false);
                go.transform.localScale = new Vector3(1f, 0.012f, 1f);
                Geo.RemoveColliders(go);
                Renderer r = go.GetComponent<Renderer>();
                r.sharedMaterial = _bloodMat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                go.SetActive(false);
                Decal d = new Decal();
                d.Go = go;
                d.Renderer = r;
                d.Block = new MaterialPropertyBlock();
                d.Color = Palette.Blood;
                _decals[i] = d;
            }

            _bits = new Bit[ParticleCount];
            for (int i = 0; i < ParticleCount; i++)
            {
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Gib";
                go.transform.SetParent(transform, false);
                go.transform.localScale = Vector3.one * 0.14f;
                Geo.RemoveColliders(go);
                Renderer r = go.GetComponent<Renderer>();
                r.sharedMaterial = _gibMat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                go.SetActive(false);
                Bit b = new Bit();
                b.Go = go;
                b.Renderer = r;
                b.Block = new MaterialPropertyBlock();
                b.Color = Palette.Blood;
                _bits[i] = b;
            }
        }

        public void SpawnBlood(Vector3 point, Vector3 normal, float scale, Color color)
        {
            float flatScale = Mathf.Clamp(scale, 0.25f, 3f);
            SpawnDecal(new Vector3(point.x, 0.035f, point.z), 0.7f * flatScale, color);
            int drops = Mathf.Clamp(Mathf.RoundToInt(3f * scale), 2, 10);
            for (int i = 0; i < drops; i++)
            {
                Vector3 dir = (normal + Random.insideUnitSphere * 0.9f).normalized;
                SpawnBit(point, dir * Random.Range(1.2f, 5.5f) * flatScale, Random.Range(0.35f, 0.8f), false, color, Random.Range(0.05f, 0.13f) * flatScale);
            }
        }

        public void SpawnGibs(Vector3 point, Vector3 direction, int count, float scale)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = (direction * 0.7f + Random.insideUnitSphere).normalized;
                SpawnBit(point, dir * Random.Range(2.5f, 8.5f) * Mathf.Clamp(scale, 0.5f, 2f), Random.Range(1.6f, 3.2f), true, Palette.BloodBright, Random.Range(0.1f, 0.24f) * scale);
            }
            SpawnDecal(new Vector3(point.x, 0.034f, point.z), 1.5f * scale, Palette.Blood);
        }

        public void SpawnSparks(Vector3 point, Vector3 normal, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = (normal + Random.insideUnitSphere * 1.1f).normalized;
                SpawnBit(point, dir * Random.Range(2f, 7f), Random.Range(0.12f, 0.3f), false, Color.white, Random.Range(0.04f, 0.09f));
            }
        }

        public void SpawnExplosion(Vector3 point, float radius)
        {
            SpawnDecal(new Vector3(point.x, 0.03f, point.z), radius * 0.9f, new Color(0.10f, 0.08f, 0.06f));
            for (int i = 0; i < 16; i++)
            {
                Vector3 dir = (Random.onUnitSphere + Vector3.up * 0.6f).normalized;
                SpawnBit(point, dir * Random.Range(3f, 11f), Random.Range(0.3f, 0.7f), true, new Color(0.18f, 0.13f, 0.10f), Random.Range(0.16f, 0.4f));
            }
            for (int i = 0; i < 10; i++)
            {
                Vector3 dir = (Random.onUnitSphere + Vector3.up).normalized;
                SpawnBit(point, dir * Random.Range(5f, 14f), Random.Range(0.15f, 0.35f), false, new Color(1f, 0.5f, 0.15f), Random.Range(0.08f, 0.18f));
            }
        }

        public void QuickGhost(Vector3 position)
        {
            Bit b = TakeBit();
            b.Go.SetActive(true);
            b.IsGhost = true;
            b.IsGib = false;
            b.Color = new Color(0.55f, 0.75f, 1f, 0.35f);
            b.Renderer.sharedMaterial = _ghostMat;
            b.Go.transform.position = position;
            b.Go.transform.localScale = new Vector3(0.7f, 1.6f, 0.7f);
            b.Go.transform.rotation = Quaternion.identity;
            b.Velocity = Vector3.zero;
            b.Spin = Vector3.zero;
            b.MaxLife = 0.22f;
            b.Life = 0.22f;
            b.GroundY = -100f;
            ApplyColor(b);
        }

        public void SpawnDecal(Vector3 position, float size, Color color)
        {
            Decal d = _decals[_decalCursor];
            _decalCursor = (_decalCursor + 1) % _decals.Length;
            d.Go.SetActive(true);
            d.Go.transform.position = position + Vector3.up * Random.Range(0f, 0.004f);
            d.Go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            float squash = Random.Range(0.7f, 1.3f);
            d.Go.transform.localScale = new Vector3(size * squash, 0.012f, size / squash);
            d.Color = color;
            d.Color.a = Random.Range(0.55f, 0.85f);
            d.MaxLife = 55f;
            d.Life = d.MaxLife;
            ApplyColor(d.Renderer, d.Block, d.Color);
        }

        private void SpawnBit(Vector3 position, Vector3 velocity, float life, bool gib, Color color, float size)
        {
            Bit b = TakeBit();
            b.Go.SetActive(true);
            b.IsGib = gib;
            b.IsGhost = false;
            b.Renderer.sharedMaterial = gib ? _gibMat : _sparkMat;
            b.Color = color;
            b.Go.transform.position = position;
            b.Go.transform.localScale = Vector3.one * size;
            b.Go.transform.rotation = Random.rotation;
            b.Velocity = velocity + Vector3.up * Random.Range(1.5f, 4.5f);
            b.Spin = Random.insideUnitSphere * 540f;
            b.MaxLife = life;
            b.Life = life;
            b.GroundY = 0.05f;
            ApplyColor(b);
        }

        private Bit TakeBit()
        {
            Bit b = _bits[_bitCursor];
            _bitCursor = (_bitCursor + 1) % _bits.Length;
            return b;
        }

        private static void ApplyColor(Bit b)
        {
            ApplyColor(b.Renderer, b.Block, b.Color);
        }

        private static void ApplyColor(Renderer renderer, MaterialPropertyBlock block, Color color)
        {
            renderer.GetPropertyBlock(block);
            block.SetColor("_BaseColor", color);
            block.SetColor("_Color", color);
            renderer.SetPropertyBlock(block);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            for (int i = 0; i < _bits.Length; i++)
            {
                Bit b = _bits[i];
                if (!b.Go.activeSelf) continue;
                b.Life -= dt;
                if (b.Life <= 0f)
                {
                    b.Go.SetActive(false);
                    continue;
                }

                if (b.IsGhost)
                {
                    b.Go.transform.position += Vector3.up * dt * 0.4f;
                    Color c = b.Color;
                    c.a = Mathf.Clamp01(b.Life / b.MaxLife) * 0.35f;
                    b.Color = c;
                    ApplyColor(b);
                    continue;
                }

                b.Velocity += Physics.gravity * dt * 0.8f;
                Vector3 pos = b.Go.transform.position + b.Velocity * dt;
                if (pos.y < b.GroundY && !b.IsGib)
                {
                    b.Go.SetActive(false);
                    continue;
                }
                if (pos.y < b.GroundY && b.IsGib)
                {
                    pos.y = b.GroundY;
                    if (b.Velocity.magnitude > 2.5f)
                    {
                        SpawnDecal(new Vector3(pos.x, 0.033f, pos.z), Random.Range(0.25f, 0.6f), Palette.Blood);
                    }
                    b.Go.SetActive(false);
                    continue;
                }
                b.Go.transform.position = pos;
                b.Go.transform.Rotate(b.Spin * dt, Space.Self);
                if (b.IsGib && b.Life < 0.6f)
                {
                    b.Go.transform.localScale = Vector3.one * Mathf.Lerp(0.02f, b.Go.transform.localScale.x, dt * 10f);
                }
            }

            for (int i = 0; i < _decals.Length; i++)
            {
                Decal d = _decals[i];
                if (!d.Go.activeSelf) continue;
                d.Life -= dt;
                if (d.Life <= 0f)
                {
                    d.Go.SetActive(false);
                    continue;
                }
                if (d.Life < 12f)
                {
                    Color c = d.Color;
                    c.a = Mathf.Clamp01(d.Life / 12f) * d.Color.a;
                    ApplyColor(d.Renderer, d.Block, c);
                }
            }
        }

        public void ResetAll()
        {
            for (int i = 0; i < _decals.Length; i++) _decals[i].Go.SetActive(false);
            for (int i = 0; i < _bits.Length; i++) _bits[i].Go.SetActive(false);
        }
    }
}
