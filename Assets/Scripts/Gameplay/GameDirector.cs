using System.Collections.Generic;
using UnityEngine;
using ZombieCore;
using ZombieUI;

namespace ZombieGame
{
    /// <summary>Главный цикл: волны, спавн, жижа, прокачка, пауза, смерть и победа.</summary>
    public sealed class GameDirector : MonoBehaviour
    {
        public static GameDirector I;

        private enum Phase
        {
            Prep,
            Fighting,
            Intermission,
            Done
        }

        public Hud Hud;
        public PlayerProgress Progress;
        public SludgeField Sludge;
        public RunSession Run;
        public WaveDirector Waves;
        public DifficultyProfile Difficulty;
        public float EnemySpeedScale = 1f;

        public bool Paused { get; private set; }
        public bool UpgradeOpen { get; private set; }

        private PlayerPawn _player;
        private Transform _pickupRoot;
        private Phase _phase = Phase.Prep;
        private float _stateTimer;
        private float _spawnTimer;
        private float _sludgeTick;
        private int _upgradeTokens = 1;
        private bool _initialised;
        private Queue<EnemyKind> _spawnQueue = new Queue<EnemyKind>();
        private Rng _rng = new Rng(20261212);
        private List<UpgradeOption> _options;

        public static GameDirector Create(Transform parent, Hud hud, PlayerProgress progress, SludgeField sludge, DifficultyProfile difficulty)
        {
            GameObject go = new GameObject("GameDirector");
            go.transform.SetParent(parent, false);
            GameDirector d = go.AddComponent<GameDirector>();
            d.Hud = hud;
            d.Progress = progress;
            d.Sludge = sludge;
            d.Difficulty = difficulty ?? DifficultyProfile.Default;
            d._player = PlayerPawn.I;
            d._pickupRoot = Geo.Empty(parent, "Pickups", Vector3.zero).transform;
            d.Init();
            return d;
        }

        private void Init()
        {
            I = this;
            Run = new RunSession();
            Waves = new WaveDirector(Difficulty);
            _upgradeTokens = 1;
            _phase = Phase.Prep;
            _stateTimer = 7f;

            SpawnMapLoot();
            Hud.SetModules(Progress.Modules.Slots);
            Hud.ShowHint("WASD — бег, ЛКМ — огонь, Shift — рывок, R — перезарядка, E — подобрать", 7f);
            Hud.ShowPrompt(string.Empty);
            Hud.SetWave("ПОДГОТОВКА", "Врагов: 0 / 0");
            _initialised = true;
        }

        private void Update()
        {
            if (!_initialised || Run == null) return;

            if (Run.IsOver)
            {
                Hud.CrosshairVisible = false;
                UpdateHudOverlay();
                if (Input.GetKeyDown(KeyCode.R) && Bootstrap.I != null) Bootstrap.I.RestartRun();
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (UpgradeOpen) CloseUpgrades();
                else TogglePause();
            }

            if (UpgradeOpen)
            {
                HandleUpgradeKeys();
                UpdateHudOverlay();
                return;
            }

            if (Paused)
            {
                Hud.CrosshairVisible = false;
                UpdateHudOverlay();
                if (Input.GetKeyDown(KeyCode.R) && Bootstrap.I != null) Bootstrap.I.RestartRun();
                return;
            }

            Hud.CrosshairVisible = true;
            float dt = Time.deltaTime;
            Run.Tick(dt);
            Sludge.Step(dt);
            UpdateSludgeDamage(dt);
            if (Run.IsOver) return;

            switch (_phase)
            {
                case Phase.Prep:
                    _stateTimer -= dt;
                    Hud.ShowPrompt("Подготовка. Жижа сжимает карту. Волна через " + Mathf.CeilToInt(Mathf.Max(0f, _stateTimer)) + " с");
                    if (_stateTimer <= 0f) StartNextWave();
                    break;
                case Phase.Fighting:
                    UpdateSpawn(dt);
                    CheckWaveCleared();
                    break;
                case Phase.Intermission:
                    _stateTimer -= dt;
                    Hud.ShowPrompt("К грузовику за прокачкой. Следующая волна через " + Mathf.CeilToInt(Mathf.Max(0f, _stateTimer)) + " с");
                    if (_stateTimer <= 0f) StartNextWave();
                    break;
            }

            UpdateHudOverlay();
        }

