using System.Collections.Generic;
using UnityEngine;
using ZombieCore;

namespace ZombieGame
{
    /// <summary>Враг: ходячий, бегун, толстяк и босс. Погоня, обход, ближняя атака.</summary>
    public sealed class EnemyAgent : MonoBehaviour
    {
        public static readonly List<EnemyAgent> Active = new List<EnemyAgent>(64);

        public EnemyDefinition Definition { get; private set; }
        public HealthPool Health { get; private set; }
        public bool IsDead { get; private set; }
        public bool IsBoss
        {
            get { return Definition != null && Definition.IsBoss; }
        }

        private static readonly List<V2> Neighbors = new List<V2>(32);

        private CharacterController _cc;
        private Transform _visual;
        private Renderer[] _renderers;
        private Color[] _baseColors;
        private MaterialPropertyBlock _block;
        private BossBrain _boss;
        private AttackGate _gate;
        private GameObject[] _flames;

        private float _burnTime;
        private float _burnDps;
        private float _burnTick;
        private float _flash;
        private float _stagger;
        private float _anim;
        private float _punch;
        private float _spawnGrow;
        private float _bossTimer;
        private float _roarTimer;
        private BossAction _queuedAction;
        private Vector3 _knock;
        private Vector3 _lastMoveDir;

        public static EnemyAgent Spawn(Transform parent, EnemyDefinition def, Vector3 position)
        {
            GameObject go = new GameObject("Enemy_" + def.Kind);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(position.x, 0.15f, position.z);
            go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

            EnemyAgent agent = go.AddComponent<EnemyAgent>();
            agent.Definition = def;
            agent.Health = new HealthPool(def.MaxHealth);
            agent._gate = new AttackGate(def.AttackInterval, false);
            agent._block = new MaterialPropertyBlock();
            agent._spawnGrow = 0f;

            CharacterController cc = go.AddComponent<CharacterController>();
            cc.radius = Mathf.Max(0.3f, def.Radius);
            cc.height = Mathf.Max(1.6f, def.Height);
            cc.center = new Vector3(0f, def.Height * 0.5f, 0f);
            cc.slopeLimit = 50f;
            cc.stepOffset = 0.45f;
            agent._cc = cc;

            if (def.IsBoss)
            {
                agent._boss = new BossBrain();
                agent._boss.Reset();
            }

            agent.BuildVisuals();
            Geo.SetLayer(go, Geo.LayerEnemy);
            Active.Add(agent);
            return agent;
        }

