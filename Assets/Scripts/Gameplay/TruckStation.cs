using UnityEngine;
using ZombieCore;

namespace ZombieGame
{
    /// <summary>Грузовик в центре карты: безопасная зона и точка прокачки.</summary>
    public sealed class TruckStation : MonoBehaviour
    {
        public const float SafeRadius = 15.5f;
        public const float ShopRadius = 5.5f;

        private Transform _truck;
        private Transform _crate;
        private RunSession _session;

        public static TruckStation Create(Vector3 position, RunSession session)
        {
            GameObject go = new GameObject("TruckStation");
            go.transform.position = position;
            TruckStation station = go.AddComponent<TruckStation>();
            station._session = session;
            station.Build();
            return station;
        }

        private void Build()
        {
            Material body = MaterialCache.Get("truck_body", new Color(0.16f, 0.2f, 0.22f), 0.4f, 0.5f);
            Material cabin = MaterialCache.Get("truck_cabin", new Color(0.11f, 0.13f, 0.15f), 0.25f, 0.6f);
            Material tire = MaterialCache.Get("tire", new Color(0.04f, 0.04f, 0.045f), 0.05f, 0.3f);

            GameObject truck = new GameObject("Truck");
            truck.transform.SetParent(transform, false);
            _truck = truck.transform;

            Part.Create(truck.transform, "Bed", new Vector3(0f, 1.05f, -1.6f), new Vector3(2.7f, 1.6f, 5.2f), body);
            Part.Create(truck.transform, "Cab", new Vector3(0f, 1.5f, 2.2f), new Vector3(2.5f, 2.2f, 2.1f), cabin);
            Part.Create(truck.transform, "Glass", new Vector3(0f, 1.95f, 3.26f), new Vector3(2.2f, 0.8f, 0.05f), MaterialCache.Glass);
            Part.Create(truck.transform, "Bumper", new Vector3(0f, 0.6f, 3.45f), new Vector3(2.6f, 0.35f, 0.3f), tire);

            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? -1.42f : 1.42f;
                float z = i < 2 ? -2.9f : 2.2f;
                GameObject wheel = Part.Create(truck.transform, "Wheel", new Vector3(x, 0.62f, z), new Vector3(0.62f, 1.24f, 1.24f), tire);
                wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
            }

            Material paint = MaterialCache.Get("truck_paint", new Color(0.68f, 0.24f, 0.12f), 0.15f, 0.4f);
            Part.Create(truck.transform, "Stripe", new Vector3(0f, 1.05f, -1.6f), new Vector3(2.75f, 0.18f, 5.22f), paint);

            _crate = new GameObject("ShopCrate").transform;
            _crate.SetParent(transform, false);
            _crate.position = transform.position + new Vector3(-3.2f, 0f, 2.4f);
            Part.Create(_crate, "Box", new Vector3(0f, 0.55f, 0f), new Vector3(1.4f, 1.1f, 1.1f), MaterialCache.Get("crate", new Color(0.32f, 0.26f, 0.14f), 0.1f, 0.5f));
            Part.Create(_crate, "Light", new Vector3(0f, 1.2f, 0f), new Vector3(0.35f, 0.35f, 0.35f), MaterialCache.Emissive);

            GameObject lamp = new GameObject("ShopLight");
            lamp.transform.SetParent(transform, false);
            lamp.transform.position = transform.position + new Vector3(-3.2f, 2.5f, 2.4f);
            Light light = lamp.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 8f;
            light.intensity = 2.4f;
            light.color = new Color(1f, 0.78f, 0.45f);
        }

        public bool InSafeZone(Vector3 position)
        {
            Vector2 a = new Vector2(position.x, position.z);
            Vector2 b = new Vector2(transform.position.x, transform.position.z);
            return Vector2.Distance(a, b) <= SafeRadius;
        }

        public bool InShopRange(Vector3 position)
        {
            if (_crate == null) return false;
            Vector2 a = new Vector2(position.x, position.z);
            Vector2 b = new Vector2(_crate.position.x, _crate.position.z);
            return Vector2.Distance(a, b) <= ShopRadius;
        }

        public Vector3 ShopPosition
        {
            get { return _crate == null ? transform.position : _crate.position; }
        }

        public float Distance(Vector3 position)
        {
            Vector2 a = new Vector2(position.x, position.z);
            Vector2 b = new Vector2(transform.position.x, transform.position.z);
            return Vector2.Distance(a, b);
        }
    }
}
