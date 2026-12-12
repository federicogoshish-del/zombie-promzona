using UnityEngine;
using UnityEngine.Rendering;
using ZombieCore;

namespace ZombieGame
{
    /// <summary>Процедурная промзона 200x200: заправка, ангар, два дома, заборы, дороги, машины.</summary>
    public static class WorldBuilder
    {
        private static readonly Color CarRust = new Color(0.22f, 0.12f, 0.09f);
        private static readonly Color CarBlue = new Color(0.10f, 0.16f, 0.20f);
        private static readonly Color CarGrey = new Color(0.16f, 0.16f, 0.17f);

        public static void Build(Transform root)
        {
            World.Reset();
            Ground(root);
            Roads(root);
            PerimeterFence(root);
            GasStation(root, new Vector3(-58f, 0f, -52f));
            Hangar(root, new Vector3(56f, 0f, -58f));
            HouseA(root, new Vector3(-54f, 0f, 54f));
            HouseB(root, new Vector3(58f, 0f, 50f));
            ContainerYard(root);
            CarWrecks(root);
            BarrelField(root);
            Debris(root);
            TruckPad(root);
            BuildSpawnPoints();
            BuildLootSpots();
        }

        private static void Ground(Transform root)
        {
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.SetParent(root, false);
            ground.transform.localScale = new Vector3(World.HalfSize * 2f / 10f, 1f, World.HalfSize * 2f / 10f);
            Renderer r = ground.GetComponent<Renderer>();
            r.sharedMaterial = Palette.AsphaltMat;
            r.receiveShadows = true;
            r.shadowCastingMode = ShadowCastingMode.Off;

            Geo.Box(root, "DirtPatchWest", new Vector3(-70f, 0.005f, 20f), new Vector3(45f, 0.01f, 60f), Mat.Solid(new Color(0.13f, 0.11f, 0.09f)), 0f, false);
            Geo.Box(root, "DirtPatchEast", new Vector3(70f, 0.005f, 10f), new Vector3(45f, 0.01f, 55f), Mat.Solid(new Color(0.11f, 0.10f, 0.08f)), 0f, false);
        }

        private static void Roads(Transform root)
        {
            Geo.Box(root, "RoadX", new Vector3(0f, 0.02f, 0f), new Vector3(200f, 0.04f, 14f), Palette.RoadMat, 0f, false);
            Geo.Box(root, "RoadZ", new Vector3(0f, 0.02f, 0f), new Vector3(12f, 0.04f, 200f), Palette.RoadMat, 0f, false);

            for (int i = -9; i <= 9; i++)
            {
                if (Mathf.Abs(i) <= 1) continue;
                Geo.Box(root, "MarkX", new Vector3(i * 10f, 0.05f, 0f), new Vector3(4.2f, 0.02f, 0.22f), Palette.ConcreteMat, 0f, false);
                Geo.Box(root, "MarkZ", new Vector3(0f, 0.05f, i * 10f), new Vector3(0.22f, 0.02f, 4.2f), Palette.ConcreteMat, 0f, false);
            }

            Geo.Box(root, "CurbNorth", new Vector3(0f, 0.12f, 7.4f), new Vector3(200f, 0.24f, 0.7f), Palette.ConcreteMat, 0f, false);
            Geo.Box(root, "CurbSouth", new Vector3(0f, 0.12f, -7.4f), new Vector3(200f, 0.24f, 0.7f), Palette.ConcreteMat, 0f, false);
            Geo.Box(root, "CurbEast", new Vector3(6.4f, 0.12f, 0f), new Vector3(0.7f, 0.24f, 200f), Palette.ConcreteMat, 0f, false);
            Geo.Box(root, "CurbWest", new Vector3(-6.4f, 0.12f, 0f), new Vector3(0.7f, 0.24f, 200f), Palette.ConcreteMat, 0f, false);
        }

