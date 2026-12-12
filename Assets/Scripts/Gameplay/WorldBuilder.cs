using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using ZombieCore;

namespace ZombieGame
{
    /// <summary>Общие размеры карты.</summary>
    public static class World
    {
        public const float HalfSize = 100f;
        public const float RoadWidth = 14f;
        public const float PlayerSpawnHeight = 0.05f;
    }

    /// <summary>Кэш материалов: один материал на ключ, чтобы не плодить копии.</summary>
    public static class MaterialCache
    {
        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();

        public static Material Glass
        {
            get { return Get("glass", new Color(0.35f, 0.5f, 0.55f, 0.45f), 0.2f, 0.95f); }
        }

        public static Material Emissive
        {
            get { return Get("emissive", new Color(1f, 0.92f, 0.7f), 0f, 0.6f, true); }
        }

        public static Material EmissiveWarm
        {
            get { return Get("emissive_warm", new Color(1f, 0.72f, 0.35f), 0f, 0.6f, true); }
        }

        public static Material EmissiveCyan
        {
            get { return Get("emissive_cyan", new Color(0.3f, 0.95f, 1f), 0f, 0.7f, true); }
        }

        public static Material EmissiveOrange
        {
            get { return Get("emissive_orange", new Color(1f, 0.5f, 0.15f), 0f, 0.7f, true); }
        }

        public static Material EmissiveRed
        {
            get { return Get("emissive_red", new Color(1f, 0.22f, 0.12f), 0f, 0.7f, true); }
        }

        public static Material EmissiveViolet
        {
            get { return Get("emissive_violet", new Color(0.72f, 0.4f, 1f), 0f, 0.7f, true); }
        }

        public static Material Get(string key, Color color, float metallic = 0f, float smoothness = 0.4f, bool emissive = false)
        {
            Material cached;
            if (Cache.TryGetValue(key, out cached) && cached != null) return cached;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            Material material = new Material(shader);
            material.name = key;

            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);

            if (emissive)
            {
                material.EnableKeyword("_EMISSION");
                if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", color * 2.2f);
            }

            if (color.a < 0.99f)
            {
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_Blend", 0f);
                material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                material.SetInt("_ZWrite", 0);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = 3000;
            }

            Cache[key] = material;
            return material;
        }