        private void StartNextWave()
        {
            int wave = Waves.StartNextWave();
            Run.SetWave(wave);
            _phase = Phase.Fighting;
            _spawnQueue.Clear();

            List<WaveComposition> composition = Waves.BuildWave(wave);
            EnemyKind bossKind = EnemyKind.Boss;
            bool hasBoss = false;
            for (int i = 0; i < composition.Count; i++)
            {
                if (composition[i].Kind == bossKind) hasBoss = true;
            }
            for (int i = 0; i < composition.Count; i++)
            {
                if (composition[i].Kind == bossKind) continue;
                for (int c = 0; c < composition[i].Count; c++) _spawnQueue.Enqueue(composition[i].Kind);
            }
            if (hasBoss) _spawnQueue.Enqueue(bossKind);

            _spawnTimer = 0.7f;
            int initial = Mathf.Min(3, _spawnQueue.Count);
            for (int i = 0; i < initial; i++) SpawnOne();

            Sfx.Play2D(AudioSynth.WaveStart, 0.5f);
            Hud.ShowHint("ВОЛНА " + wave + " / " + Difficulty.TotalWaves + ". Врагов: " + Waves.Quota, 3.2f);
            if (wave == Difficulty.BossWave) Hud.ShowHint("ФИНАЛ: МЯСНИК ИДЁТ", 4f);
        }

        private void UpdateSpawn(float dt)
        {
            if (_spawnQueue.Count == 0) return;
            _spawnTimer -= dt;
            if (_spawnTimer > 0f) return;
            if (EnemyAgent.Active.Count >= Waves.MaxAliveFor(Waves.Wave)) return;

            EnemyKind kind = _spawnQueue.Dequeue();
            SpawnOne(kind);
            _spawnTimer = kind == EnemyKind.Boss ? 2.5f : Waves.SpawnIntervalFor(Waves.Wave);
        }

        private void SpawnOne()
        {
            if (_spawnQueue.Count == 0) return;
            EnemyKind kind = _spawnQueue.Peek();
            if (kind == EnemyKind.Boss) return;
            _spawnQueue.Dequeue();
            SpawnOne(kind);
        }

        private void SpawnOne(EnemyKind kind)
        {
            EnemyDefinition def = EnemyCatalog.Scaled(kind, Waves.HealthMultiplier, Waves.DamageMultiplier, Waves.SpeedMultiplier);
            Vector3 pos = PickSpawnPoint(kind == EnemyKind.Boss ? 34f : 26f);
            EnemyAgent agent = EnemyAgent.Spawn(_pickupRoot.parent, def, pos);
            if (kind == EnemyKind.Boss)
            {
                agent.transform.position = pos;
                Hud.SetBoss(1f, true, "МЯСНИК");
                Sfx.Play(AudioSynth.BossRoar, pos, 1f, 0.8f);
                Hud.ShowHint("МЯСНИК ПРОСНУЛСЯ", 3f);
            }
            else if (_rng.Chance(0.35f))
            {
                Sfx.Play(AudioSynth.Growl, pos, 0.35f, _rng.Range(0.7f, 1f));
            }
        }

        private Vector3 PickSpawnPoint(float minDistance)
        {
            if (World.SpawnPoints.Count == 0) return new Vector3(0f, 0.2f, -40f);
            Vector3 playerPos = _player != null ? _player.transform.position : Vector3.zero;
            for (int attempt = 0; attempt < 24; attempt++)
            {
                Vector3 candidate = World.SpawnPoints[_rng.RangeInt(0, World.SpawnPoints.Count)];
                candidate.y = 0.2f;
                if (Vector3.Distance(candidate, playerPos) >= minDistance) return candidate;
            }
            Vector3 fallback = World.SpawnPoints[_rng.RangeInt(0, World.SpawnPoints.Count)];
            fallback.y = 0.2f;
            return fallback;
        }