        private static void PerimeterFence(Transform root)
        {
            FenceLine(root, new Vector3(-96f, 0f, -96f), new Vector3(96f, 0f, -96f));
            FenceLine(root, new Vector3(-96f, 0f, 96f), new Vector3(96f, 0f, 96f));
            FenceLine(root, new Vector3(-96f, 0f, -96f), new Vector3(-96f, 0f, 96f));
            FenceLine(root, new Vector3(96f, 0f, -96f), new Vector3(96f, 0f, 96f));
        }

        public static void FenceLine(Transform root, Vector3 from, Vector3 to, float height = 3f)
        {
            Vector3 delta = to - from;
            float length = delta.magnitude;
            if (length < 0.01f) return;
            Vector3 dir = delta / length;
            int segments = Mathf.Max(1, Mathf.RoundToInt(length / 4f));
            Material mat = Palette.FenceMat;
            for (int i = 0; i <= segments; i++)
            {
                Vector3 p = from + dir * (length * i / segments);
                Geo.Cylinder(root, "FencePost", p + Vector3.up * (height * 0.5f), 0.09f, height, mat, false);
            }
            for (int i = 0; i < segments; i++)
            {
                Vector3 p = from + dir * (length * (i + 0.5f) / segments);
                Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);
                GameObject rail = Geo.Box(root, "FenceRail", p + Vector3.up * height * 0.85f, new Vector3(length / segments, 0.12f, 0.08f), mat, 0f, false);
                rail.transform.rotation = rot;
                GameObject rail2 = Geo.Box(root, "FenceRail", p + Vector3.up * height * 0.3f, new Vector3(length / segments, 0.1f, 0.07f), mat, 0f, false);
                rail2.transform.rotation = rot;

                GameObject panel = Geo.Box(root, "FencePanel", p + Vector3.up * height * 0.55f, new Vector3(length / segments, height * 0.8f, 0.12f), Mat.Solid(new Color(0.16f, 0.17f, 0.17f), 0.3f, 0.3f), 0f, true);
                panel.transform.rotation = rot;
            }
        }

        private static void GasStation(Transform root, Vector3 origin)
        {
            Geo.Box(root, "GasPad", origin + new Vector3(0f, 0.06f, 0f), new Vector3(26f, 0.12f, 22f), Palette.ConcreteMat, 0f, false);

            Geo.Box(root, "GasCanopy", origin + new Vector3(0f, 5.4f, 2f), new Vector3(20f, 0.6f, 14f), Palette.DarkMetalMat, 0f, true);
            Geo.Box(root, "GasCanopyStripe", origin + new Vector3(0f, 5.75f, 2f), new Vector3(20.4f, 0.16f, 3f), Mat.Solid(new Color(0.5f, 0.1f, 0.07f)), 0f, false);
            for (int x = -1; x <= 1; x += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                {
                    Geo.Cylinder(root, "GasPillar", origin + new Vector3(x * 8.5f, 2.7f, 2f + z * 5.5f), 0.32f, 5.4f, Palette.MetalMat, true);
                }
            }

            for (int i = 0; i < 2; i++)
            {
                Vector3 pumpPos = origin + new Vector3(-4f + i * 8f, 0f, 2f);
                Geo.Box(root, "PumpIsland", pumpPos + Vector3.up * 0.2f, new Vector3(1.8f, 0.4f, 9f), Palette.ConcreteMat, 0f, true);
                Geo.Box(root, "Pump", pumpPos + new Vector3(0f, 1.2f, -2f), new Vector3(1.1f, 1.7f, 0.8f), Mat.Solid(new Color(0.55f, 0.12f, 0.1f)), 0f, true);
                Geo.Box(root, "PumpScreen", pumpPos + new Vector3(0f, 1.5f, -1.58f), new Vector3(0.6f, 0.35f, 0.05f), Mat.Emissive(new Color(0.4f, 0.9f, 0.45f), 1.4f), 0f, false);
                Geo.Box(root, "PumpBody", pumpPos + new Vector3(0f, 1.2f, 2f), new Vector3(1.1f, 1.7f, 0.8f), Mat.Solid(new Color(0.55f, 0.12f, 0.1f)), 0f, true);
            }

            Vector3 shop = origin + new Vector3(-2f, 0f, -12f);
            BuildingShell(root, shop, new Vector3(16f, 6.5f, 9f), Palette.ConcreteMat, true, true);
            Geo.Box(root, "ShopSign", shop + new Vector3(0f, 5.2f, 4.7f), new Vector3(9f, 1.2f, 0.18f), Mat.Emissive(new Color(0.95f, 0.35f, 0.12f), 2.2f), 0f, false);
            Geo.Box(root, "ShopWindow", shop + new Vector3(-4.4f, 2.6f, 4.6f), new Vector3(3.4f, 1.7f, 0.1f), Mat.Emissive(new Color(0.9f, 0.6f, 0.25f), 1.2f), 0f, false);
            Geo.Box(root, "ShopDoor", shop + new Vector3(3.6f, 1.4f, 4.6f), new Vector3(1.8f, 2.8f, 0.12f), Palette.DarkMetalMat, 0f, false);

            World.AddObstacle(shop, 9f);
            World.AddObstacle(origin + new Vector3(0f, 0f, 2f), 7f);

            for (int i = 0; i < 6; i++)
            {
                Vector3 p = origin + new Vector3(11f + (i % 2) * 1.2f, 0f, -8f + i * 2.4f);
                Barrel(root, p, i % 3 == 0);
            }
            Geo.Box(root, "GasCrate", origin + new Vector3(10f, 0.4f, 9f), new Vector3(1.2f, 0.8f, 1.2f), Palette.WoodMat, 20f, true);
        }

