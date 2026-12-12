using System.Collections.Generic;
using UnityEngine;
using ZombieCore;

namespace ZombieGame
{
    /// <summary>Враг: рулевое поведение, атаки, урон, смерть. Босс с двумя атаками.</summary>
    public sealed class EnemyAgent : MonoBehaviour
    {
        public EnemyKind Kind { get; private set; }
        public HealthPool Health { get; private set; }
        public bool IsAlive
        {
            get { return Health != null && !Health.IsDead; }
        }

        private GameDirector _director;
        private Transform _visual;
        private Transform _head;
        private Renderer[] _renderers;
        private Material _flashMaterial;
        private List<Material> _baseMaterials = new List<Material>();
        private float _attackTimer;
        private float _flashTimer;
        private float _burnGlow;
        private float _staggerTimer;
        private float _animPhase;
        private float _slamTimer;
        private float _fanTimer;
        private float _deathTimer;
        private bool _dying;
        private bool _burning;
        private bool _secondPhaseAnnounced;
        private Vector3 _lastPosition;
        private float _stuckTimer;
        private Vector3 _wanderDir;
        private float _wanderTimer;
        private Rng _rng;
        private static readonly List<Obstacle> SharedObstacles = new List<Obstacle>(64);

        public static EnemyAgent Spawn(EnemyKind kind, Vector3 position, float healthMultiplier, float delay, GameDirector director)
        {
            EnemyDefinition def = EnemyCatalog.Get(kind);
            GameObject go = new GameObject(def.Name);
            go.transform.position = position;

            EnemyAgent agent = go.AddComponent<EnemyAgent>();
            agent.Kind = kind;
            agent._director = director;
            agent._rng = new Rng(Mathf.RoundToInt(position.x * 13f) ^ Mathf.RoundToInt(position.z * 7f));
            agent.BuildVisual(def);

            float hp = def.Health * Mathf.Max(0.2f, healthMultiplier);
            agent.Health = new HealthPool(hp);
            agent._attackTimer = def.AttackInterval * 0.6f;
            agent._lastPosition = position;
            agent._wanderDir = new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f)).normalized;

