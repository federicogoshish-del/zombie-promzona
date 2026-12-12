using UnityEngine;
using UnityEngine.Rendering;

namespace ZombieGame
{
    /// <summary>Палитра, материалы и мелкие помощники геометрии. Только примитивы.</summary>
    public static class Palette
    {
        public static readonly Color Asphalt = new Color(0.11f, 0.115f, 0.12f);
        public static readonly Color Road = new Color(0.075f, 0.075f, 0.08f);
        public static readonly Color Concrete = new Color(0.30f, 0.30f, 0.28f);
        public static readonly Color Rust = new Color(0.35f, 0.16f, 0.09f);
        public static readonly Color Metal = new Color(0.26f, 0.29f, 0.30f);
        public static readonly Color DarkMetal = new Color(0.14f, 0.15f, 0.16f);
        public static readonly Color Wood = new Color(0.24f, 0.17f, 0.11f);
        public static readonly Color Fence = new Color(0.32f, 0.34f, 0.33f);
        public static readonly Color ZombieSkin = new Color(0.34f, 0.40f, 0.26f);
        public static readonly Color RunnerSkin = new Color(0.48f, 0.20f, 0.18f);
        public static readonly Color BruteSkin = new Color(0.30f, 0.22f, 0.18f);
        public static readonly Color BossSkin = new Color(0.25f, 0.13f, 0.12f);
        public static readonly Color Blood = new Color(0.32f, 0.015f, 0.015f);
        public static readonly Color BloodBright = new Color(0.55f, 0.03f, 0.03f);
        public static readonly Color Sludge = new Color(0.16f, 0.30f, 0.09f);
        public static readonly Color SludgeGlow = new Color(0.35f, 0.62f, 0.14f);
        public static readonly Color WarmLight = new Color(1f, 0.62f, 0.28f);
        public static readonly Color ColdLight = new Color(0.55f, 0.75f, 1f);
        public static readonly Color ToxicLight = new Color(0.5f, 1f, 0.25f);

        private static Material _asphalt;
        private static Material _road;
        private static Material _concrete;
        private static Material _rust;
        private static Material _metal;
        private static Material _darkMetal;
        private static Material _wood;
        private static Material _fence;
        private static Material _blood;
        private static Material _sludge;
        private static Material _glowBlood;

        public static Material AsphaltMat
        {
            get { return _asphalt ?? (_asphalt = Mat.Solid(Asphalt, 0.08f)); }
        }

        public static Material RoadMat
        {
            get { return _road ?? (_road = Mat.Solid(Road, 0.12f)); }
        }

        public static Material ConcreteMat
        {
            get { return _concrete ?? (_concrete = Mat.Solid(Concrete, 0.1f)); }
        }

        public static Material RustMat
        {
            get { return _rust ?? (_rust = Mat.Solid(Rust, 0.05f, 0.2f)); }
        }

        public static Material MetalMat
        {
            get { return _metal ?? (_metal = Mat.Solid(Metal, 0.35f, 0.4f)); }
        }

        public static Material DarkMetalMat
        {
            get { return _darkMetal ?? (_darkMetal = Mat.Solid(DarkMetal, 0.3f, 0.5f)); }
        }

        public static Material WoodMat
        {
            get { return _wood ?? (_wood = Mat.Solid(Wood, 0.05f)); }
        }

        public static Material FenceMat
        {
            get { return _fence ?? (_fence = Mat.Solid(Fence, 0.2f, 0.3f)); }
        }

        public static Material BloodMat
        {
            get { return _blood ?? (_blood = Mat.Transparent(Blood, false)); }
        }

        public static Material SludgeMat
        {
            get
            {
                if (_sludge == null)
                {
                    _sludge = Mat.Transparent(Sludge, true);
                    _sludge.EnableKeyword("_EMISSION");
                    _sludge.SetColor("_EmissionColor", Sludge * 0.55f);
                }
                return _sludge;
            }
        }

        public static Material GlowBloodMat
        {
            get
            {
                if (_glowBlood == null)
                {
                    _glowBlood = Mat.Solid(BloodBright, 0.2f);
                    _glowBlood.EnableKeyword("_EMISSION");
                    _glowBlood.SetColor("_EmissionColor", BloodBright * 1.4f);
                }
                return _glowBlood;
            }
        }
    }

    public static class Mat
    {
        private static Shader _lit;
        private static Shader _unlit;

        public static Shader LitShader
        {
            get
            {
                if (_lit == null)
                {
                    _lit = Shader.Find("Universal Render Pipeline/Lit");
                    if (_lit == null) _lit = Shader.Find("Standard");
                }
                return _lit;
            }
        }

        public static Shader UnlitShader
        {
            get
            {
                if (_unlit == null)
                {
                    _unlit = Shader.Find("Universal Render Pipeline/Unlit");
                    if (_unlit == null) _unlit = Shader.Find("Unlit/Color");
                    if (_unlit == null) _unlit = LitShader;
                }
                return _unlit;
            }
        }

        public static Material Solid(Color color, float smoothness = 0.15f, float metallic = 0f)
        {
            Material m = new Material(LitShader);
            m.name = "M_" + ColorUtility.ToHtmlStringRGB(color);
            ApplyColor(m, color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            return m;
        }

        public static Material Unlit(Color color)
        {
            Material m = new Material(UnlitShader);
            ApplyColor(m, color);
            return m;
        }

        public static Material Emissive(Color color, float intensity = 2.2f)
        {
            Material m = new Material(LitShader);
            ApplyColor(m, color);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * intensity);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            return m;
        }

        public static Material Transparent(Color color, bool unlit)
        {
            Material m = new Material(unlit ? UnlitShader : LitShader);
            ApplyColor(m, color);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", (float)CullMode.Off);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHATEST_ON");
            m.renderQueue = (int)RenderQueue.Transparent;
            return m;
        }

        private static void ApplyColor(Material m, Color c)
        {
            m.color = c;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        }
    }

    /// <summary>Создание примитивов с коллайдерами и слоями.</summary>
    public static class Geo
    {
        public const int LayerPlayer = 9;
        public const int LayerEnemy = 8;

        public static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size, Material mat, float rotY = 0f, bool collider = true)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            go.transform.localScale = size;
            Renderer r = go.GetComponent<Renderer>();
            if (r != null)
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = size.y > 0.6f ? ShadowCastingMode.On : ShadowCastingMode.Off;
                r.receiveShadows = true;
            }
            if (!collider) RemoveColliders(go);
            return go;
        }

        public static GameObject Cylinder(Transform parent, string name, Vector3 position, float radius, float height, Material mat, bool collider = true)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            Renderer r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
            if (!collider) RemoveColliders(go);
            return go;
        }

        public static GameObject Sphere(Transform parent, string name, Vector3 position, float diameter, Material mat, bool collider = true)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = Vector3.one * diameter;
            Renderer r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
            if (!collider) RemoveColliders(go);
            return go;
        }

        public static void RemoveColliders(GameObject go)
        {
            Collider[] colliders = go.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                Object.Destroy(colliders[i]);
            }
        }

        public static void SetLayer(GameObject go, int layer)
        {
            go.layer = layer;
            Transform t = go.transform;
            for (int i = 0; i < t.childCount; i++)
            {
                SetLayer(t.GetChild(i).gameObject, layer);
            }
        }

        public static GameObject Empty(Transform parent, string name, Vector3 position)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            return go;
        }
    }
}