        private static void Hangar(Transform root, Vector3 origin)
        {
            Geo.Box(root, "HangarPad", origin + new Vector3(0f, 0.08f, 0f), new Vector3(46f, 0.16f, 30f), Palette.ConcreteMat, 0f, false);
            Material wall = Mat.Solid(new Color(0.20f, 0.23f, 0.22f), 0.25f, 0.3f);

            Geo.Box(root, "HangarBack", origin + new Vector3(0f, 6f, -14f), new Vector3(46f, 12f, 0.7f), wall, 0f, true);
            Geo.Box(root, "HangarLeft", origin + new Vector3(-22.6f, 6f, 0f), new Vector3(0.7f, 12f, 28f), wall, 0f, true);
            Geo.Box(root, "HangarRight", origin + new Vector3(22.6f, 6f, 0f), new Vector3(0.7f, 12f, 28f), wall, 0f, true);
            Geo.Box(root, "HangarFrontLeft", origin + new Vector3(-15f, 6f, 14f), new Vector3(16f, 12f, 0.7f), wall, 0f, true);
            Geo.Box(root, "HangarFrontRight", origin + new Vector3(15f, 6f, 14f), new Vector3(16f, 12f, 0.7f), wall, 0f, true);
            Geo.Box(root, "HangarRoof", origin + new Vector3(0f, 12.2f, 0f), new Vector3(46f, 0.7f, 30f), Palette.DarkMetalMat, 0f, true);
            Geo.Box(root, "HangarBeam", origin + new Vector3(0f, 11.4f, 0f), new Vector3(46f, 0.5f, 0.5f), wall, 0f, false);

            Geo.Cylinder(root, "AviationPole", origin + new Vector3(-20f, 7f, 15f), 0.16f, 14f, Palette.MetalMat, true);
            Geo.Sphere(root, "AviationLight", origin + new Vector3(-20f, 14.2f, 15f), 0.7f, Mat.Emissive(new Color(1f, 0.12f, 0.08f), 3.5f), false);

            Container(root, origin + new Vector3(-12f, 0f, -8f), 90f, new Color(0.20f, 0.28f, 0.24f));
            Container(root, origin + new Vector3(0f, 0f, -9f), 90f, new Color(0.32f, 0.18f, 0.12f));
            Container(root, origin + new Vector3(12f, 0f, -8f), 90f, new Color(0.16f, 0.20f, 0.28f));
            Container(root, origin + new Vector3(-14f, 2.8f, -8f), 90f, new Color(0.28f, 0.24f, 0.14f));

            for (int i = 0; i < 4; i++)
            {
                Geo.Box(root, "HangarCrate", origin + new Vector3(8f + i * 2.2f, 0.5f, 6f), new Vector3(1.5f, 1f, 1.5f), Palette.WoodMat, i * 13f, true);
            }
            Geo.Box(root, "HangarWorkbench", origin + new Vector3(-16f, 0.45f, 4f), new Vector3(6f, 0.9f, 1.4f), Palette.MetalMat, 0f, true);
            Geo.Box(root, "HangarLampBar", origin + new Vector3(0f, 10.8f, 0f), new Vector3(18f, 0.2f, 0.4f), Mat.Emissive(new Color(0.9f, 0.75f, 0.55f), 1.6f), 0f, false);

            World.AddObstacle(origin + new Vector3(0f, 0f, -14f), 22f);
            World.AddObstacle(origin + new Vector3(-22f, 0f, 0f), 8f);
            World.AddObstacle(origin + new Vector3(22f, 0f, 0f), 8f);
            World.AddObstacle(origin + new Vector3(-15f, 0f, 14f), 6f);
            World.AddObstacle(origin + new Vector3(15f, 0f, 14f), 6f);
        }

