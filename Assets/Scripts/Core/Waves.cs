using System;
using System.Collections.Generic;

namespace ZombieCore
{
    /// <summary>Все числа сложности в одном месте. Меняйте здесь или через DifficultyProfile в игре.</summary>
    public sealed class DifficultyProfile
    {
        public int TotalWaves = 6;
        public int BossWave = 6;

        public int BaseWalkers = 9;
        public int WalkerGrowth = 4;
        public int BaseRunners = 2;
        public int RunnerGrowth = 2;
        public int BaseBrutes = 1;
        public int BruteGrowthEveryWaves = 2;

        public float HealthPerWave = 0.18f;
        public float DamagePerWave = 0.10f;
        public float SpeedPerWave = 0.025f;

        public float SpawnInterval = 1.05f;
        public float SpawnIntervalMin = 0.28f;
        public float SpawnIntervalStep = 0.11f;

        public int MaxAliveBase = 20;
        public int MaxAlivePerWave = 4;
        public int MaxAliveCap = 48;

        public float IntermissionSeconds = 22f;

        public static DifficultyProfile Default
        {
            get { return new DifficultyProfile(); }
        }
    }

    public struct WaveComposition
    {
        public EnemyKind Kind;
        public int Count;

        public WaveComposition(EnemyKind kind, int count)
        {
            Kind = kind;
            Count = count;
        }
    }

    /// <summary>Волны, состав, множители здоровья, урона и скорости.</summary>
    public sealed class WaveDirector
    {
        public readonly DifficultyProfile Profile;

        public int Wave { get; private set; }
        public int Kills { get; private set; }
        public int Quota { get; private set; }

        public WaveDirector(DifficultyProfile profile)
        {
            Profile = profile ?? DifficultyProfile.Default;
        }

        public bool Started
        {
            get { return Wave > 0; }
        }

        public bool IsBossWave
        {
            get { return Started && Wave == Profile.BossWave; }
        }

        public bool IsLastWave
        {
            get { return Started && Wave >= Profile.TotalWaves; }
        }

        public bool WaveCleared
        {
            get { return Started && Kills >= Quota; }
        }

        public bool RunComplete
        {
            get { return IsLastWave && WaveCleared; }
        }

        public float HealthMultiplier
        {
            get { return 1f + Profile.HealthPerWave * Math.Max(0, Wave - 1); }
        }

        public float DamageMultiplier
        {
            get { return 1f + Profile.DamagePerWave * Math.Max(0, Wave - 1); }
        }

        public float SpeedMultiplier
        {
            get { return 1f + Profile.SpeedPerWave * Math.Max(0, Wave - 1); }
        }

        public int StartNextWave()
        {
            if (Wave < Profile.TotalWaves) Wave++;
            Kills = 0;
            Quota = TotalEnemies(Wave);
            return Wave;
        }

        public void RegisterKill(int count = 1)
        {
            Kills += Math.Max(0, count);
            if (Kills > Quota) Kills = Quota;
        }

        public void Reset()
        {
            Wave = 0;
            Kills = 0;
            Quota = 0;
        }

        public List<WaveComposition> BuildWave(int wave)
        {
            wave = Math.Max(1, wave);
            List<WaveComposition> list = new List<WaveComposition>(4);

            bool boss = wave >= Profile.BossWave;
            float walkerScale = boss ? 0.55f : 1f;

            int walkers = (int)Math.Round((Profile.BaseWalkers + Profile.WalkerGrowth * (wave - 1)) * walkerScale);
            int runners = Profile.BaseRunners + Profile.RunnerGrowth * (wave - 1);
            int brutes = wave >= 2 ? Profile.BaseBrutes + (wave - 2) / Math.Max(1, Profile.BruteGrowthEveryWaves) : 0;

            if (boss) runners = (int)Math.Round(runners * 0.6f);

            if (walkers > 0) list.Add(new WaveComposition(EnemyKind.Walker, walkers));
            if (runners > 0) list.Add(new WaveComposition(EnemyKind.Runner, runners));
            if (brutes > 0) list.Add(new WaveComposition(EnemyKind.Brute, brutes));
            if (boss) list.Add(new WaveComposition(EnemyKind.Boss, 1));
            return list;
        }

        public int TotalEnemies(int wave)
        {
            List<WaveComposition> list = BuildWave(wave);
            int sum = 0;
            for (int i = 0; i < list.Count; i++) sum += list[i].Count;
            return sum;
        }

        public float SpawnIntervalFor(int wave)
        {
            float v = Profile.SpawnInterval - Profile.SpawnIntervalStep * Math.Max(0, wave - 1);
            return Math.Max(Profile.SpawnIntervalMin, v);
        }

        public int MaxAliveFor(int wave)
        {
            int v = Profile.MaxAliveBase + Profile.MaxAlivePerWave * Math.Max(0, wave - 1);
            return Math.Min(Profile.MaxAliveCap, v);
        }
    }
}