        private void CheckWaveCleared()
        {
            if (_spawnQueue.Count > 0) return;
            if (EnemyAgent.Active.Count > 0) return;
            if (!Waves.WaveCleared) return;

            if (Waves.RunComplete)
            {
                Win();
                return;
            }

            _phase = Phase.Intermission;
            _stateTimer = Difficulty.IntermissionSeconds;
            _upgradeTokens++;
            Run.AddBonus(100 * Waves.Wave);
            Hud.SetBoss(0f, false, string.Empty);
            Sfx.Play2D(AudioSynth.Upgrade, 0.55f);
            Hud.ShowHint("Волна " + Waves.Wave + " зачищена. Забери прокачку в грузовике", 4.5f);
            if (PlayerPawn.I != null) PlayerPawn.I.RefillAmmo();
        }

        private void UpdateSludgeDamage(float dt)
        {
            if (_player == null || _player.Dead) return;
            Vector3 p = _player.transform.position;
            V2 point = new V2(p.x, p.z);
            bool inside = Sludge.IsInside(point) && !World.TruckSafe.Contains(point);
            if (!inside)
            {
                _sludgeTick = 0f;
                return;
            }

            _player.TakeDamage(Sludge.DamagePerSecond * dt, DamageType.Sludge, true, false);
            _sludgeTick += dt;
            if (_sludgeTick >= 0.8f)
            {
                _sludgeTick = 0f;
                Hud.FlashDamage(0.4f);
                if (CameraRig.I != null) CameraRig.I.AddShake(0.2f);
                Sfx.Play(AudioSynth.Sludge, p, 0.45f, 1.1f);
            }
        }

        private void UpdateHudOverlay()
        {
            if (Hud == null || _player == null) return;
            HealthPool h = _player.Health;
            Hud.SetVitals(h.Health01, h.Armor01,
                "ЗДОРОВЬЕ " + Mathf.CeilToInt(h.Health) + " / " + Mathf.CeilToInt(h.MaxHealth),
                "БРОНЯ " + Mathf.CeilToInt(h.Armor) + " / " + Mathf.CeilToInt(h.MaxArmor));

            WeaponRuntime weapon = _player.Weapons.ActiveWeapon;
            Hud.SetWeapon(weapon.Definition.Name, weapon.Magazine + " / " + weapon.Reserve, weapon.ReloadProgress01, _player.DashCooldown01);

            if (Waves != null && Waves.Started)
            {
                Hud.SetWave("ВОЛНА " + Waves.Wave + " / " + Difficulty.TotalWaves, "Врагов: " + Waves.Kills + " / " + Waves.Quota);
            }

            Vector3 p = _player.transform.position;
            V2 point = new V2(p.x, p.z);
            bool inside = _player != null && Sludge.IsInside(point) && !World.TruckSafe.Contains(point);
            Hud.SetSludge(Sludge.SecondsRemaining, Sludge.Progress01, inside);

            Hud.SetModules(Progress.Modules.Slots);
            UpdateBossBar();
            UpdatePrompt();
        }

        private void UpdateBossBar()
        {
            EnemyAgent boss = null;
            for (int i = 0; i < EnemyAgent.Active.Count; i++)
            {
                if (EnemyAgent.Active[i].IsBoss && !EnemyAgent.Active[i].IsDead) boss = EnemyAgent.Active[i];
            }
            if (boss == null)
            {
                Hud.SetBoss(0f, false, string.Empty);
                return;
            }
            Hud.SetBoss(boss.Health.Health01, true, boss.Definition.DisplayName);
        }