        private static void HouseA(Transform root, Vector3 origin)
        {
            BuildingShell(root, origin, new Vector3(18f, 7f, 13f), Mat.Solid(new Color(0.27f, 0.24f, 0.21f)), true, false);
            Geo.Box(root, "HouseARoof", origin + new Vector3(0f, 7.4f, 0f), new Vector3(19.6f, 0.6f, 14.6f), Mat.Solid(new Color(0.14f, 0.10f, 0.09f)), 0f, true);
            Geo.Box(root, "HouseAWin1", origin + new Vector3(-6f, 3.2f, 6.6f), new Vector3(2.6f, 1.5f, 0.12f), Mat.Emissive(new Color(0.5f, 0.7f, 1f), 0.9f), 0f, false);
            Geo.Box(root, "HouseAWin2", origin + new Vector3(2f, 3.2f, 6.6f), new Vector3(2.6f, 1.5f, 0.12f), Mat.Emissive(new Color(0.5f, 0.7f, 1f), 0.5f), 0f, false);
            Geo.Box(root, "HouseADoor", origin + new Vector3(6.5f, 1.5f, 6.6f), new Vector3(1.6f, 3f, 0.15f), Palette.WoodMat, 0f, false);
            Geo.Box(root, "HouseAPorch", origin + new Vector3(0f, 0.16f, 7.6f), new Vector3(8f, 0.32f, 3f), Palette.ConcreteMat, 0f, false);
            Geo.Box(root, "HouseAFence", origin + new Vector3(0f, 0f, 12f), new Vector3(24f, 0.1f, 0.1f), Palette.ConcreteMat, 0f, false);
            FenceLine(root, origin + new Vector3(-11f, 0f, 7f), origin + new Vector3(-11f, 0f, 15f), 2.2f);
            FenceLine(root, origin + new Vector3(11f, 0f, 7f), origin + new Vector3(11f, 0f, 15f), 2.2f);

            Geo.Cylinder(root, "HouseAWaterTower", origin + new Vector3(-11f, 3f, -8f), 2.2f, 6f, Palette.RustMat, true);
            Barrel(root, origin + new Vector3(9f, 0f, 9f), false);
            Barrel(root, origin + new Vector3(10.2f, 0f, 7.6f), true);

            World.AddObstacle(origin, 11f);
            World.AddObstacle(origin + new Vector3(0f, 0f, 7.6f), 5f);
        }

