using System;

namespace ZombieCore
{
    public enum WeaponKind
    {
        Pistol = 0,
        Shotgun = 1,
        Rifle = 2,
        Flamethrower = 3
    }

    public sealed class WeaponDefinition
    {
        public WeaponKind Kind;
        public string Name;
        public string AmmoName;
        public float Damage;
        public int Pellets;
        public float FireInterval;
        public float SpreadDeg;
        public float ReloadTime;
        public int MagazineSize;
        public int StartReserve;
        public int MaxReserve;
        public int AmmoPickup;
        public float ProjectileSpeed;
        public float Range;
        public float Recoil;
        public float Knockback;

        public float DamagePerSecond
        {
            get
            {
                if (FireInterval <= 0f) return 0f;
                return Pellets * Damage / FireInterval;
            }
        }
    }

    public static class WeaponCatalog
    {
        public static readonly WeaponKind[] Order =
        {
            WeaponKind.Pistol,
            WeaponKind.Shotgun,
            WeaponKind.Rifle,
            WeaponKind.Flamethrower
        };

        public static string DisplayName(WeaponKind kind)
        {
            return Get(kind).Name;
        }

        public static WeaponDefinition Get(WeaponKind kind)
        {
            WeaponDefinition d = new WeaponDefinition();
            d.Kind = kind;
            switch (kind)
            {
                case WeaponKind.Shotgun:
                    d.Name = "Дробовик";
                    d.AmmoName = "Картечь";
                    d.Damage = 9.5f;
                    d.Pellets = 8;
                    d.FireInterval = 0.85f;
                    d.SpreadDeg = 9f;
                    d.ReloadTime = 2.1f;
                    d.MagazineSize = 6;
                    d.StartReserve = 36;
                    d.MaxReserve = 72;
                    d.AmmoPickup = 12;
                    d.ProjectileSpeed = 78f;
                    d.Range = 34f;
                    d.Recoil = 3.4f;
                    d.Knockback = 4.5f;
                    break;
                case WeaponKind.Rifle:
                    d.Name = "Автомат";
                    d.AmmoName = "5.56";
                    d.Damage = 12f;
                    d.Pellets = 1;
                    d.FireInterval = 0.1f;
                    d.SpreadDeg = 3.4f;
                    d.ReloadTime = 1.8f;
                    d.MagazineSize = 30;
                    d.StartReserve = 210;
                    d.MaxReserve = 420;
                    d.AmmoPickup = 60;
                    d.ProjectileSpeed = 110f;
                    d.Range = 72f;
                    d.Recoil = 0.45f;
                    d.Knockback = 1.2f;
                    break;
                case WeaponKind.Flamethrower:
                    d.Name = "Огнемёт";
                    d.AmmoName = "Топливо";
                    d.Damage = 2.4f;
                    d.Pellets = 1;
                    d.FireInterval = 0.05f;
                    d.SpreadDeg = 8f;
                    d.ReloadTime = 2.6f;
                    d.MagazineSize = 90;
                    d.StartReserve = 270;
                    d.MaxReserve = 540;
                    d.AmmoPickup = 90;
                    d.ProjectileSpeed = 24f;
                    d.Range = 9.5f;
                    d.Recoil = 0.18f;
                    d.Knockback = 0.25f;
                    break;
                default:
                    d.Name = "Пистолет";
                    d.AmmoName = "9 мм";
                    d.Damage = 17f;
                    d.Pellets = 1;
                    d.FireInterval = 0.28f;
                    d.SpreadDeg = 1.6f;
                    d.ReloadTime = 1.15f;
                    d.MagazineSize = 12;
                    d.StartReserve = 120;
                    d.MaxReserve = 240;
                    d.AmmoPickup = 24;
                    d.ProjectileSpeed = 95f;
                    d.Range = 60f;
                    d.Recoil = 0.7f;
                    d.Knockback = 1.8f;
                    break;
            }
            return d;
        }
    }

    /// <summary>Состояние одного оружия: магазин, запас, перезарядка, темп стрельбы.</summary>
    public sealed class WeaponRuntime
    {
        public readonly WeaponDefinition Definition;

        public float Cooldown { get; private set; }
        public float ReloadRemaining { get; private set; }
        public bool IsReloading { get; private set; }
        public int Magazine { get; private set; }
        public int Reserve { get; private set; }

