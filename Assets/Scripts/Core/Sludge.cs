using System;

namespace ZombieCore
{
    public struct TruckSafeZone
    {
        public V2 Center;
        public float Radius;

        public TruckSafeZone(V2 center, float radius)
        {
            Center = center;
            Radius = radius;
        }

        public bool Contains(V2 point)
        {
            return V2.Distance(Center, point) <= Radius;
        }
    }

    /// <summary>Жижа ползёт от краёв карты к центру. Внутри — урон в секунду.</summary>
    public sealed class SludgeField
    {
        public readonly float HalfSizeX;
        public readonly float HalfSizeZ;

        public float SpreadSpeed;
        public float DamagePerSecond;
        public float InitialEdge;
        public float Elapsed { get; private set; }
        public bool Paused;

        public SludgeField(float halfSizeX = 100f, float halfSizeZ = 100f, float spreadSpeed = 0.42f, float damagePerSecond = 11f, float initialEdge = 4f)
        {
            HalfSizeX = Math.Max(1f, halfSizeX);
            HalfSizeZ = Math.Max(1f, halfSizeZ);
            SpreadSpeed = Math.Max(0.01f, spreadSpeed);
            DamagePerSecond = Math.Max(0f, damagePerSecond);
            InitialEdge = Math.Max(0f, initialEdge);
        }

        public float SafeHalfSize
        {
            get { return Math.Max(0f, Math.Min(HalfSizeX, HalfSizeZ) - InitialEdge - Elapsed * SpreadSpeed); }
        }

        /// <summary>Доля карты, уже залитая жижей (0..1).</summary>
        public float Progress01
        {
            get { return 1f - MathC.Clamp01(SafeHalfSize / Math.Min(HalfSizeX, HalfSizeZ)); }
        }

        public float SecondsToFullCoverage
        {
            get { return Math.Min(HalfSizeX, HalfSizeZ) / SpreadSpeed; }
        }

        public float SecondsRemaining
        {
            get { return Math.Max(0f, SecondsToFullCoverage - Elapsed); }
        }

        public void Step(float dt)
        {
            if (Paused || dt <= 0f) return;
            Elapsed += dt;
        }

        public void Reset()
        {
            Elapsed = 0f;
        }

        /// <summary>Внутри жижи (без учёта безопасной зоны грузовика).</summary>
        public bool IsInside(V2 point)
        {
            float safe = SafeHalfSize;
            return Math.Abs(point.X) > safe || Math.Abs(point.Z) > safe;
        }

        public bool IsSafeForPlayer(V2 point, TruckSafeZone truck)
        {
            if (truck.Contains(point)) return true;
            return !IsInside(point);
        }

        public float DamageFor(float dt)
        {
            return DamagePerSecond * Math.Max(0f, dt);
        }

        /// <summary>Через сколько секунд жижа накроет точку.</summary>
        public float SecondsUntilCovered(V2 point)
        {
            float nx = Math.Abs(point.X) / HalfSizeX;
            float nz = Math.Abs(point.Z) / HalfSizeZ;
            float normalized = Math.Max(nx, nz);
            float total = ((1f - normalized) * Math.Min(HalfSizeX, HalfSizeZ) - InitialEdge) / SpreadSpeed;
            return Math.Max(0f, total - Elapsed);
        }

        /// <summary>Глубина жижи в точке: 0 — сухо, 1 — далеко в жиже.</summary>
        public float DepthAt(V2 point)
        {
            float safe = SafeHalfSize;
            float overX = Math.Abs(point.X) - safe;
            float overZ = Math.Abs(point.Z) - safe;
            float over = Math.Max(overX, overZ);
            if (over <= 0f) return 0f;
            return MathC.Clamp01(over / 6f);
        }
    }
}