        private static void HouseB(Transform root, Vector3 origin)
        {
            BuildingShell(root, origin, new Vector3(14f, 8f, 18f), Mat.Solid(new Color(0.24f, 0.22f, 0.19f)), false, true);
            Geo.Box(root, "HouseBRoof", origin + new Vector3(0f, 8.4f, 0f), new Vector3(15.6f, 0.6f, 19.6f), Mat.Solid(new Color(0.12f, 0.09f, 0.08f)), 0f, true);
            Geo.Box(root, "HouseBWin", origin + new Vector3(-7.2f, 3.6f, 3f), new Vector3(0.12f, 1.8f, 3.4f), Mat.Emissive(new Color(1f, 0.55f, 0.25f), 1.1f), 0f, false);
            Geo.Box(root, "HouseBWin2", origin + new Vector3(-7.2f, 6f, -4f), new Vector3(0.12f, 1.4f, 2.4f), Mat.Emissive(new Color(1f, 0.45f, 0.2f), 0.7f), 0f, false);
            Geo.Box(root, "HouseBDoor", origin + new Vector3(-7.2f, 1.5f, 7f), new Vector3(0.15f, 3f, 1.7f), Palette.WoodMat, 0f, false);
            Geo.Box(root, "HouseBGarage", origin + new Vector3(10f, 2f, -2f), new Vector3(8f, 4f, 9f), Mat.Solid(new Color(0.2f, 0.2f, 0.18f)), 0f, true);
            Geo.Box(root, "HouseBGarageDoor", origin + new Vector3(10f, 1.8f, 2.6f), new Vector3(6.4f, 3.4f, 0.2f), Palette.MetalMat, 0f, false);
            FenceLine(root, origin + new Vector3(-9f, 0f, -10f), origin + new Vector3(-9f, 0f, -3f), 2f);
            FenceLine(root, origin + new Vector3(-9f, 0f, -10f), origin + new Vector3(0f, 0f, -10f), 2f);
            CarWreck(root, origin + new Vector3(4f, 0f, 12f), 24f, CarBlue);
            World.AddObstacle(origin, 10f);
            World.AddObstacle(origin + new Vector3(10f, 0f, -2f), 6f);
        }

        /// <summary>Коробка стен с проёмом (дверью) в одной стене и окнами.</summary>
        private static void BuildingShell(Transform root, Vector3 origin, Vector3 size, Material mat, bool doorNorth, bool doorSouth)
        {
            float halfX = size.x * 0.5f;
            float halfZ = size.z * 0.5f;
            float h = size.y;
            float t = 0.5f;

            Geo.Box(root, "WallNorthL", origin + new Vector3(-halfX * 0.6f, h * 0.5f, halfZ), new Vector3(halfX * 0.8f, h, t), mat, 0f, true);
            Geo.Box(root, "WallNorthR", origin + new Vector3(halfX * 0.6f, h * 0.5f, halfZ), new Vector3(halfX * 0.8f, h, t), mat, 0f, true);
            Geo.Box(root, "WallNorthTop", origin + new Vector3(0f, h - 0.6f, halfZ), new Vector3(halfX * 0.4f, 1.2f, t), mat, 0f, true);
            Geo.Box(root, "WallSouth", origin + new Vector3(0f, h * 0.5f, -halfZ), new Vector3(size.x, h, t), mat, 0f, true);
            Geo.Box(root, "WallWest", origin + new Vector3(-halfX, h * 0.5f, 0f), new Vector3(t, h, size.z), mat, 0f, true);
            Geo.Box(root, "WallEast", origin + new Vector3(halfX, h * 0.5f, 0f), new Vector3(t, h, size.z), mat, 0f, true);
            Geo.Box(root, "Floor", origin + new Vector3(0f, 0.1f, 0f), new Vector3(size.x - 1f, 0.2f, size.z - 1f), Palette.ConcreteMat, 0f, false);

            if (doorSouth)
            {
                Geo.Box(root, "DoorSouthGap", origin + new Vector3(0f, 1.5f, -halfZ + 0.02f), new Vector3(2.2f, 3f, 0.1f), Palette.DarkMetalMat, 0f, false);
            }
            if (doorNorth)
            {
                Geo.Box(root, "StepNorth", origin + new Vector3(0f, 0.15f, halfZ + 1.2f), new Vector3(3f, 0.3f, 2f), Palette.ConcreteMat, 0f, false);
            }
        }