        public WeaponRuntime(WeaponDefinition definition, int magazine = -1, int reserve = -1)
        {
            Definition = definition;
            Magazine = magazine < 0 ? definition.MagazineSize : Math.Min(magazine, definition.MagazineSize);
            Reserve = reserve < 0 ? definition.StartReserve : Math.Min(reserve, definition.MaxReserve);
        }

        public float ReloadProgress01
        {
            get
            {
                if (!IsReloading || Definition.ReloadTime <= 0f) return 0f;
                return MathC.Clamp01(1f - ReloadRemaining / Definition.ReloadTime);
            }
        }

        public bool CanFire
        {
            get { return !IsReloading && Cooldown <= 0f && Magazine > 0; }
        }

        /// <summary>Стреляет, если можно. Возвращает число дробин, иначе 0.</summary>
        public int TryFire()
        {
            if (!CanFire) return 0;
            Magazine--;
            Cooldown = Definition.FireInterval;
            return Definition.Pellets;
        }

        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            if (Cooldown > 0f) Cooldown = Math.Max(0f, Cooldown - dt);
            if (IsReloading)
            {
                ReloadRemaining -= dt;
                if (ReloadRemaining <= 0f)
                {
                    IsReloading = false;
                    ReloadRemaining = 0f;
                    int need = Definition.MagazineSize - Magazine;
                    int take = Math.Min(need, Reserve);
                    Magazine += take;
                    Reserve -= take;
                }
            }
        }

        public bool BeginReload()
        {
            if (IsReloading) return false;
            if (Magazine >= Definition.MagazineSize) return false;
            if (Reserve <= 0) return false;
            IsReloading = true;
            ReloadRemaining = Definition.ReloadTime;
            return true;
        }

        public int AddAmmo(int amount)
        {
            if (amount <= 0) return 0;
            int space = Definition.MaxReserve - Reserve;
            int add = Math.Min(space, amount);
            Reserve += add;
            return add;
        }

        public void RefillMagazine()
        {
            int need = Definition.MagazineSize - Magazine;
            int take = Math.Min(need, Reserve);
            Magazine += take;
            Reserve -= take;
        }

        public void RefillAll()
        {
            Reserve = Definition.MaxReserve;
            Magazine = Definition.MagazineSize;
            IsReloading = false;
            ReloadRemaining = 0f;
            Cooldown = 0f;
        }

        public void Reset()
        {
            Magazine = Definition.MagazineSize;
            Reserve = Definition.StartReserve;
            IsReloading = false;
            ReloadRemaining = 0f;
            Cooldown = 0f;
        }
    }

    /// <summary>Набор из четырёх оружий, переключение и общий тик.</summary>
    public sealed class Loadout
    {
        public readonly WeaponRuntime[] Weapons;
        public WeaponKind Active { get; private set; }

        public Loadout()
        {
            Weapons = new WeaponRuntime[WeaponCatalog.Order.Length];
            for (int i = 0; i < Weapons.Length; i++)
            {
                WeaponKind kind = WeaponCatalog.Order[i];
                Weapons[i] = new WeaponRuntime(WeaponCatalog.Get(kind));
            }
            Active = WeaponKind.Pistol;
        }

        public WeaponRuntime ActiveWeapon
        {
            get { return Get(Active); }
        }

        public WeaponRuntime Get(WeaponKind kind)
        {
            for (int i = 0; i < Weapons.Length; i++)
            {
                if (Weapons[i].Definition.Kind == kind) return Weapons[i];
            }
            return Weapons[0];
        }

        public void Tick(float dt)
        {
            for (int i = 0; i < Weapons.Length; i++) Weapons[i].Tick(dt);
        }

        public void Select(WeaponKind kind)
        {
            if (Get(kind) == null) return;
            Active = kind;
        }

        public void Cycle(int direction)
        {
            int index = 0;
            for (int i = 0; i < Weapons.Length; i++)
            {
                if (Weapons[i].Definition.Kind == Active) index = i;
            }
            index = (index + (direction >= 0 ? 1 : Weapons.Length - 1)) % Weapons.Length;
            Active = Weapons[index].Definition.Kind;
        }

        public void AddAmmo(WeaponKind kind, int amount)
        {
            Get(kind).AddAmmo(amount);
        }

        public void RefillAll()
        {
            for (int i = 0; i < Weapons.Length; i++) Weapons[i].RefillAll();
        }

        public void ResetAll()
        {
            for (int i = 0; i < Weapons.Length; i++) Weapons[i].Reset();
            Active = WeaponKind.Pistol;
        }
    }
}
