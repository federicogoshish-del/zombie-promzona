using System.Collections.Generic;
using UnityEngine;
using ZombieCore;

namespace ZombieGame
{
    /// <summary>Общие данные карты: препятствия, точки появления, грузовик, границы.</summary>
    public static class World
    {
        public const float HalfSize = 100f;
        public const float PlayableHalf = 96f;

        public static readonly List<Obstacle> Obstacles = new List<Obstacle>(64);
        public static readonly List<Vector3> SpawnPoints = new List<Vector3>(32);
        public static readonly List<Vector3> LootSpots = new List<Vector3>(12);

        public static Vector3 TruckPosition = Vector3.zero;
        public static V2 TruckZoneCenter = V2.Zero;
        public static float TruckZoneRadius = 5f;

        public static void Reset()
        {
            Obstacles.Clear();
            SpawnPoints.Clear();
            LootSpots.Clear();
            TruckPosition = Vector3.zero;
            TruckZoneCenter = V2.Zero;
            TruckZoneRadius = 5f;
        }

        public static void AddObstacle(Vector3 center, float radius)
        {
            Obstacles.Add(new Obstacle(new V2(center.x, center.z), radius));
        }

        public static TruckSafeZone TruckSafe
        {
            get { return new TruckSafeZone(TruckZoneCenter, TruckZoneRadius); }
        }

        public static bool InsidePlayable(Vector3 p)
        {
            return Mathf.Abs(p.x) <= PlayableHalf && Mathf.Abs(p.z) <= PlayableHalf;
        }
    }
}