        private static void ContainerYard(Transform root)
        {
            Vector3 origin = new Vector3(24f, 0f, 30f);
            Geo.Box(root, "YardPad", origin + new Vector3(0f, 0.07f, 0f), new Vector3(40f, 0.14f, 24f), Palette.ConcreteMat, 0f, false);
            Container(root, origin + new Vector3(-14f, 0f, -6f), 0f, new Color(0.28f, 0.14f, 0.10f));
            Container(root, origin + new Vector3(0f, 0f, -6f), 0f, new Color(0.14f, 0.19f, 0.24f));
            Container(root, origin + new Vector3(14f, 0f, -6f), 0f, new Color(0.16f, 0.22f, 0.16f));
            Container(root, origin + new Vector3(-7f, 2.8f, -6f), 0f, new Color(0.22f, 0.20f, 0.18f));
            Container(root, origin + new Vector3(7f, 0f, 6f), 90f, new Color(0.24f, 0.22f, 0.12f));
            Geo.Box(root, "YardCrate1", origin + new Vector3(-17f, 0.6f, 7f), new Vector3(1.8f, 1.2f, 1.8f), Palette.WoodMat, 12f, true);
            Geo.Box(root, "YardCrate2", origin + new Vector3(-15f, 1.8f, 7.4f), new Vector3(1.2f, 0.9f, 1.2f), Palette.WoodMat, 33f, true);
        }

        private static void CarWrecks(Transform root)
        {
            CarWreck(root, new Vector3(-30f, 0f, 3.5f), 12f, CarRust);
            CarWreck(root, new Vector3(-14f, 0f, -4f), 190f, CarBlue);
            CarWreck(root, new Vector3(18f, 0f, 4.5f), 8f, CarGrey);
            CarWreck(root, new Vector3(38f, 0f, -3f), 170f, CarRust);
            CarWreck(root, new Vector3(3f, 0f, 32f), 78f, CarGrey);
            CarWreck(root, new Vector3(-3f, 0f, -40f), 95f, CarRust);
            CarWreck(root, new Vector3(-36f, 0f, -22f), 44f, CarBlue);
            CarWreck(root, new Vector3(30f, 0f, -34f), 220f, CarRust);
            CarWreck(root, new Vector3(-66f, 0f, 8f), 12f, CarGrey);
            CarWreck(root, new Vector3(68f, 0f, 20f), 285f, CarBlue);
            CarWreck(root, new Vector3(-24f, 0f, 62f), 190f, CarRust);
        }

        public static void CarWreck(Transform root, Vector3 pos, float rotY, Color color)
        {
            Material body = Mat.Solid(color, 0.15f, 0.25f);
            GameObject car = Geo.Empty(root, "CarWreck", pos);
            car.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            Geo.Box(car.transform, "Body", new Vector3(0f, 0.85f, 0f), new Vector3(4.4f, 0.9f, 2f), body, 0f, true);
            Geo.Box(car.transform, "Cabin", new Vector3(-0.25f, 1.55f, 0f), new Vector3(2.2f, 0.8f, 1.85f), Palette.DarkMetalMat, 0f, true);
            Geo.Box(car.transform, "Glass", new Vector3(-0.25f, 1.6f, 0f), new Vector3(2.24f, 0.55f, 1.5f), Mat.Transparent(new Color(0.05f, 0.08f, 0.09f, 0.7f), false), 0f, false);
            for (int x = -1; x <= 1; x += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                {
                    GameObject wheel = Geo.Cylinder(car.transform, "Wheel", new Vector3(x * 1.45f, 0.45f, z * 1.05f), 0.45f, 0.32f, Palette.DarkMetalMat, false);
                    wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                }
            }
            Geo.Box(car.transform, "RustPatch", new Vector3(1.2f, 1.31f, 0f), new Vector3(1.4f, 0.02f, 1.5f), Palette.RustMat, 0f, false);
            World.AddObstacle(pos, 2.8f);
        }