        private void BuildVisuals()
        {
            _visual = Geo.Empty(transform, "Visual", Vector3.zero).transform;
            Color skin;
            switch (Definition.Kind)
            {
                case EnemyKind.Runner: skin = Palette.RunnerSkin; break;
                case EnemyKind.Brute: skin = Palette.BruteSkin; break;
                case EnemyKind.Boss: skin = Palette.BossSkin; break;
                default: skin = Palette.ZombieSkin; break;
            }
            Material flesh = Mat.Solid(skin, 0.18f);
            Material cloth = Mat.Solid(new Color(0.10f, 0.10f, 0.10f), 0.08f);
            Material bone = Mat.Solid(new Color(0.55f, 0.50f, 0.40f), 0.2f);

            if (Definition.Kind == EnemyKind.Boss)
            {
                _visual.localRotation = Quaternion.Euler(0f, 0f, 0f);
                Geo.Sphere(_visual, "Torso", new Vector3(0f, 2.7f, 0f), 2.9f, flesh, false);
                Geo.Sphere(_visual, "Belly", new Vector3(0f, 2.1f, 0.35f), 2.5f, Mat.Solid(skin * 0.85f), false);
                Geo.Sphere(_visual, "Head", new Vector3(0f, 4.65f, 0.25f), 1.05f, flesh, false);
                Geo.Box(_visual, "Jaw", new Vector3(0f, 4.35f, 0.6f), new Vector3(0.8f, 0.35f, 0.5f), bone, 0f, false);
                for (int s = -1; s <= 1; s += 2)
                {
                    Geo.Sphere(_visual, "Eye", new Vector3(s * 0.26f, 4.8f, 0.68f), 0.2f, Mat.Emissive(new Color(1f, 0.15f, 0.08f), 6f), false);
                    Geo.Box(_visual, "Arm", new Vector3(s * 1.55f, 2.75f, 0.1f), new Vector3(0.7f, 2.3f, 0.7f), flesh, 0f, false);
                    Geo.Box(_visual, "Spike", new Vector3(s * 1.1f, 4.05f, -0.3f), new Vector3(0.28f, 1.2f, 0.28f), bone, 0f, false).transform.localRotation = Quaternion.Euler(0f, 0f, s * 24f);
                    Geo.Box(_visual, "Leg", new Vector3(s * 0.7f, 0.75f, 0f), new Vector3(0.8f, 1.5f, 0.85f), cloth, 0f, false);
                }
                Geo.Box(_visual, "Cleaver", new Vector3(1.6f, 1.55f, 0.55f), new Vector3(0.22f, 2.4f, 1.5f), Mat.Solid(new Color(0.4f, 0.42f, 0.44f), 0.5f, 0.6f), 0f, false);
                Geo.Box(_visual, "CleaverEdge", new Vector3(1.6f, 1.5f, 1.32f), new Vector3(0.16f, 2.3f, 0.12f), Mat.Emissive(new Color(0.8f, 0.85f, 0.9f), 0.6f), 0f, false);
            }
            else if (Definition.Kind == EnemyKind.Brute)
            {
                Geo.Sphere(_visual, "Belly", new Vector3(0f, 1.35f, 0f), 2.2f, flesh, false);
                Geo.Sphere(_visual, "Head", new Vector3(0f, 2.3f, 0.35f), 0.62f, flesh, false);
                Geo.Sphere(_visual, "EyeL", new Vector3(-0.16f, 2.36f, 0.75f), 0.12f, Mat.Emissive(new Color(1f, 0.5f, 0.15f), 4f), false);
                Geo.Sphere(_visual, "EyeR", new Vector3(0.16f, 2.36f, 0.75f), 0.12f, Mat.Emissive(new Color(1f, 0.5f, 0.15f), 4f), false);
                for (int s = -1; s <= 1; s += 2)
                {
                    Geo.Box(_visual, "Arm", new Vector3(s * 1.05f, 1.25f, 0.1f), new Vector3(0.55f, 1.25f, 0.55f), flesh, 0f, false);
                    Geo.Box(_visual, "Leg", new Vector3(s * 0.42f, 0.4f, 0f), new Vector3(0.5f, 0.8f, 0.5f), cloth, 0f, false);
                }
            }
            else
            {
                GameObject torso = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                torso.name = "Torso";
                torso.transform.SetParent(_visual, false);
                torso.transform.localPosition = new Vector3(0f, Definition.Height * 0.52f, 0f);
                torso.transform.localScale = new Vector3(Definition.Radius * 1.7f, Definition.Height * 0.36f, Definition.Radius * 1.4f);
                torso.GetComponent<Renderer>().sharedMaterial = flesh;
                Geo.RemoveColliders(torso);

                float headY = Definition.Height * 0.93f;
                Geo.Sphere(_visual, "Head", new Vector3(0f, headY, 0.06f), Definition.Radius * 0.95f, flesh, false);
                Geo.Sphere(_visual, "EyeL", new Vector3(-0.12f, headY + 0.05f, Definition.Radius * 0.42f), 0.1f, Mat.Emissive(new Color(1f, 0.65f, 0.2f), 4f), false);
                Geo.Sphere(_visual, "EyeR", new Vector3(0.12f, headY + 0.05f, Definition.Radius * 0.42f), 0.1f, Mat.Emissive(new Color(1f, 0.65f, 0.2f), 4f), false);

                for (int s = -1; s <= 1; s += 2)
                {
                    GameObject arm = Geo.Box(_visual, "Arm", new Vector3(s * Definition.Radius * 1.15f, Definition.Height * 0.62f, 0.12f), new Vector3(0.16f, Definition.Height * 0.42f, 0.16f), flesh, 0f, false);
                    arm.transform.localRotation = Quaternion.Euler(Definition.Kind == EnemyKind.Runner ? -45f : -12f, 0f, s * 8f);
                    Geo.Box(_visual, "Leg", new Vector3(s * Definition.Radius * 0.45f, Definition.Height * 0.19f, 0f), new Vector3(Definition.Radius * 0.55f, Definition.Height * 0.38f, Definition.Radius * 0.55f), cloth, 0f, false);
                }
                Geo.Box(_visual, "Rag", new Vector3(0f, Definition.Height * 0.45f, 0f), new Vector3(Definition.Radius * 1.8f, Definition.Height * 0.3f, Definition.Radius * 1.5f), cloth, 0f, false);
                if (Definition.Kind == EnemyKind.Runner)
                {
                    _visual.localRotation = Quaternion.Euler(-14f, 0f, 0f);
                }
            }

            _renderers = _visual.GetComponentsInChildren<Renderer>(true);
            _baseColors = new Color[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
            {
                Material m = _renderers[i].sharedMaterial;
                _baseColors[i] = m != null && m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
            }

            _flames = new GameObject[3];
            for (int i = 0; i < _flames.Length; i++)
            {
                _flames[i] = Geo.Box(_visual, "BurnFlame", new Vector3(Random.Range(-0.4f, 0.4f) * Definition.Radius, Definition.Height * Random.Range(0.45f, 0.9f), 0f), Vector3.one * (0.16f * Definition.Radius + 0.06f), Mat.Emissive(new Color(1f, 0.4f, 0.08f), 4f), 0f, false);
                _flames[i].SetActive(false);
            }
        }

        private void Update()
        {
            if (IsDead) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            _anim += dt * Mathf.Lerp(1.6f, 5f, Definition.MoveSpeed / 6f);
            UpdateBurn(dt);
            if (IsDead) return;
            UpdateFlash(dt);
            _gate.Tick(dt);
            if (_roarTimer > 0f)
            {
                _roarTimer -= dt;
                if (_roarTimer <= 0f) Sfx.Play(AudioSynth.Growl, transform.position, 0.5f, Random.Range(0.75f, 0.95f));
            }

            PlayerPawn player = PlayerPawn.I;
            if (_stagger > 0f)
            {
                _stagger -= dt;
                MoveCC(Vector3.zero, dt);
                Animate(dt);
                return;
            }
            if (player == null || player.Dead)
            {
                MoveCC(Vector3.zero, dt);
                Animate(dt);
                return;
            }

            Vector3 to = player.transform.position - transform.position;
            to.y = 0f;
            float dist = to.magnitude;

            if (dist > 75f)
            {
                MoveCC(Vector3.zero, dt);
                Animate(dt);
                return;
            }

            if (Definition.IsBoss) BossUpdate(dt, dist, to, player);
            else ChaseUpdate(dt, dist, to, player);

            Animate(dt);
        }

        private void ChaseUpdate(float dt, float dist, Vector3 to, PlayerPawn player)
        {
            float reach = Definition.AttackRange + Definition.Radius;
            if (dist <= reach)
            {
                FaceDirection(to);
                MoveCC(Vector3.zero, dt);
                TryMelee(dist, player);
                return;
            }

            Vector3 target = player.transform.position;
            if (Definition.FlankBias > 0.5f && dist > 7f)
            {
                float side = ((GetInstanceID() & 2) == 0) ? 1f : -1f;
                V2 flank = Steering.FlankTarget(
                    new V2(player.transform.position.x, player.transform.position.z),
                    new V2(player.AimDirection.x, player.AimDirection.z),
                    side, 4.5f);
                target = new Vector3(flank.X, transform.position.y, flank.Z);
            }

            Vector3 move = ComputeMove(target);
            MoveCC(move, dt);
            FaceDirection(move.sqrMagnitude > 0.01f ? move : to);
        }

        private void BossUpdate(float dt, float dist, Vector3 to, PlayerPawn player)
        {
            _boss.SetHealthFraction(Health.Health01);

            if (_bossTimer > 0f)
            {
                _bossTimer -= dt;
                if (_bossTimer <= 0f) ExecuteBossAction(dist, to);
            }
            else
            {
                BossAction action = _boss.Step(dt, dist);
                if (action == BossAction.Slam)
                {
                    _queuedAction = BossAction.Slam;
                    _bossTimer = 0.7f;
                    Sfx.Play(AudioSynth.BossRoar, transform.position, 0.7f, 0.7f);
                }
                else if (action == BossAction.Volley)
                {
                    _queuedAction = BossAction.Volley;
                    _bossTimer = 0.45f;
                    Sfx.Play(AudioSynth.Growl, transform.position, 0.55f, 0.6f);
                }
            }

            float reach = Definition.AttackRange + Definition.Radius;
            if (dist > reach * 0.9f)
            {
                Vector3 target = player.transform.position;
                Vector3 move = ComputeMove(target) * 0.85f;
                MoveCC(move, dt);
                FaceDirection(to);
            }
            else
            {
                FaceDirection(to);
                MoveCC(Vector3.zero, dt);
                if (TryMelee(dist, player) && GameDirector.I != null)
                {
                    GameDirector.I.Hud.ShowHint("Мясник бьёт!", 0.6f);
                }
            }
        }

        private void ExecuteBossAction(float dist, Vector3 to)
        {
            if (_queuedAction == BossAction.Slam)
            {
                float radius = _boss.SlamRadius;
                Sfx.Play(AudioSynth.Slam, transform.position, 0.9f, 0.85f);
                BloodSystem.I.SpawnExplosion(transform.position + Vector3.up * 0.2f, radius * 0.55f);
                ShockwaveFx.Spawn(transform, transform.position + Vector3.up * 0.15f, radius);
                if (PlayerPawn.I != null && Vector3.Distance(PlayerPawn.I.transform.position, transform.position) <= radius)
                {
                    PlayerPawn.I.TakeDamage(_boss.SlamDamageCurrent, DamageType.Melee, false);
                }
                if (CameraRig.I != null)
                {
                    float d = PlayerPawn.I != null ? Vector3.Distance(PlayerPawn.I.transform.position, transform.position) : 30f;
                    CameraRig.I.AddShake(Mathf.Clamp01(1f - d / (radius * 2.2f)) * 1f);
                }
            }
            else if (_queuedAction == BossAction.Volley)
            {
                int count = _boss.VolleyCount;
                Vector3 origin = transform.position + Vector3.up * 2.8f;
                Vector3 aim = PlayerPawn.I != null
                    ? PlayerPawn.I.transform.position + Vector3.up * 1f - origin
                    : transform.forward;
                if (aim.sqrMagnitude < 0.01f) aim = transform.forward;
                aim.Normalize();
                for (int i = 0; i < count; i++)
                {
                    float angle = -40f + (80f / Mathf.Max(1, count - 1)) * i;
                    Vector3 shotDir = (Quaternion.Euler(0f, angle, 0f) * aim).normalized;
                    if (CombatSystem.I != null)
                    {
                        CombatSystem.I.FireEnemy(origin + shotDir * 1.6f, shotDir, _boss.VolleyDamageCurrent, 17f, 0.32f);
                    }
                }
                Sfx.Play(AudioSynth.BossRoar, transform.position, 0.8f, 0.8f);
                if (CameraRig.I != null) CameraRig.I.AddShake(0.35f);
            }
            _queuedAction = BossAction.None;
        }

        private bool TryMelee(float dist, PlayerPawn player)
        {
            if (!_gate.TryConsume()) return false;
            _punch = 0.3f;
            Sfx.Play(AudioSynth.HitFlesh, transform.position, 0.5f, Random.Range(0.7f, 0.95f));
            if (player != null && dist <= Definition.AttackRange + Definition.Radius + 1f)
            {
                player.TakeDamage(Definition.Damage, DamageType.Melee, false);
            }
            return true;
        }

        private Vector3 ComputeMove(Vector3 target)
        {
            V2 pos = new V2(transform.position.x, transform.position.z);
            V2 tgt = new V2(target.x, target.z);
            V2 desired = Steering.Seek(pos, tgt, Definition.MoveSpeed);
            V2 avoided = Steering.Avoid(pos, desired, World.Obstacles, 2.2f + Definition.Radius);

            Neighbors.Clear();
            for (int i = 0; i < Active.Count; i++)
            {
                EnemyAgent other = Active[i];
                if (other == this || other.IsDead) continue;
                if (Vector3.Distance(other.transform.position, transform.position) > 6f) continue;
                Neighbors.Add(new V2(other.transform.position.x, other.transform.position.z));
            }
            V2 sep = Steering.Separation(pos, Neighbors, Definition.Radius + 1.3f) * 2.4f;

            Vector3 result = new Vector3(avoided.X + sep.X, 0f, avoided.Z + sep.Z);
            if (result.sqrMagnitude < 0.01f && desired.SqrMagnitude > 0.01f)
            {
                result = new Vector3(desired.X, 0f, desired.Z);
            }
            float maxSpeed = Definition.MoveSpeed * (GameDirector.I != null ? GameDirector.I.EnemySpeedScale : 1f);
            return Vector3.ClampMagnitude(result, Mathf.Max(0.6f, maxSpeed));
        }

        private void MoveCC(Vector3 planar, float dt)
        {
            if (_cc == null) return;
            _lastMoveDir = planar;
            Vector3 move = new Vector3(planar.x, -8f, planar.z) + _knock;
            _cc.Move(move * dt);
            _knock = Vector3.MoveTowards(_knock, Vector3.zero, dt * 11f);

            Vector3 p = transform.position;
            float limit = World.PlayableHalf;
            p.x = Mathf.Clamp(p.x, -limit, limit);
            p.z = Mathf.Clamp(p.z, -limit, limit);
            if ((p - transform.position).sqrMagnitude > 0.0001f)
            {
                _cc.enabled = false;
                transform.position = p;
                _cc.enabled = true;
            }
        }

        private void FaceDirection(Vector3 dir)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) return;
            Quaternion target = Quaternion.LookRotation(dir.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, Time.deltaTime * (Definition.IsBoss ? 3.5f : 9f));
        }

