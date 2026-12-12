using System;
using System.Collections.Generic;

namespace ZombieCore
{
    public enum UpgradeKind
    {
        Damage = 0,
        MaxHealth = 1,
        MoveSpeed = 2,
        Armor = 3,
        Ammo = 4,
        Module = 5
    }

    public struct UpgradeOffer
    {
        public UpgradeKind Kind;
        public ModuleKind Module;
        public string Title;
        public string Detail;
        public int Level;

        public bool IsModule
        {
            get { return Kind == UpgradeKind.Module; }
        }
    }

    /// <summary>Прокачка между волнами: уровни, выбор трёх вариантов, применение к статам.</summary>
    public sealed class UpgradeSystem
    {
        public const int MaxLevel = 5;
        public const int OfferCount = 3;

        public float PlayerDamageMultiplier = 1f;
        public float MaxHealthBonus = 0f;
        public float MoveSpeedMultiplier = 1f;
        public float ArmorBonus = 0f;

        private readonly Dictionary<UpgradeKind, int> _levels = new Dictionary<UpgradeKind, int>();

        public int LevelOf(UpgradeKind kind)
        {
            int v;
            return _levels.TryGetValue(kind, out v) ? v : 0;
        }

        public bool IsMaxed(UpgradeKind kind)
        {
            return LevelOf(kind) >= MaxLevel;
        }

        /// <summary>Три разных предложения. Лут-модули входят, если есть место.</summary>
        public List<UpgradeOffer> RollOffers(Rng rng, ModuleLoadout modules)
        {
            if (rng == null) rng = new Rng(7);

            List<UpgradeKind> pool = new List<UpgradeKind>();
            for (int i = 0; i <= (int)UpgradeKind.Ammo; i++)
            {
                UpgradeKind kind = (UpgradeKind)i;
                if (!IsMaxed(kind)) pool.Add(kind);
            }
            if (modules != null && !modules.IsFull)
            {
                List<ModuleKind> missing = new List<ModuleKind>();
                for (int i = 0; i < ModuleCatalog.All.Length; i++)
                {
                    if (!modules.Has(ModuleCatalog.All[i])) missing.Add(ModuleCatalog.All[i]);
                }
                if (missing.Count > 0) pool.Add(UpgradeKind.Module);
            }

            rng.Shuffle(pool);

            List<UpgradeOffer> offers = new List<UpgradeOffer>(OfferCount);
            for (int i = 0; i < pool.Count && offers.Count < OfferCount; i++)
            {
                UpgradeKind kind = pool[i];
                UpgradeOffer offer = new UpgradeOffer();
                offer.Kind = kind;
                offer.Level = LevelOf(kind) + 1;
                if (kind == UpgradeKind.Module)
                {
                    List<ModuleKind> missing = new List<ModuleKind>();
                    for (int m = 0; m < ModuleCatalog.All.Length; m++)
                    {
                        if (!modules.Has(ModuleCatalog.All[m])) missing.Add(ModuleCatalog.All[m]);
                    }
                    ModuleKind pick = missing[rng.RangeInt(0, missing.Count)];
                    offer.Module = pick;
                    offer.Title = "Модуль: " + ModuleCatalog.Name(pick);
                    offer.Detail = ModuleCatalog.Description(pick);
                }
                else
                {
                    offer.Title = TitleFor(kind);
                    offer.Detail = DetailFor(kind, offer.Level);
                }
                offers.Add(offer);
            }
            return offers;
        }

        public void Apply(UpgradeOffer offer, ModuleLoadout modules)
        {
            if (offer.Kind == UpgradeKind.Module)
            {
                if (modules != null) modules.Add(offer.Module);
                return;
            }

            int level = LevelOf(offer.Kind);
            if (level >= MaxLevel) return;
            _levels[offer.Kind] = level + 1;

            switch (offer.Kind)
            {
                case UpgradeKind.Damage:
                    PlayerDamageMultiplier += 0.15f;
                    break;
                case UpgradeKind.MaxHealth:
                    MaxHealthBonus += 20f;
                    break;
                case UpgradeKind.MoveSpeed:
                    MoveSpeedMultiplier += 0.06f;
                    break;
                case UpgradeKind.Armor:
                    ArmorBonus += 20f;
                    break;
            }
        }

        public void Reset()
        {
            _levels.Clear();
            PlayerDamageMultiplier = 1f;
            MaxHealthBonus = 0f;
            MoveSpeedMultiplier = 1f;
            ArmorBonus = 0f;
        }

        private static string TitleFor(UpgradeKind kind)
        {
            switch (kind)
            {
                case UpgradeKind.Damage: return "Урон +15%";
                case UpgradeKind.MaxHealth: return "Здоровье +20";
                case UpgradeKind.MoveSpeed: return "Скорость +6%";
                case UpgradeKind.Armor: return "Броня +20";
                case UpgradeKind.Ammo: return "Полный боезапас";
                default: return "Улучшение";
            }
        }

        private static string DetailFor(UpgradeKind kind, int level)
        {
            string lvl = "Уровень " + level + " из " + MaxLevel;
            switch (kind)
            {
                case UpgradeKind.Ammo: return "Пополнить все магазины и запас до максимума. " + lvl;
                default: return lvl;
            }
        }
    }
}
