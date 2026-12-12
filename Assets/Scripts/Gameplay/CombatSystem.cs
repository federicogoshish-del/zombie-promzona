using System.Collections.Generic;
using UnityEngine;
using ZombieCore;

namespace ZombieGame
{
    /// <summary>Снаряды: движение, рикошет, взрывы, поджигание, спираль.</summary>
    public sealed class CombatSystem : MonoBehaviour
    {
        private sealed class Projectile
        {
            public Transform View;
            public ProjectileSpec Spec;
            public Vector3 Direction;
            public Vector3 Position;
            public float Age;
            public float MaxAge;
            public int BouncesLeft;
            public bool Alive = true;
            public SpiralPath Spiral;
            public bool IsSpiral;
            public Transform Owner;
        }

        private readonly List<Projectile> _projectiles = new List<Projectile>(128);
        private readonly List<Light> _flashes = new List<Light>(16);
        private readonly Dictionary<EnemyAgent, BurnState> _burns = new Dictionary<EnemyAgent, BurnState>();

        private RunSession _session;
        private BloodSystem _blood;
        private CameraRig _rig;
        private AudioSynth _audio;
        private Rng _rng;
        private Transform _root;
        private Material _bulletMaterial;
        private Material _fireMaterial;

        public void Init(RunSession session, BloodSystem blood, CameraRig rig, Rng rng)
        {
            _session = session;
            _blood = blood;
            _rig = rig;
            _rng = rng;
            _audio = GetComponent<AudioSynth>();
            _root = new GameObject("ProjectileRoot").transform;
            _root.SetParent(transform, false);

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            _bulletMaterial = new Material(shader);
            _bulletMaterial.color = new Color(1f, 0.86f, 0.42f);
            _bulletMaterial.EnableKeyword("_EMISSION");
            _bulletMaterial.SetColor("_EmissionColor", new Color(1f, 0.6f, 0.1f) * 2.4f);

            _fireMaterial = new Material(shader);
            _fireMaterial.color = new Color(1f, 0.42f, 0.1f);
            _fireMaterial.EnableKeyword("_EMISSION");
            _fireMaterial.SetColor("_EmissionColor", new Color(1f, 0.35f, 0.05f) * 3f);
        }

        public void Fire(Vector3 origin, Vector3 direction, Transform owner)
        {
            if (_session == null) return;
            WeaponDefinition weapon = _session.Weapons.ActiveWeapon.Definition;
            ShotPattern pattern = ModuleCombiner.Build(weapon, _session.Modules, _rng);
            float damageScale = _session.Upgrades.PlayerDamageMultiplier;

            Vector3 flatDir = new Vector3(direction.x, 0f, direction.z);
            if (flatDir.sqrMagnitude < 0.0001f) flatDir = Vector3.forward;
            flatDir.Normalize();

            for (int i = 0; i < pattern.Shots.Length; i++)
            {
                ProjectileSpec spec = pattern.Shots[i];
                spec.Damage *= Mathf.Max(0.1f, damageScale);
                if (spec.ExplosionRadius > 0f) spec.ExplosionDamage *= Mathf.Max(0.1f, damageScale);
                if (spec.BurnDps > 0f) spec.BurnDps *= Mathf.Max(0.1f, damageScale);

                Vector3 dir;
                if (spec.Spiral)
                {
                    dir = Quaternion.Euler(0f, pattern.AnglesDeg[i], 0f) * flatDir;
                }
                else
                {
                    dir = Quaternion.Euler(0f, pattern.AnglesDeg[i], 0f) * flatDir;
                }

                Spawn(spec, origin + Vector3.up * 1.1f, dir, owner, spec.Spiral);
            }

            if (_rig != null) _rig.AddRecoil(pattern.Recoil * 0.35f);
        }

        private void Spawn(ProjectileSpec spec, Vector3 origin, Vector3 direction, Transform owner, bool spiral)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Bullet";
            Collider c = go.GetComponent<Collider>();
            if (c != null) Destroy(c);
            go.transform.SetParent(_root, false);
            go.transform.position = origin;
            float scale = spec.IsExplosive ? 0.19f : 0.09f;
            go.transform.localScale = Vector3.one * scale;
            go.GetComponent<Renderer>().sharedMaterial = spec.Ignites ? _fireMaterial : _bulletMaterial;

