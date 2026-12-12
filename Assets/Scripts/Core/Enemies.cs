using System;
using System.Collections.Generic;

namespace ZombieCore
{
    public enum EnemyKind
    {
        Walker = 0,
        Runner = 1,
        Brute = 2,
        Boss = 3
    }

    public sealed class EnemyDefinition
    {
        public EnemyKind Kind;
        public string Name;
        public float Health;
        public float Speed;
        public float Radius;
        public float Height;
        public float ContactDamage;
        public float AttackInterval;
        public float AttackRange;
        public float ScoreValue;
        public float Mass;
        public float FlankChance;
    }

    public static class EnemyCatalog
    {
        public static EnemyDefinition Get(EnemyKind kind)
        {
            EnemyDefinition d = new EnemyDefinition();
            d.Kind = kind;
            switch (kind)
            {
                case EnemyKind.Runner:
                    d.Name = "Бегун";
                    d.Health = 46f;
                    d.Speed = 6.1f;
                    d.Radius = 0.32f;
                    d.Height = 1.7f;
                    d.ContactDamage = 9f;
                    d.AttackInterval = 0.9f;
                    d.AttackRange = 1.25f;
                    d.ScoreValue = 25f;
                    d.Mass = 0.8f;
                    d.FlankChance = 0.62f;
                    break;
                case EnemyKind.Brute:
                    d.Name = "Громила";
                    d.Health = 260f;
                    d.Speed = 2.1f;
                    d.Radius = 0.72f;
                    d.Height = 2.9f;
                    d.ContactDamage = 24f;
                    d.AttackInterval = 1.6f;
                    d.AttackRange = 1.9f;
                    d.ScoreValue = 90f;
                    d.Mass = 2.6f;
                    d.FlankChance = 0.1f;
                    break;
                case EnemyKind.Boss:
                    d.Name = "Мясник";
                    d.Health = 2600f;
                    d.Speed = 3.15f;
                    d.Radius = 1.45f;
                    d.Height = 4.6f;
                    d.ContactDamage = 34f;
                    d.AttackInterval = 2.2f;
                    d.AttackRange = 4.2f;
                    d.ScoreValue = 600f;
                    d.Mass = 12f;
                    d.FlankChance = 0f;
                    break;
                default:
                    d.Name = "Ходок";
                    d.Health = 68f;
                    d.Speed = 2.65f;
                    d.Radius = 0.36f;
                    d.Height = 1.85f;
                    d.ContactDamage = 11f;
                    d.AttackInterval = 1.2f;
                    d.AttackRange = 1.45f;
                    d.ScoreValue = 15f;
                    d.Mass = 1f;
                    d.FlankChance = 0.25f;
                    break;
            }
            return d;
        }

        public static EnemyDefinition Boss
        {
            get { return Get(EnemyKind.Boss); }
        }
    }

    public struct Obstacle
    {
        public V2 Center;
        public float Radius;

        public Obstacle(V2 center, float radius)
        {
            Center = center;
            Radius = radius;
        }
    }

    public struct SteeringInput
    {
        public V2 Position;
        public V2 Target;
        public float Radius;
        public float Speed;
        public float FlankChance;
        public float Seed;
    }

    /// <summary>Рулевое поведение: погоня, обход препятствий, расталкивание, фланг.</summary>
    public static class Steering
    {
        public const float FlankDistance = 9f;

        public static V2 Seek(SteeringInput input, IReadOnlyList<Obstacle> obstacles)
        {
            V2 toTarget = input.Target - input.Position;
            float distance = toTarget.Magnitude;
            if (distance < 0.0001f) return V2.Zero;
            V2 desired = toTarget / distance;

            if (obstacles != null && obstacles.Count > 0)
            {
                desired = AvoidObstacles(input.Position, desired, obstacles);
            }

            return desired.Normalized;
        }