        private void UpdatePrompt()
        {
            if (UpgradeOpen) return;
            PickupItem near = FindNearestPickup(Progress.PickupRange + 1.2f);
            if (near != null)
            {
                Hud.ShowPrompt(near.PromptText());
                return;
            }
            if (TruckStation.I != null && TruckStation.I.PlayerInRange)
            {
                Hud.ShowPrompt(_upgradeTokens > 0 ? "E — прокачка (" + _upgradeTokens + ")" : "Прокачка: зачисти волну");
                return;
            }
            if (_phase == Phase.Prep || _phase == Phase.Intermission) return;
            Hud.ShowPrompt(string.Empty);
        }

        private PickupItem FindNearestPickup(float range)
        {
            PickupItem best = null;
            float bestDist = range;
            for (int i = 0; i < PickupItem.All.Count; i++)
            {
                PickupItem item = PickupItem.All[i];
                if (item == null) continue;
                float d = Vector3.Distance(item.transform.position, _player.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = item;
                }
            }
            return best;
        }

        public void Interact()
        {
            if (Run == null || Run.IsOver || Paused || UpgradeOpen || _player == null || _player.Dead) return;

            PickupItem near = FindNearestPickup(Progress.PickupRange);
            if (near != null)
            {
                string message;
                near.TryCollect(_player, out message);
                if (!string.IsNullOrEmpty(message)) Hud.ShowHint(message, 2.4f);
                return;
            }

            if (TruckStation.I != null && TruckStation.I.PlayerInRange)
            {
                if (_upgradeTokens > 0) OpenUpgrades();
                else Hud.ShowHint("Прокачка даётся за зачищенную волну", 2f);
                return;
            }

            Hud.ShowHint("Рядом ничего нет", 1.2f);
        }

        private void OpenUpgrades()
        {
            if (UpgradeOpen) return;
            _options = UpgradePool.Roll(_rng, Progress, 3);
            UpgradeOpen = true;
            Time.timeScale = 0f;
            if (_player != null) _player.InputLocked = true;
            Hud.ShowUpgrades(_options, PickUpgrade);
            Sfx.Play2D(AudioSynth.Upgrade, 0.4f, 0.95f);
        }

