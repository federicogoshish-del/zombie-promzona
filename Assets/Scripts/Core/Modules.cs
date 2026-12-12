using System;
using System.Collections.Generic;

namespace ZombieCore
{
    public enum ModuleKind
    {
        None = 0,
        Ricochet = 1,
        Explosive = 2,
        Incendiary = 3,
        Spiral = 4
    }

    public static class ModuleCatalog
    {
        public static readonly ModuleKind[] All =
        {
            ModuleKind.Ricochet,
            ModuleKind.Explosive,
            ModuleKind.Incendiary,
            ModuleKind.Spiral
        };

        public static string Name(ModuleKind kind)
        {
            switch (kind)
            {
                case ModuleKind.Ricochet: return "Рикошет";
                case ModuleKind.Explosive: return "Взрывной снаряд";
                case ModuleKind.Incendiary: return "Поджигание";
                case ModuleKind.Spiral: return "Спираль";
                default: return "Нет";
            }
        }

        public static string Description(ModuleKind kind)
        {
            switch (kind)
            {
                case ModuleKind.Ricochet:
                    return "Пули отскакивают от стен и врагов (+2 отскока, урон ниже).";
                case ModuleKind.Explosive:
                    return "Пули взрываются в точке попадания.";
                case ModuleKind.Incendiary:
                    return "Пули поджигают цель, огонь наносит урон со временем.";
                case ModuleKind.Spiral:
                    return "Два дополнительных снаряда выходят по спирали вокруг игрока.";
                default:
                    return string.Empty;
            }
        }
    }

    /// <summary>Собранная комбинация из двух-трёх модулей.</summary>
    public sealed class ModuleLoadout
    {
        public const int MaxSlots = 3;

        private readonly List<ModuleKind> _slots = new List<ModuleKind>(MaxSlots);

        public IReadOnlyList<ModuleKind> Slots
        {
            get { return _slots; }
        }

        public int Count
        {
            get { return _slots.Count; }
        }

        public bool IsFull
        {
            get { return _slots.Count >= MaxSlots; }
        }

        public bool Has(ModuleKind kind)
        {
            return _slots.Contains(kind);
        }

        public bool Add(ModuleKind kind)
        {
            if (kind == ModuleKind.None) return false;
            if (_slots.Count >= MaxSlots) return false;
            if (_slots.Contains(kind)) return false;
            _slots.Add(kind);
            return true;
        }

        public bool Remove(ModuleKind kind)
        {
            return _slots.Remove(kind);
        }

        public void Clear()
        {
            _slots.Clear();
        }
    }

    public struct ProjectileSpec
    {
        public float Damage;
        public float Speed;
        public float Lifetime;
        public float Radius;
        public int Bounces;
        public float ExplosionRadius;
        public float ExplosionDamage;
        public float BurnDps;
        public float BurnSeconds;
        public bool Spiral;
        public bool ExplodeOnBounce;
        public bool ExplosionIgnites;
        public bool IsExplosive
        {
            get { return ExplosionRadius > 0f; }
        }
        public bool Ignites
        {
            get { return BurnDps > 0f && BurnSeconds > 0f; }
        }
    }

    public sealed class ShotPattern
    {
        public ProjectileSpec[] Shots = new ProjectileSpec[0];
        public float[] AnglesDeg = new float[0];
        public float Recoil;
        public float SpreadDeg;
        public float DamageScale = 1f;

        public int Count
        {
            get { return Shots.Length; }
        }
    }

    /// <summary>Строит выстрел с учётом модулей и случайного разброса. Чистая логика.</summary>
    public static class ModuleCombiner
    {
        public const int SpiralArms = 2;
        public const int RicochetBounces = 2;

