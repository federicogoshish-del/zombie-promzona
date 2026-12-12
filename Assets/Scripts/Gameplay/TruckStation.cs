using UnityEngine;

namespace ZombieGame
{
    /// <summary>Грузовик в центре: безопасная зона и стол прокачки.</summary>
    public sealed class TruckStation : MonoBehaviour
    {
        public static TruckStation I;

        public float InteractRadius = 5.6f;
        public Transform Marker;

        public static TruckStation Build(Transform parent, Vector3 position)
        {
            GameObject go = new GameObject("TruckStation");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            TruckStation station = go.AddComponent<TruckStation>();
            station.Construct();
            return station;
        }

        private void Construct()
        {
            I = this;
            Material hull = Mat.Solid(new Color(0.16f, 0.22f, 0.18f), 0.25f, 0.35f);
            Material hullDark = Mat.Solid(new Color(0.10f, 0.13f, 0.11f), 0.2f, 0.3f);
            Material glass = Mat.Transparent(new Color(0.08f, 0.12f, 0.14f, 0.8f), false);
            Material chrome = Mat.Solid(new Color(0.45f, 0.47f, 0.46f), 0.6f, 0.7f);
            Transform t = transform;

            Geo.Box(t, "Chassis", new Vector3(0f, 0.95f, 0f), new Vector3(10.5f, 0.7f, 3.4f), hullDark, 0f, true);
            Geo.Box(t, "CargoBed", new Vector3(1.2f, 1.9f, 0f), new Vector3(6.4f, 2.6f, 3.5f), hull, 0f, true);
            Geo.Box(t, "BedFloor", new Vector3(1.2f, 0.72f, 0f), new Vector3(6.2f, 0.2f, 3.2f), Palette.WoodMat, 0f, false);
            Geo.Box(t, "Cab", new Vector3(-3.7f, 2.1f, 0f), new Vector3(3.1f, 2.5f, 3.3f), hull, 0f, true);
            Geo.Box(t, "Windshield", new Vector3(-5.26f, 2.55f, 0f), new Vector3(0.08f, 1.05f, 2.7f), glass, 0f, false);
            Geo.Box(t, "SideWindow", new Vector3(-3.4f, 2.55f, 1.68f), new Vector3(1.8f, 0.9f, 0.06f), glass, 0f, false);
            Geo.Box(t, "SideWindowB", new Vector3(-3.4f, 2.55f, -1.68f), new Vector3(1.8f, 0.9f, 0.06f), glass, 0f, false);
            Geo.Box(t, "Bumper", new Vector3(-5.4f, 0.75f, 0f), new Vector3(0.4f, 0.5f, 3.2f), chrome, 0f, true);
            Geo.Box(t, "CargoDoor", new Vector3(4.5f, 1.9f, 0f), new Vector3(0.18f, 2.5f, 3.3f), hullDark, 0f, false);
            Geo.Box(t, "BedRib1", new Vector3(0f, 1.9f, 1.78f), new Vector3(6.4f, 2.5f, 0.12f), hullDark, 0f, false);
            Geo.Box(t, "BedRib2", new Vector3(0f, 1.9f, -1.78f), new Vector3(6.4f, 2.5f, 0.12f), hullDark, 0f, false);

            for (int i = 0; i < 2; i++)
            {
                float z = i == 0 ? 1.5f : -1.5f;
                GameObject wheel1 = Geo.Cylinder(t, "Wheel", new Vector3(-3.9f, 0.65f, z), 0.65f, 0.45f, Palette.DarkMetalMat, false);
                wheel1.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                GameObject wheel2 = Geo.Cylinder(t, "Wheel", new Vector3(0.8f, 0.65f, z), 0.65f, 0.45f, Palette.DarkMetalMat, false);
                wheel2.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                GameObject wheel3 = Geo.Cylinder(t, "Wheel", new Vector3(3.1f, 0.65f, z), 0.65f, 0.45f, Palette.DarkMetalMat, false);
                wheel3.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                Geo.Cylinder(t, "Hub", new Vector3(-3.9f, 0.65f, z * 1.03f), 0.26f, 0.5f, chrome, false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                Geo.Cylinder(t, "Hub", new Vector3(0.8f, 0.65f, z * 1.03f), 0.26f, 0.5f, chrome, false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                Geo.Cylinder(t, "Hub", new Vector3(3.1f, 0.65f, z * 1.03f), 0.26f, 0.5f, chrome, false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }

            for (int s = -1; s <= 1; s += 2)
            {
                Geo.Box(t, "Headlight", new Vector3(-5.48f, 1.45f, s * 1.05f), new Vector3(0.16f, 0.35f, 0.5f), Mat.Emissive(new Color(1f, 0.94f, 0.75f), 3f), 0f, false);
            }
            Geo.Box(t, "Grille", new Vector3(-5.45f, 1.9f, 0f), new Vector3(0.12f, 0.55f, 1.6f), chrome, 0f, false);

            GameObject lightGo = Geo.Empty(t, "HeadlightBeam", new Vector3(-5.8f, 1.4f, 0f));
            Light beam = lightGo.AddComponent<Light>();
            beam.type = LightType.Spot;
            beam.color = new Color(1f, 0.9f, 0.7f);
            beam.intensity = 6f;
            beam.range = 34f;
            beam.spotAngle = 62f;
            beam.innerSpotAngle = 34f;
            beam.shadows = LightShadows.None;
            lightGo.transform.localRotation = Quaternion.Euler(8f, -90f, 0f);

            Geo.Box(t, "CrateInBed", new Vector3(2.6f, 1.55f, 0.6f), new Vector3(1.3f, 1.2f, 1.2f), Palette.WoodMat, 18f, false);
            Geo.Box(t, "CrateInBed2", new Vector3(1.2f, 1.35f, -0.9f), new Vector3(1f, 0.9f, 1f), Palette.WoodMat, 42f, false);
            Geo.Cylinder(t, "FuelDrum", new Vector3(3.6f, 1.35f, -1.05f), 0.45f, 1.1f, Palette.RustMat, false);

            GameObject markerGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            markerGo.name = "UpgradeMarker";
            markerGo.transform.SetParent(t, false);
            markerGo.transform.localPosition = new Vector3(1.2f, 1.15f, 0f);
            markerGo.transform.localScale = new Vector3(1.7f, 0.04f, 1.7f);
            Geo.RemoveColliders(markerGo);
            markerGo.GetComponent<Renderer>().sharedMaterial = Mat.Emissive(new Color(1f, 0.72f, 0.2f), 2.4f);
            Marker = markerGo.transform;

            Geo.Box(t, "BedRamp", new Vector3(4.9f, 0.55f, 0f), new Vector3(0.9f, 0.12f, 2.8f), Palette.MetalMat, 0f, false);
        }

        private void Update()
        {
            if (Marker != null)
            {
                Marker.localPosition = new Vector3(1.2f, 1.15f + Mathf.Sin(Time.time * 2.4f) * 0.06f, 0f);
                Marker.Rotate(0f, 45f * Time.deltaTime, 0f, Space.Self);
            }
        }

        public bool PlayerInRange
        {
            get
            {
                PlayerPawn p = PlayerPawn.I;
                if (p == null) return false;
                Vector3 d = p.transform.position - transform.position;
                d.y = 0f;
                return d.magnitude <= InteractRadius;
            }
        }
    }
}