            if (director != null) director.RegisterEnemy(agent);
            return agent;
        }

        private void BuildVisual(EnemyDefinition def)
        {
            float s = def.Height / 1.85f;
            _visual = new GameObject("Visual").transform;
            _visual.SetParent(transform, false);

            Color skinColor = Kind == EnemyKind.Boss ? new Color(0.42f, 0.28f, 0.22f) : new Color(0.36f, 0.4f, 0.28f);
            Color clothColor = Kind == EnemyKind.Brute ? new Color(0.2f, 0.16f, 0.12f) : Kind == EnemyKind.Runner ? new Color(0.34f, 0.1f, 0.1f) : new Color(0.17f, 0.19f, 0.15f);
            Material skin = MaterialCache.Get("zombie_skin_" + Kind, skinColor, 0.1f, 0.55f);
            Material cloth = MaterialCache.Get("zombie_cloth_" + Kind, clothColor, 0.05f, 0.4f);
            Material eye = MaterialCache.Get("zombie_eye", new Color(0.9f, 0.75f, 0.2f), 0.2f, 0.7f);

            float r = def.Radius;
            float h = def.Height;

            Part.Create(_visual, "Torso", new Vector3(0f, h * 0.58f, 0f), new Vector3(r * 1.8f, h * 0.44f, r * 1.1f), cloth);
            Part.Create(_visual, "Chest", new Vector3(0f, h * 0.66f, 0f), new Vector3(r * 1.5f, h * 0.24f, r * 1.0f), skin);
            _head = Part.Create(_visual, "Head", new Vector3(0f, h * 0.9f, 0f), new Vector3(r * 0.9f, h * 0.16f, r * 0.9f), skin).transform;
            Part.Create(_head, "EyeL", new Vector3(-r * 0.22f, h * 0.01f, -r * 0.42f), new Vector3(r * 0.16f, h * 0.03f, r * 0.16f), eye);
            Part.Create(_head, "EyeR", new Vector3(r * 0.22f, h * 0.01f, -r * 0.42f), new Vector3(r * 0.16f, h * 0.03f, r * 0.16f), eye);

            Part.Create(_visual, "ArmL", new Vector3(-r * 1.05f, h * 0.58f, 0f), new Vector3(r * 0.32f, h * 0.38f, r * 0.32f), skin);
            Part.Create(_visual, "ArmR", new Vector3(r * 1.05f, h * 0.58f, 0f), new Vector3(r * 0.32f, h * 0.38f, r * 0.32f), skin);
            Part.Create(_visual, "LegL", new Vector3(-r * 0.5f, h * 0.22f, 0f), new Vector3(r * 0.4f, h * 0.44f, r * 0.4f), cloth);
            Part.Create(_visual, "LegR", new Vector3(r * 0.5f, h * 0.22f, 0f), new Vector3(r * 0.4f, h * 0.44f, r * 0.4f), cloth);

            if (Kind == EnemyKind.Boss)
            {
                Material metal = MaterialCache.Get("boss_metal", new Color(0.25f, 0.22f, 0.2f), 0.8f, 0.6f);
                Part.Create(_visual, "Cleaver", new Vector3(r * 1.4f, h * 0.45f, -r * 0.5f), new Vector3(0.1f, h * 0.7f, r * 1.6f), metal);
                Part.Create(_head, "Horns", new Vector3(0f, h * 0.12f, 0f), new Vector3(r * 0.9f, h * 0.08f, r * 0.3f), metal);
            }

            _renderers = _visual.GetComponentsInChildren<Renderer>();
            for (int i = 0; i < _renderers.Length; i++) _baseMaterials.Add(_renderers[i].sharedMaterial);

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            _flashMaterial = new Material(shader);
            _flashMaterial.color = Color.white;
            _flashMaterial.EnableKeyword("_EMISSION");
            _flashMaterial.SetColor("_EmissionColor", Color.white * 2.5f);
        }

        private void Update()
        {
            if (Health == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
                ApplyFlash(_flashTimer > 0f);
            }

            if (_dying)
            {
                _deathTimer -= dt;
                _visual.localRotation = Quaternion.Euler(90f * Mathf.Clamp01(1f - _deathTimer / 0.6f), _visual.localEulerAngles.y, 0f);
                _visual.localScale = Vector3.one * Mathf.Clamp01(_deathTimer / 0.6f);
                if (_deathTimer <= 0f) Destroy(gameObject);
                return;
            }

            if (Health.IsDead) return;
            if (_director == null) return;

            if (_director.Session == null || _director.Session.IsOver || _director.Session.State == RunState.Paused)
            {
                return;
            }

            Vector3 playerPos = _director.PlayerPosition;
            Vector3 toPlayer = playerPos - transform.position;
            toPlayer.y = 0f;
            float distance = toPlayer.magnitude;
            EnemyDefinition def = EnemyCatalog.Get(Kind);

            float speed = def.Speed;
            if (Kind == EnemyKind.Boss)
            {
                speed *= BossAttacks.SpeedMultiplierForPhase(Health.Health01);
            }
            speed *= _director.Session.Waves.SpeedMultiplier;

            if (_staggerTimer > 0f)
            {
                _staggerTimer -= dt;
                speed *= 0.25f;
            }

            Vector3 move = Vector3.zero;
            if (distance > def.AttackRange * 0.8f)
            {
                V2 pos = new V2(transform.position.x, transform.position.z);
                V2 target = new V2(playerPos.x, playerPos.z);
                SteeringInput input = new SteeringInput();
                input.Position = pos;
                input.Target = target;
                input.Radius = def.Radius;
                input.Speed = speed;
                input.FlankChance = Kind == EnemyKind.Runner ? def.FlankChance : 0f;
                input.Seed = _animPhase;

                V2 desired = Steering.Seek(input, SharedObstacles);
                V2 flank = Steering.FlankOffset(input);
                V2 final = (desired + flank).Normalized;

                float slow = _burning ? 0.85f : 1f;
                move = new Vector3(final.X, 0f, final.Z) * speed * slow * dt * (1f + _staggerTimer * 0.6f);

                _wanderTimer -= dt;
                if (_wanderTimer <= 0f)
                {
                    _wanderTimer = _rng.Range(1.4f, 3.6f);
                    _wanderDir = new Vector3(_rng.Range(-1f, 1f), 0f, _rng.Range(-1f, 1f)).normalized;
                }
                if (speed < 0.3f)
                {
                    move += _wanderDir * dt * 0.8f;
                }

                move += new Vector3(Steering.Separate(pos, def.Radius, SharedObstacles).X, 0f, Steering.Separate(pos, def.Radius, SharedObstacles).Z) * dt * 1.5f;
            }

            transform.position += move;
            transform.position = new Vector3(Mathf.Clamp(transform.position.x, -99f, 99f), transform.position.y, Mathf.Clamp(transform.position.z, -99f, 99f));

            if (toPlayer.sqrMagnitude > 0.01f)
            {
                Quaternion look = Quaternion.LookRotation(toPlayer, Vector3.up);
                _visual.rotation = Quaternion.Slerp(_visual.rotation, look, 8f * dt);
            }

            _animPhase += dt * (Kind == EnemyKind.Runner ? 9f : 4.6f);
            float bob = Mathf.Sin(_animPhase) * 0.055f * def.Height * 0.55f;
            _visual.localPosition = new Vector3(0f, Mathf.Max(0f, bob), 0f);
            _visual.localRotation = _visual.localRotation * Quaternion.Euler(0f, 0f, Mathf.Sin(_animPhase) * (Kind == EnemyKind.Runner ? 6f : 2.5f));

            _attackTimer -= dt;
            if (Kind == EnemyKind.Boss) BossTick(dt, distance, playerPos, def);
            else if (distance <= def.AttackRange && _attackTimer <= 0f)
            {
                _attackTimer = def.AttackInterval;
                AttackPlayer(def.ContactDamage * _director.Session.Waves.DamageMultiplier);
            }

            if (_burning)
            {
                _burnGlow += dt * 6f;
                ApplyFlash(Mathf.Sin(_burnGlow) > 0f);
            }

            if (Vector3.Distance(transform.position, _lastPosition) < 0.02f) _stuckTimer += dt; else _stuckTimer = 0f;
            _lastPosition = transform.position;
        }

        private void BossTick(float dt, float distance, Vector3 playerPos, EnemyDefinition def)
        {
            _slamTimer -= dt;
            _fanTimer -= dt;

            if (!_secondPhaseAnnounced && Health.Health01 <= 0.5f)
            {
                _secondPhaseAnnounced = true;
                _flashTimer = 0.4f;
                if (_director != null) _director.Splash(transform.position);
            }

            if (distance <= BossAttacks.SlamRadius && _slamTimer <= 0f)
            {
                _slamTimer = BossAttacks.SlamCooldown / (Health.Health01 <= 0.5f ? 1.35f : 1f);
                _attackTimer = BossAttacks.SlamWindup;
                StartCoroutine(SlamAttack());
                return;
            }

            if (_fanTimer <= 0f && distance < 34f)
            {
                _fanTimer = BossAttacks.FanCooldown / (Health.Health01 <= 0.5f ? 1.4f : 1f);
                StartCoroutine(FanAttack());
                return;
            }

            if (distance <= def.AttackRange && _attackTimer <= 0f)
            {
                _attackTimer = def.AttackInterval;
                AttackPlayer(def.ContactDamage * _director.Session.Waves.DamageMultiplier);
            }
        }

        private System.Collections.IEnumerator SlamAttack()
        {
            yield return new WaitForSeconds(BossAttacks.SlamWindup);
            if (!IsAlive) yield break;
            if (_director == null) yield break;

            AudioSynth audio = _director.GetComponent<AudioSynth>();
            if (audio != null) audio.Slam();

            Vector3 pos = transform.position;
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "SlamRing";
            Collider c = ring.GetComponent<Collider>();
            if (c != null) Destroy(c);
            ring.transform.position = new Vector3(pos.x, 0.05f, pos.z);
            ring.transform.localScale = new Vector3(BossAttacks.SlamRadius * 2f, 0.02f, BossAttacks.SlamRadius * 2f);
            Material mat = MaterialCache.Get("slam_ring", new Color(0.5f, 0.1f, 0.08f, 0.7f), 0f, 0.2f);
            ring.GetComponent<Renderer>().material = mat;
            Destroy(ring, 0.35f);

            float damage = BossAttacks.SlamDamageAt(pos, _director.PlayerPosition);
            if (damage > 0f)
            {
                PlayerPawn pawn = _director.GetComponent<PlayerPawn>();
                if (pawn != null) pawn.TakeDamage(damage * _director.Session.Waves.DamageMultiplier);
                if (_director != null) _director.Splash(_director.PlayerPosition);
            }
        }

        private System.Collections.IEnumerator FanAttack()
        {
            yield return new WaitForSeconds(BossAttacks.FanWindup);
            if (!IsAlive || _director == null) yield break;

            float[] angles = BossAttacks.FanAngles(transform.position, _director.PlayerPosition);
            for (int i = 0; i < angles.Length; i++)
            {
                Vector3 dir = new Vector3(Mathf.Sin(angles[i] * Mathf.Deg2Rad), 0f, Mathf.Cos(angles[i] * Mathf.Deg2Rad));
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = "BossProjectile";
                Collider c = go.GetComponent<Collider>();
                if (c != null) Destroy(c);
                go.transform.position = transform.position + Vector3.up * 1.4f + dir * 1.6f;
                go.transform.localScale = Vector3.one * 0.32f;
                Material mat = MaterialCache.Get("boss_projectile", new Color(0.9f, 0.3f, 0.1f), 0f, 1f);
                go.GetComponent<Renderer>().sharedMaterial = mat;

                BossProjectile projectile = go.AddComponent<BossProjectile>();
                projectile.Direction = dir;
                projectile.Damage = BossAttacks.FanDamage * _director.Session.Waves.DamageMultiplier;
                projectile.Director = _director;
            }
        }

        private void AttackPlayer(float damage)
        {
            if (_director == null) return;
            PlayerPawn pawn = _director.GetComponent<PlayerPawn>();
            if (pawn == null)
            {
                GameObject player = GameObject.Find("Player");
                if (player != null) pawn = player.GetComponent<PlayerPawn>();
            }
            if (pawn != null) pawn.TakeDamage(damage);
        }

        public void TakeDamage(DamageInfo info, Vector3 hitPoint)
        {
            if (Health == null || Health.IsDead) return;
            DamageReport report = Health.Apply(info);
            if (report.AnyDamage)
            {
                _flashTimer = 0.08f;
                if (Kind != EnemyKind.Boss) _staggerTimer = Mathf.Min(0.25f, info.Amount * 0.01f);
            }
            if (report.Killed) Die(hitPoint);
        }

        public void SetBurning(bool burning)
        {
            _burning = burning;
            if (!burning && _flashTimer <= 0f) ApplyFlash(false);
        }

        private void ApplyFlash(bool on)
        {
            if (_renderers == null) return;
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] == null) continue;
                _renderers[i].sharedMaterial = on ? _flashMaterial : _baseMaterials[i];
            }
        }

        private void Die(Vector3 hitPoint)
        {
            if (_dying) return;
            _dying = true;
            _deathTimer = 0.6f;
            if (Health != null) Health.SetHealth(0f);
            if (_director != null) _director.OnEnemyKilled(this);
        }
    }

    /// <summary>Снаряд босса: летит по прямой, бьёт игрока.</summary>
    public sealed class BossProjectile : MonoBehaviour
    {
        public Vector3 Direction;
        public float Damage;
        public GameDirector Director;
        public float Speed = BossAttacks.FanSpeed;
        public float Life = 6f;

        private void Update()
        {
            float dt = Time.deltaTime;
            Life -= dt;
            if (Life <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            Vector3 step = Direction * Speed * dt;
            transform.position += step;

            if (Director == null)
            {
                Destroy(gameObject);
                return;
            }

            Vector3 playerPos = Director.PlayerPosition + Vector3.up * 0.9f;
            if (Vector3.Distance(transform.position, playerPos) < 0.9f)
            {
                PlayerPawn pawn = GameObject.Find("Player") == null ? null : GameObject.Find("Player").GetComponent<PlayerPawn>();
                if (pawn != null) pawn.TakeDamage(Damage);
                Destroy(gameObject);
            }
        }
    }

    public static class WorldObstacles
    {
        private static readonly List<Obstacle> _list = new List<Obstacle>(64);

        public static void Clear()
        {
            _list.Clear();
            EnemyAgentObstacles.Clear();
        }

        public static void Add(Vector3 center, float radius)
        {
            _list.Add(new Obstacle(new V2(center.x, center.z), radius));
        }

        public static IReadOnlyList<Obstacle> List
        {
            get { return _list; }
        }
    }

    internal static class EnemyAgentObstacles
    {
        public static void Clear()
        {
        }
    }
}