            Projectile p = new Projectile();
            p.View = go.transform;
            p.Spec = spec;
            p.Direction = direction.normalized;
            p.Position = origin;
            p.MaxAge = spec.Lifetime;
            p.BouncesLeft = spec.Bounces;
            p.Owner = owner;
            p.IsSpiral = spiral;
            if (spiral)
            {
                p.Spiral = SpiralPath.Create(0.4f, Mathf.Atan2(direction.z, direction.x) * Mathf.Rad2Deg, _rng.Chance(0.5f));
            }

            _projectiles.Add(p);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            UpdateBurns(dt);

            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                Projectile p = _projectiles[i];
                if (!p.Alive || p.View == null)
                {
                    if (p.View != null) Destroy(p.View.gameObject);
                    _projectiles.RemoveAt(i);
                    continue;
                }

                StepProjectile(p, dt);
                p.Age += dt;
                if (p.Age >= p.MaxAge) KillProjectile(p);
            }

            for (int i = _flashes.Count - 1; i >= 0; i--)
            {
                if (_flashes[i] == null) { _flashes.RemoveAt(i); continue; }
                _flashes[i].intensity -= dt * 22f;
                if (_flashes[i].intensity <= 0f)
                {
                    Destroy(_flashes[i].gameObject);
                    _flashes.RemoveAt(i);
                }
            }
        }

        private void StepProjectile(Projectile p, float dt)
        {
            float step = p.Spec.Speed * dt;
            Vector3 dir = p.Direction;

            if (p.IsSpiral)
            {
                Vector3 ownerPos = p.Owner == null ? Vector3.zero : p.Owner.position;
                Vector3 offset = p.Spiral.Step(dt, 2.6f);
                Vector3 ahead = ownerPos + offset;
                dir = (ahead - p.Position).normalized;
                step = Mathf.Max(step * 0.4f, 6f * dt);
            }

            float remaining = step;
            int guard = 0;
            while (remaining > 0.0001f && guard++ < 4)
            {
                float travel = Mathf.Min(remaining, 1.2f);
                Vector3 next = p.Position + dir * travel;

                RaycastHit hit;
                if (Physics.Raycast(p.Position, dir, out hit, travel + 0.12f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (hit.collider.transform.IsChildOf(p.Owner))
                    {
                        p.Position = next;
                        remaining -= travel;
                        continue;
                    }

                    bool isEnemy = hit.collider.GetComponentInParent<EnemyAgent>() != null;
                    HandleHit(p, hit.point, hit.normal, hit.collider, isEnemy);
                    if (!p.Alive) return;
                    next = hit.point - dir * 0.02f;
                    remaining -= (next - p.Position).magnitude;
                    p.Position = next;
                    dir = p.Direction;
                    continue;
                }

                p.Position = next;
                remaining -= travel;
            }

            p.View.position = p.Position;
        }

        private void HandleHit(Projectile p, Vector3 point, Vector3 normal, Collider collider, bool isEnemy)
        {
            EnemyAgent enemy = collider.GetComponentInParent<EnemyAgent>();
            if (isEnemy && enemy != null)
            {
                enemy.TakeDamage(DamageInfo.Of(p.Spec.Damage, DamageType.Bullet), point - p.Direction * 0.2f);
                if (p.Spec.Ignites) Ignite(enemy, p.Spec.BurnDps, p.Spec.BurnSeconds);
                if (_blood != null) _blood.SpawnBlood(point, p.Direction, 0.5f);
                if (_audio != null) _audio.Hit();
                if (_rig != null) _rig.Shake(0.08f);
                Explode(p, point);
                p.Alive = false;
                return;
            }

            Explode(p, point);

            if (p.BouncesLeft > 0 && !p.Spec.ExplodeOnBounce)
            {
                p.BouncesLeft--;
                Vector3 reflected = Vector3.Reflect(p.Direction, normal);
                reflected.y = 0f;
                p.Direction = reflected.normalized;
                p.Spec.Speed *= 0.85f;
                p.Spec.Damage *= 0.9f;
                p.Position = point + p.Direction * 0.25f;
                p.View.position = p.Position;
                return;
            }

            if (p.Spec.ExplodeOnBounce && p.BouncesLeft > 0)
            {
                p.BouncesLeft--;
                Vector3 reflected = Vector3.Reflect(p.Direction, normal);
                reflected.y = 0f;
                p.Direction = reflected.normalized;
                p.Position = point + p.Direction * 0.25f;
                p.View.position = p.Position;
                return;
            }

            p.Alive = false;
        }

        private void Explode(Projectile p, Vector3 point)
        {
            if (p.Spec.ExplosionRadius <= 0f) return;

            Collider[] hits = Physics.OverlapSphere(point, p.Spec.ExplosionRadius);
            for (int i = 0; i < hits.Length; i++)
            {
                EnemyAgent enemy = hits[i].GetComponentInParent<EnemyAgent>();
                if (enemy == null) continue;
                float dist = Vector3.Distance(point, enemy.transform.position);
                float falloff = 1f - Mathf.Clamp01(dist / p.Spec.ExplosionRadius) * 0.6f;
                enemy.TakeDamage(DamageInfo.Of(p.Spec.ExplosionDamage * falloff, DamageType.Explosion), point);
                if (p.Spec.ExplosionIgnites) Ignite(enemy, p.Spec.BurnDps, p.Spec.BurnSeconds);
            }

            if (_blood != null) _blood.Sparks(point, Vector3.up);
            if (_audio != null) _audio.Explosion();
            if (_rig != null) _rig.Shake(0.45f);
            Flash(point, p.Spec.ExplosionRadius);
        }

        private void Flash(Vector3 point, float radius)
        {
            GameObject go = new GameObject("ExplosionFlash");
            go.transform.SetParent(_root, false);
            go.transform.position = point + Vector3.up * 0.6f;
            Light light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = radius * 2.6f;
            light.intensity = 5.5f;
            light.color = new Color(1f, 0.55f, 0.2f);
            _flashes.Add(light);
        }

        private void Ignite(EnemyAgent enemy, float dps, float seconds)
        {
            if (enemy == null || dps <= 0f) return;
            _burns[enemy] = BurnState.Start(dps, seconds);
            enemy.SetBurning(true);
        }

        private void UpdateBurns(float dt)
        {
            if (_burns.Count == 0) return;
            List<EnemyAgent> dead = null;
            foreach (KeyValuePair<EnemyAgent, BurnState> pair in _burns)
            {
                EnemyAgent enemy = pair.Key;
                if (enemy == null || !enemy.IsAlive)
                {
                    if (dead == null) dead = new List<EnemyAgent>();
                    dead.Add(enemy);
                    continue;
                }
                BurnState state = pair.Value;
                float damage = state.Step(dt);
                if (damage > 0f)
                {
                    enemy.TakeDamage(DamageInfo.Of(damage, DamageType.Fire), enemy.transform.position);
                    if (_blood != null && _rng.Chance(0.25f)) _blood.Sparks(enemy.transform.position + Vector3.up, Vector3.up);
                }
                if (state.Remaining <= 0f)
                {
                    enemy.SetBurning(false);
                    if (dead == null) dead = new List<EnemyAgent>();
                    dead.Add(enemy);
                }
                else
                {
                    _burns[enemy] = state;
                }
            }
            if (dead != null)
            {
                for (int i = 0; i < dead.Count; i++)
                {
                    if (dead[i] != null) dead[i].SetBurning(false);
                    _burns.Remove(dead[i]);
                }
            }
        }

        private void KillProjectile(Projectile p)
        {
            p.Alive = false;
            if (p.Spec.IsExplosive && p.Spec.ExplosionDamage > 0f) Explode(p, p.Position);
            if (p.View != null) Destroy(p.View.gameObject);
        }

        public void OnLootPicked()
        {
            if (_audio != null) _audio.Pickup();
        }

        public void Clear()
        {
            for (int i = 0; i < _projectiles.Count; i++) if (_projectiles[i].View != null) Destroy(_projectiles[i].View.gameObject);
            _projectiles.Clear();
            _burns.Clear();
        }
    }
}