        public static ShotPattern Build(WeaponDefinition weapon, ModuleLoadout modules, Rng rng)
        {
            if (weapon == null) throw new ArgumentNullException("weapon");
            if (modules == null) modules = new ModuleLoadout();
            if (rng == null) rng = new Rng(1);

            bool ricochet = modules.Has(ModuleKind.Ricochet);
            bool explosive = modules.Has(ModuleKind.Explosive);
            bool incendiary = modules.Has(ModuleKind.Incendiary);
            bool spiral = modules.Has(ModuleKind.Spiral);

            float damage = weapon.Damage;
            int count = weapon.Pellets;
            float spread = weapon.SpreadDeg;
            int bounces = 0;
            float explosionRadius = 0f;
            float explosionDamage = 0f;
            float burnDps = 0f;
            float burnSeconds = 0f;

            if (ricochet)
            {
                bounces += RicochetBounces;
                damage *= 0.85f;
                if (spiral) bounces += 1;
            }

            if (explosive)
            {
                explosionRadius = 2.7f;
                explosionDamage = weapon.Damage * 0.65f;
                damage *= 0.8f;
            }

            if (incendiary)
            {
                burnDps = Math.Max(2f, weapon.Damage * 0.4f);
                burnSeconds = 3f;
                damage *= 0.9f;
            }

            if (spiral)
            {
                count += SpiralArms;
                spread = 0f;
            }

            int bouncesPer = bounces;
            float lifetime = weapon.ProjectileSpeed <= 0f ? 1f : weapon.Range / weapon.ProjectileSpeed;

            ProjectileSpec[] shots = new ProjectileSpec[Math.Max(1, count)];
            float[] angles = new float[shots.Length];
            for (int i = 0; i < shots.Length; i++)
            {
                ProjectileSpec spec = new ProjectileSpec();
                spec.Damage = damage;
                spec.Speed = weapon.ProjectileSpeed;
                spec.Lifetime = Math.Max(0.15f, lifetime);
                spec.Radius = 0.11f;
                spec.Bounces = bouncesPer;
                spec.ExplosionRadius = explosionRadius;
                spec.ExplosionDamage = explosionDamage;
                spec.BurnDps = burnDps;
                spec.BurnSeconds = burnSeconds;
                spec.Spiral = spiral;
                spec.ExplodeOnBounce = ricochet && explosive;
                spec.ExplosionIgnites = explosive && incendiary;
                shots[i] = spec;

                if (count == 1)
                {
                    angles[i] = rng.Range(-spread * 0.5f, spread * 0.5f);
                }
                else if (spiral)
                {
                    angles[i] = 360f / shots.Length * i;
                }
                else
                {
                    angles[i] = rng.Range(-spread * 0.5f, spread * 0.5f);
                }
            }

            ShotPattern pattern = new ShotPattern();
            pattern.Shots = shots;
            pattern.AnglesDeg = angles;
            pattern.SpreadDeg = spread;
            pattern.Recoil = weapon.Recoil * Math.Max(1, shots.Length * 0.55f);
            pattern.DamageScale = weapon.Damage <= 0f ? 1f : damage / weapon.Damage;
            return pattern;
        }

        /// <summary>Суммарный урон одного выстрела, полезно для интерфейса и тестов.</summary>
        public static float TotalDamage(ShotPattern pattern)
        {
            if (pattern == null) return 0f;
            float sum = 0f;
            for (int i = 0; i < pattern.Shots.Length; i++) sum += pattern.Shots[i].Damage;
            return sum;
        }
    }

    /// <summary>Траектория снаряда «спираль»: растёт радиус, угол крутится.</summary>
    public struct SpiralPath
    {
        public float AngleDeg;
        public float Radius;
        public float AngularSpeedDeg;
        public float OutwardSpeed;

        public static SpiralPath Create(float radius, float angleDeg, bool reverse)
        {
            SpiralPath p;
            p.Radius = radius;
            p.AngleDeg = angleDeg;
            p.AngularSpeedDeg = reverse ? -240f : 240f;
            p.OutwardSpeed = 9f;
            return p;
        }

        public V2 Step(float dt, float maxRadius)
        {
            Radius = MathC.Clamp(Radius + OutwardSpeed * dt, 0f, maxRadius);
            AngleDeg = MathC.WrapDegrees(AngleDeg + AngularSpeedDeg * dt);
            return V2.FromAngle(AngleDeg) * Radius;
        }
    }
}
