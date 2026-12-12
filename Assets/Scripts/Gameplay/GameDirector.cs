using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ZombieCore;

namespace ZombieGame
{
    /// <summary>Волны, спавн, жижа, смерть, победа, тряска.</summary>
    public sealed class GameDirector : MonoBehaviour
    {
        public const float SpawnMinDistance = 24f;
        public const float SpawnMaxDistance = 62f;

        private RunSession _session;
        private WorldBuilder _world;
        private GameObject _player;
        private PlayerPawn _pawn;
        private CombatSystem _combat;
        private BloodSystem _blood;
        private TruckStation _truck;
        private Hud _hud;
        private AudioSynth _audio;
        private Rng _rng;
        private CameraRig _rig;

        private readonly List<EnemyAgent> _alive = new List<EnemyAgent>(64);
        private readonly Dictionary<EnemyKind, int> _pending = new Dictionary<EnemyKind, int>();

        private float _spawnTimer;
        private float _splashSoundDelay;
        private bool _intermissionShown;
        private bool _endShown;
        private float _growlTimer;

        public RunSession Session
        {
            get { return _session; }
        }

        public int AliveCount
        {
            get
            {
                for (int i = _alive.Count - 1; i >= 0; i--) if (_alive[i] == null || !_alive[i].IsAlive) _alive.RemoveAt(i);
                return _alive.Count;
            }
        }

        public void Init(RunSession session, WorldBuilder world, GameObject player, CombatSystem combat, BloodSystem blood, TruckStation truck, Hud hud, AudioSynth audio, Rng rng)
        {
            _session = session;
            _world = world;
            _player = player;
            _pawn = player == null ? null : player.GetComponent<PlayerPawn>();
            _combat = combat;
            _blood = blood;
            _truck = truck;
            _hud = hud;
            _audio = audio;
            _rng = rng;
            _rig = Camera.main == null ? null : Camera.main.GetComponent<CameraRig>();

            HealthPool health = new HealthPool(120f, 40f);
            _session.PlayerHealth = health;
            _session.State = RunState.Intermission;
            _session.IntermissionRemaining = 12f;
            if (_hud != null) _hud.Bind(_session, _pawn, this);
        }

        public void BeginRun()
        {
            if (_session == null || _session.Waves.Started) return;
            StartWave();
        }

        private void StartWave()
        {
            if (_session == null) return;
            if (_session.State == RunState.Dead || _session.State == RunState.Victory) return;

            int wave = _session.StartNextWave();
            _intermissionShown = false;
            _pending.Clear();

            List<WaveComposition> list = _session.Waves.BuildWave(wave);
            for (int i = 0; i < list.Count; i++)
            {
                _pending[list[i].Kind] = list[i].Count;
            }

            _spawnTimer = 0.4f;
            _session.IntermissionRemaining = 0f;
            if (_audio != null) _audio.Wave();
            if (_hud != null) _hud.ShowAnnouncement("Волна " + wave, wave == _session.Waves.Profile.BossWave ? "Мясник уже идёт" : "");
            if (_session.Waves.IsBossWave)
            {
                EnemyAgent.Spawn(EnemyKind.Boss, BossSpawnPoint(), _session.Waves.HealthMultiplier, 0f, this);
            }
        }

        private void Update()
        {
            if (_session == null) return;
            float dt = Time.deltaTime;
            _session.Tick(dt);

            if (_session.State == RunState.Playing)
            {
                _session.Waves.Profile.GetType();
                _world.SludgeStep(dt);
                SpawnStep(dt);
                CheckWaveCleared();
                GrowStep(dt);
            }
            else if (_session.State == RunState.Intermission)
            {
                if (!_intermissionShown)
                {
                    _intermissionShown = true;
                    if (_hud != null) _hud.ShowIntermission(_session.Upgrades.RollOffers(_rng, _session.Modules), _session.Modules);
                }
                if (_session.IntermissionRemaining <= 0f)
                {
                    _hud.CloseShop();
                    StartWave();
                }
            }

            HandleEndStates();

            if (_pawn != null && _pawn.Health != null)
            {
                if (_pawn.Health.IsDead && _session.State != RunState.Dead)
                {
                    _session.KillPlayer();
                }
            }
        }

        private void SpawnStep(float dt)
        {
            if (_session.Waves.Profile == null) return;
            _spawnTimer -= dt;
            if (_spawnTimer > 0f) return;

            int wave = _session.Waves.Wave;
            _spawnTimer = _session.Waves.SpawnIntervalFor(wave);
            int alive = AliveCount;
            int maxAlive = _session.Waves.MaxAliveFor(wave);
            if (alive >= maxAlive) return;

            EnemyKind kind;
            if (!PickPending(out kind)) return;

            Vector3 point = SpawnPoint(_rng);
            EnemyAgent.Spawn(kind, point, _session.Waves.HealthMultiplier, 0f, this);
        }