        private void Animate(float dt)
        {
            if (_visual == null) return;
            _spawnGrow = Mathf.MoveTowards(_spawnGrow, 1f, dt * 3.5f);
            float scale = Mathf.Lerp(0.55f, 1f, _spawnGrow);
            _visual.localScale = new Vector3(scale, scale, scale);

            float bob = Mathf.Abs(Mathf.Sin(_anim * 5f)) * 0.05f * (Definition.IsBoss ? 2f : 1f);
            float sway = Mathf.Sin(_anim * 2.4f) * 2.6f;
            _punch = Mathf.MoveTowards(_punch, 0f, dt * 3f);
            Vector3 lunge = _visual.forward * (_punch * 0.55f);
            _visual.localPosition = new Vector3(0f, bob, 0f) + lunge * 0.4f;
            if (Definition.Kind != EnemyKind.Runner)
            {
                _visual.localRotation = Quaternion.Euler(0f, 0f, sway);
            }

            if (_burnTime > 0f && _flames != null)
            {
                for (int i = 0; i < _flames.Length; i++)
                {
                    if (_flames[i] == null) continue;
                    if (!_flames[i].activeSelf) _flames[i].SetActive(true);
                    float s = 0.12f + Mathf.PerlinNoise(Time.time * 9f + i, i * 3f) * 0.18f;
                    _flames[i].transform.localScale = Vector3.one * s * (Definition.Radius + 0.5f);
                }
            }
        }