        public static void Container(Transform root, Vector3 pos, float rotY, Color color)
        {
            Material mat = Mat.Solid(color, 0.25f, 0.35f);
            GameObject c = Geo.Empty(root, "Container", pos);
            c.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            Geo.Box(c.transform, "Body", new Vector3(0f, 1.45f, 0f), new Vector3(12f, 2.7f, 2.6f), mat, 0f, true);
            for (int i = -5; i <= 5; i++)
            {
                Geo.Box(c.transform, "Rib", new Vector3(i * 1.1f, 1.45f, 1.32f), new Vector3(0.18f, 2.6f, 0.1f), Palette.DarkMetalMat, 0f, false);
            }
            Geo.Box(c.transform, "DoorLine", new Vector3(5.9f, 1.45f, 0f), new Vector3(0.1f, 2.5f, 2.4f), Palette.DarkMetalMat, 0f, false);
            World.AddObstacle(pos, 6.4f);
        }

        private static void BarrelField(Transform root)
        {
            Vector3[] positions =
            {
                new Vector3(-40f, 0f, -12f), new Vector3(-38.6f, 0f, -13.2f), new Vector3(-41.4f, 0f, -13.4f),
                new Vector3(22f, 0f, -14f), new Vector3(23.4f, 0f, -13f),
                new Vector3(-20f, 0f, 18f), new Vector3(-18.8f, 0f, 19.4f),
                new Vector3(44f, 0f, 12f), new Vector3(45.2f, 0f, 13f),
                new Vector3(6f, 0f, -18f), new Vector3(7.2f, 0f, -19.2f),
                new Vector3(-72f, 0f, 34f), new Vector3(-70.5f, 0f, 35f),
                new Vector3(74f, 0f, -30f), new Vector3(75.4f, 0f, -31f)
            };
            for (int i = 0; i < positions.Length; i++)
            {
                Barrel(root, positions[i], i % 5 == 0);
            }
        }

        public static void Barrel(Transform root, Vector3 pos, bool burning)
        {
            Color c = burning ? new Color(0.20f, 0.13f, 0.09f) : (Random.value > 0.5f ? new Color(0.28f, 0.16f, 0.10f) : new Color(0.18f, 0.22f, 0.20f));
            Geo.Cylinder(root, burning ? "BurningBarrel" : "Barrel", pos + Vector3.up * 0.55f, 0.42f, 1.1f, Mat.Solid(c, 0.2f, 0.35f), true);
            Geo.Cylinder(root, "BarrelRim", pos + Vector3.up * 1.06f, 0.44f, 0.08f, Palette.RustMat, false);
            if (burning)
            {
                GameObject flame = Geo.Box(root, "Flame", pos + Vector3.up * 1.35f, new Vector3(0.55f, 0.7f, 0.55f), Mat.Emissive(new Color(1f, 0.35f, 0.08f), 3.5f), 0f, false);
                flame.transform.rotation = Quaternion.Euler(0f, 45f, 0f);
                LightingSetup.Point(root, "BarrelLight", pos + Vector3.up * 2f, new Color(1f, 0.45f, 0.12f), 3.2f, 12f, true, pos.x);
            }
        }

        private static void Debris(Transform root)
        {
            Geo.Box(root, "Pallet1", new Vector3(-34f, 0.1f, 24f), new Vector3(1.8f, 0.2f, 1.2f), Palette.WoodMat, 22f, true);
            Geo.Box(root, "Pallet2", new Vector3(-33f, 0.4f, 24.4f), new Vector3(1.8f, 0.2f, 1.2f), Palette.WoodMat, 40f, true);
            Geo.Box(root, "Crate1", new Vector3(-45f, 0.5f, -40f), new Vector3(1.2f, 1f, 1.2f), Palette.WoodMat, 10f, true);
            Geo.Box(root, "Crate2", new Vector3(48f, 0.5f, 26f), new Vector3(1.4f, 1f, 1.4f), Palette.WoodMat, 35f, true);
            Geo.Cylinder(root, "Pipe1", new Vector3(20f, 0.3f, 44f), 0.35f, 7f, Palette.RustMat, true).transform.rotation = Quaternion.Euler(90f, 20f, 0f);
            Geo.Cylinder(root, "Pipe2", new Vector3(-50f, 0.3f, -20f), 0.35f, 5f, Palette.RustMat, true).transform.rotation = Quaternion.Euler(90f, 60f, 0f);
            Geo.Cylinder(root, "Tire1", new Vector3(-8f, 0.35f, 50f), 0.55f, 0.35f, Palette.DarkMetalMat, true);
            Geo.Cylinder(root, "Tire2", new Vector3(-9f, 0.35f, 51f), 0.55f, 0.35f, Palette.DarkMetalMat, true);
            Geo.Box(root, "Rubble1", new Vector3(84f, 0.3f, -70f), new Vector3(4f, 0.6f, 3f), Palette.ConcreteMat, 15f, true);
            Geo.Box(root, "Rubble2", new Vector3(-80f, 0.4f, -80f), new Vector3(5f, 0.8f, 3.5f), Palette.ConcreteMat, 40f, true);
        }