        private bool PickPending(out EnemyKind kind)
        {
            kind = EnemyKind.Walker;
            int total = 0;
            foreach (KeyValuePair<EnemyKind, int> pair in _pending) total += pair.Value;
            if (total <= 0) return false;

            int roll = _rng.RangeInt(0, total);
            int cursor = 0;
            foreach (KeyValuePair<EnemyKind, int> pair in _pending)
            {
                cursor += pair.Value;
                if (roll < cursor)
                {
                    kind = pair.Key;
                    _pending[pair.Key] = pair.Value - 1;
                    return true;
                }
            }
            return false;
        }

        private Vector3 SpawnPoint(Rng rng)
        {
            Vector3 playerPos = _player == null ? Vector3.zero : _player.transform.position;
            float angle = rng.Range(0f, 360f);
            float dist = rng.Range(SpawnMinDistance, SpawnMaxDistance);
            Vector3 dir = new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad), 0f, Mathf.Sin(angle * Mathf.Deg2Rad));
            Vector3 p = playerPos + dir * dist;
            float limit = 94f;
            p.x = Mathf.Clamp(p.x, -limit, limit);
            p.z = Mathf.Clamp(p.z, -limit, limit);
            p.y = 0f;
            if (Vector3.Distance(p, playerPos) < SpawnMinDistance * 0.7f)
            {
                p = playerPos - dir * dist;
                p.x = Mathf.Clamp(p.x, -limit, limit);
                p.z = Mathf.Clamp(p.z, -limit, limit);
                p.y = 0f;
            }
            return p;
        }

        private Vector3 BossSpawnPoint()
        {
            Vector3 playerPos = _player == null ? Vector3.zero : _player.transform.position;
            Vector3 dir = (transform.position - playerPos);
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
            return playerPos + dir.normalized * 38f + Vector3.up * 0f;
        }

        private void GrowStep(float dt)
        {
            _growlTimer -= dt;
            if (_growlTimer > 0f) return;
            _growlTimer = _rng.Range(1.6f, 4.2f);
            if (_alive.Count == 0) return;
            if (_audio != null && _rng.Chance(0.5f))
            {
                EnemyAgent pick = _alive[_rng.RangeInt(0, _alive.Count)];
                if (pick != null) _audio.Growl(pick.transform.position);
            }
        }

        private void CheckWaveCleared()
        {
            if (!_session.Waves.WaveCleared) return;
            if (AliveCount > 0) return;
            if (_session.State != RunState.Playing) return;

            _session.ClearWave();
            if (_session.State == RunState.Victory)
            {
                ShowEnd(true);
            }
            else
            {
                _intermissionShown = false;
                if (_hud != null) _hud.ShowAnnouncement("Волна зачищена", "Прокачка у грузовика");
            }
        }

        private void HandleEndStates()
        {
            if (_endShown) return;
            if (_session.State == RunState.Dead)
            {
                ShowEnd(false);
                if (_rig != null) _rig.Shake(1f);
            }
        }

        private void ShowEnd(bool victory)
        {
            _endShown = true;
            if (_hud != null) _hud.ShowEnd(victory, _session);
            if (_player != null)
            {
                PlayerPawn pawn = _player.GetComponent<PlayerPawn>();
                if (pawn != null) pawn.enabled = true;
            }
        }

        public void OnEnemyKilled(EnemyAgent agent)
        {
            if (agent == null) return;
            _alive.Remove(agent);
            _session.RegisterKill(new V2(agent.transform.position.x, agent.transform.position.z), agent.Kind, _rng);
            if (_audio != null) _audio.Kill();
            if (_blood != null) _blood.SpawnBlood(agent.transform.position, Vector3.up, 1.6f);
            if (_rig != null) _rig.Shake(agent.Kind == EnemyKind.Boss ? 1f : 0.12f);
        }

        public void RegisterEnemy(EnemyAgent agent)
        {
            if (agent != null && !_alive.Contains(agent)) _alive.Add(agent);
        }

        public Vector3 PlayerPosition
        {
            get { return _player == null ? Vector3.zero : _player.transform.position; }
        }

        public bool PlayerAlive
        {
            get { return _player != null; }
        }

        public TruckStation Truck
        {
            get { return _truck; }
        }

        public float SludgeRemaining
        {
            get { return _world == null ? 0f : _world.SludgeSecondsRemaining; }
        }

        public static void ReloadScene()
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }

        public void Splash(Vector3 position)
        {
            if (_splashSoundDelay > Time.time) return;
            _splashSoundDelay = Time.time + 0.4f;
            if (_blood != null) _blood.Sparks(position, Vector3.up);
        }
    }
}