        private void HandleUpgradeKeys()
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) PickUpgrade(0);
            else if (Input.GetKeyDown(KeyCode.Alpha2)) PickUpgrade(1);
            else if (Input.GetKeyDown(KeyCode.Alpha3)) PickUpgrade(2);
        }

        private void PickUpgrade(int index)
        {
            if (!UpgradeOpen || _options == null || index < 0 || index >= _options.Count) return;
            UpgradeOption option = _options[index];
            if (!UpgradePool.Apply(option, Progress))
            {
                Hud.ShowHint("Это уже установлено", 1.5f);
                return;
            }

            if (option.Kind == UpgradeKind.Ammo) _player.RefillAmmo();
            if (option.Kind == UpgradeKind.MaxHealth) _player.Heal(9999f);
            if (option.Kind == UpgradeKind.Armor) _player.AddArmor(option.Value);
            _player.ApplyProgress();
            _upgradeTokens--;
            OnModulesChanged();
            CloseUpgrades();
            Sfx.Play2D(AudioSynth.Upgrade, 0.6f, 1.05f);
            Hud.ShowHint("Получено: " + option.Title, 2.4f);
        }

        private void CloseUpgrades()
        {
            UpgradeOpen = false;
            Hud.HideUpgrades();
            Time.timeScale = Paused ? 0f : 1f;
            if (_player != null && !_player.Dead) _player.InputLocked = false;
        }

        private void TogglePause()
        {
            if (UpgradeOpen) return;
            Paused = !Paused;
            Time.timeScale = Paused ? 0f : 1f;
            if (_player != null && !_player.Dead) _player.InputLocked = Paused;
            Hud.SetPaused(Paused);
            Hud.CrosshairVisible = !Paused;
            Sfx.SetFlame(false);
        }

        private void SpawnMapLoot()
        {
            for (int i = 0; i < World.LootSpots.Count; i++)
            {
                if (i % 3 == 2 && i > 8) continue;
                LootDrop drop = LootTable.RollCrate(_rng);
                if (i == 2)
                {
                    drop.Kind = LootKind.Module;
                    drop.Module = ModuleCatalog.All[0];
                    drop.Amount = 1;
                }
                PickupItem.Spawn(_pickupRoot, drop, World.LootSpots[i]);
            }
        }

        public void OnEnemyKilled(EnemyAgent enemy)
        {
            if (Run == null) return;
            Run.AddKill(enemy.Definition.Score);
            Waves.RegisterKill();
            DropLoot(enemy);

            if (enemy.IsBoss)
            {
                Hud.SetBoss(0f, false, string.Empty);
                Sfx.Play2D(AudioSynth.BossRoar, 0.9f, 0.55f);
                if (CameraRig.I != null) CameraRig.I.AddShake(1f);
                Hud.ShowHint("МЯСНИК МЁРТВ", 4f);
            }
            else if (_rng.Chance(0.2f))
            {
                Sfx.Play(AudioSynth.Growl, enemy.transform.position, 0.25f, 0.65f);
            }
        }

        private void DropLoot(EnemyAgent enemy)
        {
            Vector3 pos = enemy.transform.position;
            if (enemy.IsBoss)
            {
                LootDrop module = new LootDrop();
                module.Kind = LootKind.Module;
                module.Module = ModuleCatalog.All[_rng.RangeInt(0, ModuleCatalog.All.Length)];
                module.Amount = 1;
                PickupItem.Spawn(_pickupRoot, module, pos + new Vector3(1.5f, 0f, 1f));
                LootDrop ammo = new LootDrop();
                ammo.Kind = LootKind.Ammo;
                ammo.AmmoType = WeaponKind.Rifle;
                ammo.Amount = 120;
                PickupItem.Spawn(_pickupRoot, ammo, pos + new Vector3(-1.5f, 0f, -1f));
                return;
            }

            LootDrop drop = LootTable.RollEnemy(_rng);
            if (drop.Kind == LootKind.Module && Progress.Modules.IsFull)
            {
                drop.Kind = LootKind.Ammo;
                drop.AmmoType = WeaponKind.Rifle;
                drop.Amount = 30;
            }
            if (drop.IsEmpty) return;
            Vector3 offset = new Vector3(_rng.Range(-0.8f, 0.8f), 0f, _rng.Range(-0.8f, 0.8f));
            PickupItem.Spawn(_pickupRoot, drop, pos + offset);
        }

        public void NotifyHit()
        {
            if (Hud != null) Hud.HitMarker();
        }

        public void OnModulesChanged()
        {
            if (Hud != null) Hud.SetModules(Progress.Modules.Slots);
        }

        public void OnPlayerDied()
        {
            if (Run == null || Run.IsOver) return;
            _phase = Phase.Done;
            Run.End(false);
            Hud.SetBoss(0f, false, string.Empty);
            Hud.ShowDeath(Run);
            Hud.CrosshairVisible = false;
            Hud.ShowPrompt(string.Empty);
            Sfx.SetFlame(false);
            Time.timeScale = 1f;
        }

        private void Win()
        {
            if (Run == null || Run.IsOver) return;
            _phase = Phase.Done;
            Run.End(true);
            Hud.SetBoss(0f, false, string.Empty);
            Hud.ShowVictory(Run);
            Hud.CrosshairVisible = false;
            Hud.ShowPrompt(string.Empty);
            Sfx.SetFlame(false);
            if (_player != null) _player.InputLocked = true;
            if (CameraRig.I != null) CameraRig.I.AddShake(0.4f);
        }

        private void OnDestroy()
        {
            if (I == this) I = null;
            Time.timeScale = 1f;
        }
    }
}