        public static V2 FlankOffset(SteeringInput input)
        {
            if (input.FlankChance <= 0f) return V2.Zero;
            float side = input.Seed % 2f < 1f ? 1f : -1f;
            V2 toTarget = (input.Target - input.Position).Normalized;
            V2 right = new V2(-toTarget.Z, toTarget.X);
            float strength = MathC.Clamp01((FlankDistance * 3f - V2.Distance(input.Position, input.Target)) / (FlankDistance * 3f));
            return right * (side * input.FlankChance * strength * 0.65f);
        }

        public static V2 AvoidObstacles(V2 position, V2 desired, IReadOnlyList<Obstacle> obstacles)
        {
            V2 result = desired;
            for (int i = 0; i < obstacles.Count; i++)
            {
                Obstacle o = obstacles[i];
                V2 diff = position - o.Center;
                float dist = diff.Magnitude;
                float safe = o.Radius + 0.9f;
                if (dist > safe + 2.4f || dist < 0.0001f) continue;
                float weight = (safe + 2.4f - dist) / 2.4f;
                result = result + diff.Normalized * (weight * 1.6f);
            }
            return result;
        }

        public static V2 Separate(V2 position, float radius, IReadOnlyList<Obstacle> others)
        {
            if (others == null) return V2.Zero;
            V2 push = V2.Zero;
            for (int i = 0; i < others.Count; i++)
            {
                Obstacle o = others[i];
                V2 diff = position - o.Center;
                float dist = diff.Magnitude;
                float min = radius + o.Radius;
                if (dist < 0.0001f || dist >= min) continue;
                float overlap = (min - dist) / min;
                push = push + diff.Normalized * (overlap * 1.4f);
            }
            return push;
        }
    }

    /// <summary>Атаки босса: удар по площади и веер снарядов.</summary>
    public static class BossAttacks
    {
        public const float SlamRadius = 5f;
        public const float SlamDamage = 32f;
        public const float SlamWindup = 0.85f;
        public const float SlamCooldown = 3.6f;

        public const int FanProjectiles = 9;
        public const float FanAngleStep = 13f;
        public const float FanDamage = 14f;
        public const float FanSpeed = 16f;
        public const float FanCooldown = 4.4f;
        public const float FanWindup = 0.7f;

        public static bool InSlamRange(V2 boss, V2 player)
        {
            return V2.Distance(boss, player) <= SlamRadius;
        }

        public static float SlamDamageAt(V2 center, V2 player)
        {
            float dist = V2.Distance(center, player);
            if (dist > SlamRadius) return 0f;
            float falloff = 1f - 0.5f * MathC.Clamp01(dist / SlamRadius);
            return SlamDamage * falloff;
        }

        public static float[] FanAngles(V2 boss, V2 player)
        {
            V2 dir = (player - boss).Normalized;
            float baseAngle = dir.ToAngleDegrees();
            float[] angles = new float[FanProjectiles];
            float half = (FanProjectiles - 1) * 0.5f;
            for (int i = 0; i < FanProjectiles; i++)
            {
                angles[i] = baseAngle + (i - half) * FanAngleStep;
            }
            return angles;
        }

        public static float SpeedMultiplierForPhase(float health01)
        {
            return health01 <= 0.5f ? 1.22f : 1f;
        }
    }

    /// <summary>Ожог от стрел: тикающий урон, накладывается повторно.</summary>
    public struct BurnState
    {
        public float Dps;
        public float Remaining;
        public float TickTimer;

        public static BurnState Start(float dps, float seconds)
        {
            BurnState b;
            b.Dps = Math.Max(1f, dps);
            b.Remaining = Math.Max(0.1f, seconds);
            b.TickTimer = 0.35f;
            return b;
        }

        public float Step(float dt)
        {
            if (Remaining <= 0f || dt <= 0f) return 0f;
            float used = Math.Min(dt, Remaining);
            Remaining -= used;
            return Dps * used;
        }
    }
}