        public static void Clear()
        {
            Cache.Clear();
        }
    }

    /// <summary>Быстрое создание примитивов с материалом и коллайдером.</summary>
    public static class Part
    {
        public static GameObject Create(Transform parent, string name, Vector3 localPosition, Vector3 localScale, Material material, bool keepCollider = true)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;
            Renderer r = go.GetComponent<Renderer>();
            if (r != null && material != null) r.sharedMaterial = material;
            if (!keepCollider)
            {
                Collider c = go.GetComponent<Collider>();
                if (c != null) Object.Destroy(c);
            }
            return go;
        }

        public static GameObject Create(Transform parent, string name, Vector3 localPosition, Vector3 localScale, Material material, Quaternion localRotation, bool keepCollider = true)
        {
            GameObject go = Create(parent, name, localPosition, localScale, material, keepCollider);
            go.transform.localRotation = localRotation;
            return go;
        }
    }

    /// <summary>Карта 200×200: дороги, заправка, ангар, дома, забор, машины, мусор.</summary>
    public sealed class WorldBuilder : MonoBehaviour
    {
        public Vector3 PlayerSpawn { get; private set; }
        public SludgeField Sludge { get; private set; }
        public Renderer GroundRenderer { get; private set; }

        public float SludgeSecondsRemaining
        {
            get { return Sludge == null ? 0f : Sludge.SecondsRemaining; }
        }

        private Transform _root;
        private Rng _rng;

        public void Build(Rng rng)
        {
            _rng = rng ?? new Rng(1);
            WorldObstacles.Clear();

            _root = new GameObject("WorldRoot").transform;
            _root.SetParent(transform, false);

            Sludge = new SludgeField(World.HalfSize, World.HalfSize, 0.20f, 14f, 5f);
            PlayerSpawn = new Vector3(0f, World.PlayerSpawnHeight, -3f);

            BuildGround();
            BuildRoads();
            BuildFence();
            BuildStation(new Vector3(-34f, 0f, 26f));
            BuildHangar(new Vector3(36f, 0f, -32f));
            BuildHouse(new Vector3(-38f, 0f, -34f), 18f, 12f);
            BuildHouse(new Vector3(44f, 0f, 34f), 14f, 16f);
            BuildCars();
            BuildDebris();
            BuildLamps();
        }

        public void SludgeStep(float dt)
        {
            if (Sludge == null) return;
            Sludge.Step(dt);
        }

        public V2 RandomSpawnPoint(Rng rng, Vector3 origin, float minDistance)
        {
            for (int i = 0; i < 24; i++)
            {
                float angle = rng.Range(0f, 360f);
                float dist = rng.Range(minDistance, minDistance + 32f);
                float x = origin.x + Mathf.Cos(angle * Mathf.Deg2Rad) * dist;
                float z = origin.z + Mathf.Sin(angle * Mathf.Deg2Rad) * dist;
                x = Mathf.Clamp(x, -92f, 92f);
                z = Mathf.Clamp(z, -92f, 92f);
                if (Vector2.Distance(new Vector2(x, z), new Vector2(origin.x, origin.z)) >= minDistance)
                {
                    return new V2(x, z);
                }
            }
            return new V2(origin.x + minDistance, origin.z);
        }

        private void BuildGround()
        {
            Material groundMaterial = MaterialCache.Get("ground", new Color(0.16f, 0.15f, 0.135f), 0f, 0.18f);
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.SetParent(_root, false);
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(World.HalfSize * 2f / 10f, 1f, World.HalfSize * 2f / 10f);
            GroundRenderer = ground.GetComponent<Renderer>();
            GroundRenderer.sharedMaterial = groundMaterial;
        }

        private void BuildRoads()
        {
            Material asphalt = MaterialCache.Get("asphalt", new Color(0.12f, 0.12f, 0.125f), 0f, 0.28f);
            Part.Create(_root, "RoadX", new Vector3(0f, 0.01f, 0f), new Vector3(World.HalfSize * 2f, 0.02f, World.RoadWidth), asphalt, false);
            Part.Create(_root, "RoadZ", new Vector3(0f, 0.012f, 0f), new Vector3(World.RoadWidth, 0.02f, World.HalfSize * 2f), asphalt, false);

            Material line = MaterialCache.Get("road_line", new Color(0.62f, 0.58f, 0.42f), 0f, 0.3f);
            for (float z = -88f; z <= 88f; z += 8f)
            {
                Part.Create(_root, "LineZ", new Vector3(0f, 0.03f, z), new Vector3(0.3f, 0.02f, 3.2f), line, false);
            }
            for (float x = -88f; x <= 88f; x += 8f)
            {
                Part.Create(_root, "LineX", new Vector3(x, 0.03f, 0f), new Vector3(3.2f, 0.02f, 0.3f), line, false);
            }
        }

        private void BuildFence()
        {
            Material fence = MaterialCache.Get("fence", new Color(0.22f, 0.22f, 0.2f), 0.6f, 0.4f);
            float edge = World.HalfSize - 2f;
            for (float t = -edge; t <= edge; t += 6f)
            {
                Part.Create(_root, "FenceN", new Vector3(t, 1.1f, edge), new Vector3(6f, 2.2f, 0.12f), fence);
                Part.Create(_root, "FenceS", new Vector3(t, 1.1f, -edge), new Vector3(6f, 2.2f, 0.12f), fence);
                Part.Create(_root, "FenceE", new Vector3(edge, 1.1f, t), new Vector3(0.12f, 2.2f, 6f), fence);
                Part.Create(_root, "FenceW", new Vector3(-edge, 1.1f, t), new Vector3(0.12f, 2.2f, 6f), fence);
            }
        }

        private void BuildStation(Vector3 center)
        {
            Material wall = MaterialCache.Get("station_wall", new Color(0.42f, 0.36f, 0.24f), 0f, 0.25f);
            Material roof = MaterialCache.Get("station_roof", new Color(0.3f, 0.12f, 0.1f), 0.1f, 0.35f);
            Material glass = MaterialCache.Glass;

            GameObject station = new GameObject("GasStation");
            station.transform.SetParent(_root, false);
            station.transform.position = center;

            Part.Create(station.transform, "Store", new Vector3(0f, 2.4f, 8f), new Vector3(12f, 4.8f, 8f), wall);
            Part.Create(station.transform, "StoreRoof", new Vector3(0f, 5f, 8f), new Vector3(13f, 0.4f, 9f), roof);
            Part.Create(station.transform, "Window", new Vector3(-3f, 2.8f, 11.95f), new Vector3(3.4f, 1.6f, 0.1f), glass, false);
            Part.Create(station.transform, "Door", new Vector3(3f, 1.6f, 11.95f), new Vector3(1.8f, 3.2f, 0.12f), roof, false);

            Part.Create(station.transform, "Canopy", new Vector3(0f, 5.6f, 0f), new Vector3(16f, 0.5f, 12f), roof, false);
            Part.Create(station.transform, "Column1", new Vector3(-7f, 2.8f, -5f), new Vector3(0.7f, 5.6f, 0.7f), wall);
            Part.Create(station.transform, "Column2", new Vector3(7f, 2.8f, -5f), new Vector3(0.7f, 5.6f, 0.7f), wall);
            Part.Create(station.transform, "Column3", new Vector3(-7f, 2.8f, 5f), new Vector3(0.7f, 5.6f, 0.7f), wall);
            Part.Create(station.transform, "Column4", new Vector3(7f, 2.8f, 5f), new Vector3(0.7f, 5.6f, 0.7f), wall);

            Material pump = MaterialCache.Get("pump", new Color(0.55f, 0.12f, 0.1f), 0.3f, 0.5f);
            for (int i = 0; i < 2; i++)
            {
                Part.Create(station.transform, "Pump", new Vector3(-3.5f + i * 7f, 1.1f, 1f), new Vector3(1.2f, 2.2f, 0.8f), pump);
            }

            AddObstacle(center + new Vector3(0f, 0f, 8f), 7.5f);
            AddObstacle(center + new Vector3(-7f, 0f, -5f), 0.6f);
            AddObstacle(center + new Vector3(7f, 0f, -5f), 0.6f);
        }

        private void BuildHangar(Vector3 center)
        {
            Material metal = MaterialCache.Get("hangar_metal", new Color(0.26f, 0.29f, 0.3f), 0.75f, 0.45f);
            Material wall = MaterialCache.Get("hangar_wall", new Color(0.2f, 0.21f, 0.22f), 0.4f, 0.3f);

            GameObject hangar = new GameObject("Hangar");
            hangar.transform.SetParent(_root, false);
            hangar.transform.position = center;

            Part.Create(hangar.transform, "Back", new Vector3(0f, 4f, -10f), new Vector3(26f, 8f, 0.8f), wall);
            Part.Create(hangar.transform, "Left", new Vector3(-13f, 4f, 0f), new Vector3(0.8f, 8f, 20f), wall);
            Part.Create(hangar.transform, "Right", new Vector3(13f, 4f, 0f), new Vector3(0.8f, 8f, 20f), wall);
            Part.Create(hangar.transform, "Roof", new Vector3(0f, 8.2f, 0f), new Vector3(27f, 0.6f, 21f), metal, false);

            Material container = MaterialCache.Get("container", new Color(0.24f, 0.34f, 0.36f), 0.5f, 0.4f);
            Part.Create(hangar.transform, "Container1", new Vector3(-7f, 1.4f, -3f), new Vector3(6f, 2.8f, 2.4f), container);
            Part.Create(hangar.transform, "Container2", new Vector3(-7f, 1.4f, 0f), new Vector3(6f, 2.8f, 2.4f), container);
            Part.Create(hangar.transform, "Container3", new Vector3(5f, 1.4f, 4f), new Vector3(2.4f, 2.8f, 5.6f), container);

            AddObstacle(center + new Vector3(0f, 0f, -10f), 13f);
            AddObstacle(center + new Vector3(-7f, 0f, -1.5f), 4f);
        }

        private void BuildHouse(Vector3 center, float width, float depth)
        {
            Material wall = MaterialCache.Get("house_wall", new Color(0.34f, 0.3f, 0.26f), 0f, 0.2f);
            Material roof = MaterialCache.Get("house_roof", new Color(0.2f, 0.15f, 0.13f), 0.1f, 0.3f);

            GameObject house = new GameObject("House");
            house.transform.SetParent(_root, false);
            house.transform.position = center;

            float h = 5.4f;
            Part.Create(house.transform, "Body", new Vector3(0f, h * 0.5f, 0f), new Vector3(width, h, depth), wall);
            Part.Create(house.transform, "Roof", new Vector3(0f, h + 0.35f, 0f), new Vector3(width + 1f, 0.7f, depth + 1f), roof, false);

            Material window = MaterialCache.Glass;
            Part.Create(house.transform, "Win1", new Vector3(-width * 0.25f, 2.6f, depth * 0.5f + 0.02f), new Vector3(2.2f, 1.4f, 0.1f), window, false);
            Part.Create(house.transform, "Win2", new Vector3(width * 0.25f, 2.6f, depth * 0.5f + 0.02f), new Vector3(2.2f, 1.4f, 0.1f), window, false);

            AddObstacle(center, Mathf.Max(width, depth) * 0.5f);
        }

        private void BuildCars()
        {
            Material body = MaterialCache.Get("car_body", new Color(0.28f, 0.24f, 0.2f), 0.5f, 0.55f);
            Material rusted = MaterialCache.Get("car_rust", new Color(0.32f, 0.19f, 0.12f), 0.2f, 0.3f);
            Material tire = MaterialCache.Get("tire", new Color(0.04f, 0.04f, 0.045f), 0.05f, 0.3f);

            Vector3[] spots =
            {
                new Vector3(14f, 0f, 22f), new Vector3(-22f, 0f, -14f), new Vector3(26f, 0f, 8f),
                new Vector3(-12f, 0f, 44f), new Vector3(52f, 0f, -12f), new Vector3(-56f, 0f, -48f),
                new Vector3(18f, 0f, -58f), new Vector3(-70f, 0f, 12f)
            };

            for (int i = 0; i < spots.Length; i++)
            {
                GameObject car = new GameObject("Car");
                car.transform.SetParent(_root, false);
                car.transform.position = spots[i];
                car.transform.localRotation = Quaternion.Euler(0f, _rng.Range(0f, 360f), 0f);

                Material m = i % 2 == 0 ? body : rusted;
                Part.Create(car.transform, "Body", new Vector3(0f, 0.65f, 0f), new Vector3(2.1f, 0.9f, 4.4f), m);
                Part.Create(car.transform, "Cabin", new Vector3(0f, 1.35f, -0.2f), new Vector3(1.9f, 0.8f, 2.2f), m);
                for (int w = 0; w < 4; w++)
                {
                    float x = w % 2 == 0 ? -1.05f : 1.05f;
                    float z = w < 2 ? -1.4f : 1.4f;
                    Part.Create(car.transform, "Wheel", new Vector3(x, 0.4f, z), new Vector3(0.2f, 0.8f, 0.8f), tire);
                }

                AddObstacle(spots[i], 2.2f);
            }
        }

        private void BuildDebris()
        {
            Material barrel = MaterialCache.Get("barrel", new Color(0.36f, 0.3f, 0.1f), 0.4f, 0.4f);
            Material drum = MaterialCache.Get("drum", new Color(0.22f, 0.28f, 0.3f), 0.4f, 0.4f);
            Material crate = MaterialCache.Get("crate_world", new Color(0.3f, 0.24f, 0.15f), 0.1f, 0.3f);
            Material concrete = MaterialCache.Get("concrete", new Color(0.3f, 0.3f, 0.29f), 0f, 0.2f);

            for (int i = 0; i < 46; i++)
            {
                Vector3 p = new Vector3(_rng.Range(-88f, 88f), 0f, _rng.Range(-88f, 88f));
                if (Mathf.Abs(p.x) < 10f || Mathf.Abs(p.z) < 10f) continue;

                int kind = _rng.RangeInt(0, 4);
                if (kind == 0)
                {
                    Part.Create(_root, "Barrel", new Vector3(p.x, 0.55f, p.z), new Vector3(0.8f, 1.1f, 0.8f), barrel, Quaternion.Euler(0f, _rng.Range(0f, 90f), 0f));
                    AddObstacle(p, 0.5f);
                }
                else if (kind == 1)
                {
                    Part.Create(_root, "Drum", new Vector3(p.x, 0.5f, p.z), new Vector3(1f, 1f, 1f), drum, Quaternion.Euler(0f, _rng.Range(0f, 90f), 90f));
                    AddObstacle(p, 0.7f);
                }
                else if (kind == 2)
                {
                    float s = _rng.Range(0.8f, 1.6f);
                    Part.Create(_root, "Crate", new Vector3(p.x, s * 0.5f, p.z), Vector3.one * s, crate, Quaternion.Euler(0f, _rng.Range(0f, 360f), 0f));
                    AddObstacle(p, s * 0.7f);
                }
                else
                {
                    float s = _rng.Range(1.2f, 3.2f);
                    Part.Create(_root, "Block", new Vector3(p.x, 0.35f, p.z), new Vector3(s, 0.7f, s * 0.7f), concrete, Quaternion.Euler(0f, _rng.Range(0f, 360f), 0f));
                    AddObstacle(p, s * 0.6f);
                }
            }
        }

        private void BuildLamps()
        {
            Material pole = MaterialCache.Get("pole", new Color(0.18f, 0.18f, 0.19f), 0.6f, 0.4f);
            LightingSetup lighting = GetComponent<LightingSetup>();

            Vector3[] spots =
            {
                new Vector3(8f, 0f, 14f), new Vector3(-8f, 0f, -18f), new Vector3(30f, 0f, 30f),
                new Vector3(-40f, 0f, 10f), new Vector3(60f, 0f, -20f), new Vector3(-20f, 0f, 60f),
                new Vector3(20f, 0f, -40f), new Vector3(-60f, 0f, -20f)
            };

            for (int i = 0; i < spots.Length; i++)
            {
                Part.Create(_root, "Pole", spots[i] + new Vector3(0f, 3.2f, 0f), new Vector3(0.22f, 6.4f, 0.22f), pole);
                GameObject lamp = new GameObject("Lamp");
                lamp.transform.SetParent(_root, false);
                lamp.transform.position = spots[i] + new Vector3(0f, 6.4f, 0f);
                Light light = lamp.AddComponent<Light>();
                light.type = LightType.Point;
                light.range = 16f;
                light.intensity = 2.2f;
                light.color = new Color(1f, 0.82f, 0.55f);
                light.shadows = LightShadows.Soft;
                if (lighting != null) lighting.RegisterFlicker(light);
            }
        }

        private void AddObstacle(Vector3 center, float radius)
        {
            WorldObstacles.Add(center, radius);
        }
    }
}