        private static void TruckPad(Transform root)
        {
            World.TruckPosition = new Vector3(0f, 0f, 6f);
            World.TruckZoneCenter = new V2(0f, 6f);
            World.TruckZoneRadius = 6.5f;
            Geo.Box(root, "TruckPad", new Vector3(0f, 0.09f, 6f), new Vector3(22f, 0.18f, 16f), Palette.ConcreteMat, 0f, false);
            Geo.Box(root, "TruckPadStripe", new Vector3(0f, 0.19f, 13.6f), new Vector3(22f, 0.02f, 0.5f), Mat.Emissive(new Color(0.9f, 0.75f, 0.2f), 1f), 0f, false);
        }

        private static void BuildSpawnPoints()
        {
            for (int i = 0; i < 28; i++)
            {
                float angle = i * (360f / 28f) + 7f;
                float radius = 82f + (i % 3) * 4f;
                Vector3 p = new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad) * radius, 0f, Mathf.Sin(angle * Mathf.Deg2Rad) * radius);
                AddSpawnIfFree(p);
            }
            AddSpawnIfFree(new Vector3(-30f, 0f, -30f));
            AddSpawnIfFree(new Vector3(30f, 0f, -20f));
            AddSpawnIfFree(new Vector3(-30f, 0f, 30f));
            AddSpawnIfFree(new Vector3(30f, 0f, 22f));
            AddSpawnIfFree(new Vector3(-80f, 0f, -60f));
            AddSpawnIfFree(new Vector3(80f, 0f, -20f));
            AddSpawnIfFree(new Vector3(0f, 0f, -70f));
            AddSpawnIfFree(new Vector3(0f, 0f, 60f));
        }

        private static void AddSpawnIfFree(Vector3 p)
        {
            if (!World.InsidePlayable(p)) return;
            for (int i = 0; i < World.Obstacles.Count; i++)
            {
                Obstacle o = World.Obstacles[i];
                if (V2.Distance(new V2(p.x, p.z), o.Center) < o.Radius + 2.5f) return;
            }
            World.SpawnPoints.Add(p);
        }

        private static void BuildLootSpots()
        {
            World.LootSpots.Add(new Vector3(-58f, 0f, -44f));
            World.LootSpots.Add(new Vector3(-48f, 0f, -60f));
            World.LootSpots.Add(new Vector3(52f, 0f, -48f));
            World.LootSpots.Add(new Vector3(60f, 0f, -68f));
            World.LootSpots.Add(new Vector3(-48f, 0f, 58f));
            World.LootSpots.Add(new Vector3(-62f, 0f, 46f));
            World.LootSpots.Add(new Vector3(52f, 0f, 54f));
            World.LootSpots.Add(new Vector3(66f, 0f, 44f));
            World.LootSpots.Add(new Vector3(22f, 0f, 30f));
            World.LootSpots.Add(new Vector3(-24f, 0f, 14f));
            World.LootSpots.Add(new Vector3(14f, 0f, -22f));
            World.LootSpots.Add(new Vector3(-18f, 0f, -52f));
        }
    }
}