        private void UpdateFlash(float dt)
        {
            if (_flash <= 0f || _renderers == null) return;
            _flash = Mathf.MoveTowards(_flash, 0f, dt * 5.5f);
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] == null) continue;
                Color c = Color.Lerp(_baseColors[i], new Color(1f, 0.85f, 0.75f), _flash * 0.9f);
                _renderers[i].GetPropertyBlock(_block);
                _block.SetColor("_BaseColor", c);
                _block.SetColor("_Color", c);
                _renderers[i].SetPropertyBlock(_block);
            }
        }

        private void UpdateBurn(float dt)
        {
            if (_burnTime <= 0f) return;
            _burnTime -= dt;
            _burnTick -= dt;
            if (_burnTick <= 0f)
            {
                _burnTick = 0.25f;
                DamageReport r = Health.Apply(DamageInfo.Of(_burnDps * 0.25f, DamageType.Fire, true));
                if (r.Killed)
                {
                    Die(Vector3.up);
                    return;
                }
                BloodSystem.I.SpawnSparks(transform.position + Vector3.up * 1f, Vector3.up, 2);
            }
            if (_burnTime <= 0f && _flames != null)
            {
                for (int i = 0; i < _flames.Length; i++) if (_flames[i] != null) _flames[i].SetActive(false);
            }
        }

        public void ApplyBurn(float dps, float seconds)
        {
            if (dps <= 0f || seconds <= 0f || IsDead) return;
            _burnDps = Mathf.Max(_burnDps, dps);
            _burnTime = Mathf.Max(_burnTime, seconds);
            _burnTick = Mathf.Min(_burnTick <= 0f ? 0.05f : _burnTick, 0.05f);
        }

        public void TakeDamage(DamageInfo info, Vector3 point, Vector3 direction)
        {
            if (IsDead) return;
            DamageReport report = Health.Apply(info);
            _flash = Mathf.Clamp01(_flash + 0.9f);
            float knockScale = Definition.IsBoss ? 0.02f : 0.28f;
            _knock += direction.normalized * Mathf.Clamp(info.Amount * knockScale, 0f, 5f);
            if (!Definition.IsBoss && info.Amount > Definition.MaxHealth * 0.2f)
            {
                _stagger = Mathf.Max(_stagger, 0.16f);
            }

            if (report.AnyDamage)
            {
                BloodSystem.I.SpawnBlood(point, -direction, Mathf.Clamp(info.Amount / 18f, 0.35f, 2.4f), Palette.BloodBright);
                BloodSystem.I.SpawnSparks(point, -direction, 2);
                Sfx.Play(AudioSynth.HitFlesh, point, 0.35f, Random.Range(0.75f, 1.15f));
                if (GameDirector.I != null) GameDirector.I.NotifyHit();
                if (report.Killed) Die(direction);
            }
        }

        private void Die(Vector3 direction)
        {
            if (IsDead) return;
            IsDead = true;
            Active.Remove(this);
            if (_cc != null) _cc.enabled = false;
            Vector3 center = transform.position + Vector3.up * (Definition.Height * 0.45f);
            BloodSystem.I.SpawnBlood(transform.position + Vector3.up * 0.2f, Vector3.up, Definition.IsBoss ? 3.4f : 1.6f, Palette.Blood);
            BloodSystem.I.SpawnGibs(center, direction + Vector3.up * 0.4f, Definition.IsBoss ? 26 : 7, Definition.IsBoss ? 1.9f : 1f);
            BloodSystem.I.SpawnDecal(new Vector3(transform.position.x, 0.033f, transform.position.z), Definition.IsBoss ? 6f : 2.2f, Palette.Blood);
            if (GameDirector.I != null) GameDirector.I.OnEnemyKilled(this);
            Destroy(gameObject, 0.02f);
        }

        private void OnDestroy()
        {
            Active.Remove(this);
        }

        public void ForceRemove()
        {
            Active.Remove(this);
            Destroy(gameObject);
        }
    }

    /// <summary>Расходящееся кольцо удара босса.</summary>
    public sealed class ShockwaveFx : MonoBehaviour
    {
        private float _life;
        private float _maxLife = 0.45f;
        private float _radius;
        private Transform _ring;
        private Renderer _renderer;

        public static void Spawn(Transform parent, Vector3 position, float radius)
        {
            GameObject go = new GameObject("Shockwave");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            ShockwaveFx fx = go.AddComponent<ShockwaveFx>();
            fx._radius = radius;
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "Ring";
            ring.transform.SetParent(go.transform, false);
            ring.transform.localPosition = Vector3.up * 0.1f;
            ring.transform.localScale = new Vector3(0.4f, 0.02f, 0.4f);
            Geo.RemoveColliders(ring);
            fx._renderer = ring.GetComponent<Renderer>();
            fx._renderer.sharedMaterial = Mat.Transparent(new Color(1f, 0.35f, 0.1f, 0.6f), true);
            fx._ring = ring.transform;
        }

        private void Update()
        {
            _life += Time.deltaTime;
            float t = Mathf.Clamp01(_life / _maxLife);
            if (_ring != null)
            {
                float scale = Mathf.Lerp(1f, _radius * 2f, t);
                _ring.localScale = new Vector3(scale, 0.02f, scale);
            }
            if (_renderer != null)
            {
                _renderer.sharedMaterial.color = new Color(1f, 0.35f, 0.1f, 1f - t);
            }
            if (_life >= _maxLife) Destroy(gameObject);
        }
    }
}
