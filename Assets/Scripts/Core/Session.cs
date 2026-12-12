using System;
using System.Collections.Generic;

namespace ZombieCore
{
    public enum RunState
    {
        Playing = 0,
        Intermission = 1,
        Paused = 2,
        Dead = 3,
        Victory = 4,
        Shopping = 5
    }

    public enum LootKind
    {
        Ammo = 0,
        Module = 1
    }

    public struct LootItem
    {
        public LootKind Kind;
        public WeaponKind Weapon;
        public ModuleKind Module;
        public int Amount;
        public V2 Position;

        public static LootItem Ammo(V2 position, WeaponKind weapon, int amount)
        {
            LootItem item;
            item.Kind = LootKind.Ammo;
            item.Weapon = weapon;
            item.Module = ModuleKind.None;
            item.Amount = Math.Max(1, amount);
            item.Position = position;
            return item;
        }

        public static LootItem ModuleDrop(V2 position, ModuleKind module)
        {
            LootItem item;
            item.Kind = LootKind.Module;
            item.Module = module;
            item.Weapon = WeaponKind.Pistol;
            item.Amount = 1;
            item.Position = position;
            return item;
        }

        public string Title
        {
            get
            {
                if (Kind == LootKind.Module) return ModuleCatalog.Name(Module);
                return WeaponCatalog.Get(Weapon).AmmoName + " x" + Amount;
            }
        }
    }

    /// <summary>Забег: волны, лут, смерть, победа. Только данные и правила.</summary>
    public sealed class RunSession
    {
        public readonly WaveDirector Waves;
        public readonly UpgradeSystem Upgrades;
        public readonly ModuleLoadout Modules;
        public SlopeHealth? PlayerHealth;
        public Loadout Weapons;

        public RunState State = RunState.Playing;
        public float RunTime;
        public float IntermissionRemaining;
        public int Kills;
        public int BossKills;
        public int Score;

        public readonly List<LootItem> Loot = new List<LootItem>(24);

        public RunSession(DifficultyProfile profile = null)
        {
            Waves = new WaveDirector(profile);
            Upgrades = new UpgradeSystem();
            Modules = new ModuleLoadout();
            Weapons = new Loadout();
        }

        public bool IsOver
        {
            get { return State == RunState.Dead || State == RunState.Victory; }
        }

        public bool InCombat
        {
            get { return State == RunState.Playing; }
        }

        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            if (State == RunState.Paused || IsOver) return;

            RunTime += dt;
            Weapons.Tick(dt);

            if (State == RunState.Intermission)
            {
                IntermissionRemaining -= dt;
                if (IntermissionRemaining <= 0f)
                {
                    IntermissionRemaining = 0f;
                    StartNextWave();
                }
                return;
            }

            if (State == RunState.Shopping)
            {
                IntermissionRemaining -= dt;
                if (IntermissionRemaining <= 0f)
                {
                    IntermissionRemaining = 0f;
                    StartNextWave();
                }
            }
        }

        public int StartNextWave()
        {
            int wave = Waves.StartNextWave();
            State = RunState.Playing;
            IntermissionRemaining = 0f;
            return wave;
        }

        public void ClearWave()
        {
            if (!Waves.WaveCleared) return;
            if (Waves.RunComplete)
            {
                State = RunState.Victory;
                Score += 2500;
                return;
            }
            State = RunState.Intermission;
            IntermissionRemaining = Waves.Profile.IntermissionSeconds;
        }

        public void RegisterKill(V2 position, EnemyKind kind, Rng rng)
        {
            Kills++;
            Waves.RegisterKill();
            int baseScore = kind == EnemyKind.Boss ? 500 : kind == EnemyKind.Brute ? 60 : kind == EnemyKind.Runner ? 25 : 15;
            Score += baseScore + Waves.Wave * 2;
            if (kind == EnemyKind.Boss) BossKills++;
            if (rng == null) return;
            RollLoot(position, kind, rng);
        }

        public void RollLoot(V2 position, EnemyKind kind, Rng rng)
        {
            float chance;
            int amount;
            if (kind == EnemyKind.Brute) { chance = 0.9f; amount = 30; }
            else if (kind == EnemyKind.Runner) { chance = 0.5f; amount = 10; }
            else { chance = 0.32f; amount = 12; }

            if (rng.Chance(chance))
            {
                WeaponKind kindWeapon = WeaponCatalog.Order[rng.RangeInt(0, WeaponCatalog.Order.Length)];
                Loot.Add(LootItem.Ammo(position, kindWeapon, amount));
            }

            float moduleChance = kind == EnemyKind.Boss ? 1f : kind == EnemyKind.Brute ? 0.28f : 0.05f;
            if (!Modules.IsFull && rng.Chance(moduleChance))
            {
                List<ModuleKind> missing = new List<ModuleKind>(4);
                for (int i = 0; i < ModuleCatalog.All.Length; i++)
                {
                    if (!Modules.Has(ModuleCatalog.All[i])) missing.Add(ModuleCatalog.All[i]);
                }
                if (missing.Count > 0)
                {
                    Loot.Add(LootItem.ModuleDrop(position, rng.Pick(missing)));
                }
            }
        }

        public LootItem Pickup(int index)
        {
            LootItem item = Loot[index];
            Loot.RemoveAt(index);
            if (item.Kind == LootKind.Ammo) Weapons.AddAmmo(item.Weapon, item.Amount);
            else Modules.Add(item.Module);
            return item;
        }

        public void KillPlayer()
        {
            State = RunState.Dead;
        }

        public void Pause()
        {
            if (State == RunState.Playing || State == RunState.Intermission) State = RunState.Paused;
        }

        public void Resume()
        {
            if (State == RunState.Paused) State = RunState.Playing;
        }

        public void AddBonus(int score)
        {
            Score += Math.Max(0, score);
        }
    }
}
