using System;

namespace ZombieCore
{
    public enum DamageType
    {
        Bullet,
        Fire,
        Explosion,
        Melee,
        Sludge
    }

    public struct DamageInfo
    {
        public float Amount;
        public DamageType Type;
        public bool BypassArmor;

        public static DamageInfo Of(float amount, DamageType type, bool bypassArmor = false)
        {
            DamageInfo d;
            d.Amount = amount < 0f ? 0f : amount;
            d.Type = type;
            d.BypassArmor = bypassArmor;
            return d;
        }
    }

    public struct DamageReport
    {
        public float HealthLost;
        public float ArmorLost;
        public bool Killed;
        public DamageType Type;

        public bool AnyDamage
        {
            get { return HealthLost > 0f || ArmorLost > 0f; }
        }
    }

    /// <summary>Здоровье и броня. Броня гасит часть урона, пока не кончится.</summary>
    public sealed class HealthPool
    {
        public float MaxHealth { get; private set; }
        public float Health { get; private set; }
        public float MaxArmor { get; private set; }
        public float Armor { get; private set; }

        /// <summary>Доля урона, которую забирает броня (0..1).</summary>
        public float ArmorAbsorb = 0.65f;

        public bool Invulnerable;

        public HealthPool(float maxHealth, float maxArmor = 0f)
        {
            MaxHealth = Math.Max(1f, maxHealth);
            Health = MaxHealth;
            MaxArmor = Math.Max(0f, maxArmor);
            Armor = MaxArmor;
        }

        public bool IsDead
        {
            get { return Health <= 0f; }
        }

        public float Health01
        {
            get { return MathC.Clamp01(Health / MaxHealth); }
        }

        public float Armor01
        {
            get { return MaxArmor <= 0f ? 0f : MathC.Clamp01(Armor / MaxArmor); }
        }

        public DamageReport Apply(DamageInfo info)
        {
            DamageReport report = new DamageReport();
            report.Type = info.Type;
            if (IsDead || Invulnerable || info.Amount <= 0f) return report;

            float remaining = info.Amount;
            if (!info.BypassArmor && Armor > 0f && ArmorAbsorb > 0f)
            {
                float wanted = remaining * MathC.Clamp01(ArmorAbsorb);
                float absorbed = Math.Min(wanted, Armor);
                Armor -= absorbed;
                remaining -= absorbed;
                report.ArmorLost = absorbed;
            }

            float before = Health;
            Health = Math.Max(0f, Health - remaining);
            report.HealthLost = before - Health;
            report.Killed = before > 0f && Health <= 0f;
            return report;
        }

        public void Heal(float amount)
        {
            if (amount <= 0f) return;
            Health = Math.Min(MaxHealth, Health + amount);
        }

        public void AddArmor(float amount)
        {
            if (amount <= 0f) return;
            MaxArmor = Math.Max(MaxArmor, Math.Min(MaxArmor + amount, 400f));
            Armor = Math.Min(MaxArmor, Armor + amount);
        }

        public void EnsureMaxArmor(float maxArmor)
        {
            if (maxArmor <= MaxArmor) return;
            MaxArmor = maxArmor;
            Armor = Math.Max(Armor, MaxArmor * 0.35f);
            Armor = Math.Min(Armor, MaxArmor);
        }

        public void SetMaxHealth(float maxHealth, bool healDelta = false)
        {
            maxHealth = Math.Max(1f, maxHealth);
            float delta = maxHealth - MaxHealth;
            MaxHealth = maxHealth;
            if (healDelta && delta > 0f) Health += delta;
            Health = MathC.Clamp(Health, 0f, MaxHealth);
        }

        public void SetHealth(float health)
        {
            Health = MathC.Clamp(health, 0f, MaxHealth);
        }

        public void Restore()
        {
            Health = MaxHealth;
            Armor = MaxArmor;
        }
    }
}
