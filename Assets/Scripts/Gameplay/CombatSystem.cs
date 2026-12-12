using UnityEngine;
using ZombieCore;

namespace ZombieGame
{
    /// <summary>Снаряды, попадания, рикошет, взрывы, поджигание и спираль.</summary>
    public sealed class CombatSystem : MonoBehaviour
    {
        public static CombatSystem I;

        private const int PoolSize = 180;
        private const int PlayerMask = (1 << 8) | (1 << 0);
        private const int EnemyMask = (1 << 9) | (1 << 0);

        private sealed class Bullet
        {
            public GameObject Go;
            public TrailRenderer Trail;
            public ProjectileSpec Spec;
            public Vector3 Position;
            public Vector3 Velocity;
            public Vector3 SpiralCenter;
            public SpiralPath Spiral;
            public float Life;
            public float DamageScale;
            public int Bounces;
            public int Mask;
            public bool FromPlayer;
            public bool Active;
            public bool SpiralActive;
        }

        private Bullet[] _pool;
        private int _cursor;
        private Transform _root;
        private Material _playerMat;
        private Material _explosiveMat;
        private Material _spiralMat;
        private Material _enemyMat;
        private Material _trailPlayer;
        private Material _trailEnemy;

        public static CombatSystem Create(Transform parent)
        {
            GameObject go = new GameObject("CombatSystem");
            go.transform.SetParent(parent, false);
            CombatSystem sys = go.AddComponent<CombatSystem>();
            sys.Build();
            return sys;
        }

        private void Build()
        {
            I = this;
            _root = transform;
            _playerMat = Mat.Emissive(new Color(1f, 0.78f, 0.32f), 3.2f);
            _explosiveMat = Mat.Emissive(new Color(1f, 0.35f, 0.10f), 3.4f);
            _spiralMat = Mat.Emissive(new Color(0.65f, 0.35f, 1f), 3.2f);
            _enemyMat = Mat.Emissive(new Color(0.55f, 1f, 0.35f), 2.6f);
            _trailPlayer = Mat.Emissive(new Color(1f, 0.7f, 0.25f), 2f);
            _trailEnemy = Mat.Emissive(new Color(0.5f, 1f, 0.3f), 2f);

            _pool = new Bullet[PoolSize];
            for (int i = 0; i < PoolSize; i++)
            {
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = "Projectile";
                go.transform.SetParent(_root, false);
                go.transform.localScale = Vector3.one * 0.16f;
                Geo.RemoveColliders(go);
                Renderer r = go.GetComponent<Renderer>();
                r.sharedMaterial = _playerMat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                TrailRenderer trail = go.AddComponent<TrailRenderer>();
                trail.time = 0.075f;
                trail.startWidth = 0.13f;
                trail.endWidth = 0f;
                trail.numCapVertices = 2;
                trail.material = _trailPlayer;
                trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                trail.autodestruct = false;
                go.SetActive(false);
                Bullet b = new Bullet();
                b.Go = go;
                b.Trail = trail;
                _pool[i] = b;
            }
        }

        public void FirePlayer(ShotPattern pattern, Vector3 origin, Vector3 aimDirection, float damageScale, Vector3 playerPosition)
        {
            if (pattern == null) return;
            aimDirection.y = 0f;
            if (aimDirection.sqrMagnitude < 0.001f) aimDirection = Vector3.forward;
            aimDirection.Normalize();
            float baseAngle = Mathf.Atan2(aimDirection.z, aimDirection.x) * Mathf.Rad2Deg;

            for (int i = 0; i < pattern.Shots.Length; i++)
            {
                ProjectileSpec spec = pattern.Shots[i];
                spec.Damage *= damageScale;
                spec.ExplosionDamage *= damageScale;
                spec.BurnDps *= damageScale;
                float angle = baseAngle + pattern.AnglesDeg[i];
                Vector3 dir = new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad), 0f, Mathf.Sin(angle * Mathf.Deg2Rad));
                Material mat = spec.IsExplosive ? _explosiveMat : (spec.Spiral ? _spiralMat : _playerMat);
                Vector3 spawn = origin;
                if (spec.Spiral)
                {
                    spawn = playerPosition + Vector3.up * 1.1f;
                }
                Bullet b = Spawn(spec, spawn, dir, true, PlayerMask, damageScale, mat, _trailPlayer);
                if (b == null) continue;
                if (spec.Spiral)
                {
                    b.SpiralActive = true;
                    b.SpiralCenter = playerPosition + Vector3.up * 1.1f;
                    b.Spiral = SpiralPath.Create(0.9f, angle, ((int)angle) % 2 == 0);
                    b.Position = b.SpiralCenter + new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad), 0f, Mathf.Sin(angle * Mathf.Deg2Rad)) * 0.9f;
                    b.Go.transform.position = b.Position;
                }
            }
        }

        public void FireEnemy(Vector3 origin, Vector3 direction, float damage, float speed, float size = 0.28f)
        {
            ProjectileSpec spec = new ProjectileSpec();
            spec.Damage = damage;
            spec.Speed = speed;
            spec.Lifetime = 4.5f;
            spec.Radius = 0.2f;
            spec.Bounces = 0;
            spec.ExplosionRadius = 0f;
            spec.BurnDps = 0f;
            spec.BurnSeconds = 0f;
            Bullet b = Spawn(spec, origin, direction.normalized, false, EnemyMask, 1f, _enemyMat, _trailEnemy);
            if (b != null) b.Go.transform.localScale = Vector3.one * size;
        }

        private Bullet Spawn(ProjectileSpec spec, Vector3 position, Vector3 direction, bool fromPlayer, int mask, float damageScale, Material mat, Material trailMat)
        {
            Bullet b = _pool[_cursor];
            _cursor = (_cursor + 1) % _pool.Length;
            b.Spec = spec;
            b.Position = position;
            b.Velocity = direction * spec.Speed;
            b.Life = spec.Lifetime;
            b.DamageScale = damageScale;
            b.Bounces = spec.Bounces;
            b.Mask = mask;
            b.FromPlayer = fromPlayer;
            b.Active = true;
            b.SpiralActive = false;
            b.Go.SetActive(true);
            b.Go.transform.position = position;
            b.Go.transform.localScale = Vector3.one * (spec.IsExplosive ? 0.22f : 0.16f);
            b.Go.transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
            Renderer r = b.Go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            b.Trail.material = trailMat;
            b.Trail.Clear();
            b.Trail.emitting = true;
            return b;
        }

        private void Despawn(Bullet b)
        {
            if (!b.Active) return;
            b.Active = false;
            b.Go.SetActive(false);
            b.Trail.emitting = false;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            for (int i = 0; i < _pool.Length; i++)
            {
                Bullet b = _pool[i];
                if (b == null || !b.Active) continue;

                b.Life -= dt;
                Vector3 next;
                if (b.SpiralActive)
                {
                    V2 offset = b.Spiral.Step(dt, 6.5f);
                    next = b.SpiralCenter + new Vector3(offset.X, 0f, offset.Z);
                }
                else
                {
                    next = b.Position + b.Velocity * dt;
                }

                Vector3 delta = next - b.Position;
                float dist = delta.magnitude;
                if (dist > 0.0005f)
                {
                    Vector3 dir = delta / dist;
                    RaycastHit hit;
                    if (Physics.SphereCast(b.Position, b.Spec.Radius + 0.04f, dir, out hit, dist, b.Mask, QueryTriggerInteraction.Ignore))
                    {
                        HandleHit(b, hit, dir);
                    }
                    else
                    {
                        b.Position = next;
                    }
                }

                if (!b.Active) continue;
                b.Go.transform.position = b.Position;
                if (!b.SpiralActive && b.Velocity.sqrMagnitude > 0.01f)
                {
                    b.Go.transform.rotation = Quaternion.LookRotation(b.Velocity.normalized, Vector3.up);
                }
                else if (b.SpiralActive)
                {
                    b.Go.transform.Rotate(Vector3.forward, 720f * dt, Space.Self);
                }

                if (b.Life <= 0f)
                {
                    if (b.Spec.IsExplosive) Explode(b.Position, b.Spec.ExplosionRadius, b.Spec.ExplosionDamage, b.Spec.ExplosionIgnites, b.FromPlayer);
                    Despawn(b);
                }
            }
        }

        private bool HandleHit(Bullet b, RaycastHit hit, Vector3 dir)
        {
            Vector3 point = hit.point;
            Vector3 normal = hit.normal;
            EnemyAgent enemy = hit.collider.GetComponentInParent<EnemyAgent>();
            PlayerPawn player = hit.collider.GetComponentInParent<PlayerPawn>();

            if (enemy != null && b.FromPlayer)
            {
                if (!enemy.IsDead)
                {
                    enemy.TakeDamage(DamageInfo.Of(b.Spec.Damage, DamageType.Bullet), point, dir);
                    if (b.Spec.Ignites) enemy.ApplyBurn(b.Spec.BurnDps, b.Spec.BurnSeconds);
                    BloodSystem.I.SpawnBlood(point, -dir, Mathf.Clamp(b.Spec.Damage / 16f, 0.4f, 2f), Palette.BloodBright);
                    BloodSystem.I.SpawnSparks(point, -dir, 3);
                }
                if (b.Spec.IsExplosive)
                {
                    Explode(point, b.Spec.ExplosionRadius, b.Spec.ExplosionDamage, b.Spec.ExplosionIgnites, true);
                    Despawn(b);
                    return true;
                }
                if (b.Bounces > 0)
                {
                    b.Bounces--;
                    b.Velocity = Vector3.Reflect(b.Velocity, normal).normalized * b.Spec.Speed;
                    b.Position = point + normal * 0.2f;
                    return true;
                }
                Despawn(b);
                return true;
            }

            if (player != null && !b.FromPlayer)
            {
                player.TakeDamage(b.Spec.Damage, DamageType.Bullet, false);
                BloodSystem.I.SpawnSparks(point, normal, 4);
                Despawn(b);
                return true;
            }

            if (player != null) return false;

            // Попадание в мир: искры, рикошет или взрыв.
            if (b.Spec.IsExplosive)
            {
                BloodSystem.I.SpawnSparks(point, normal, 5);
                Explode(point, b.Spec.ExplosionRadius, b.Spec.ExplosionDamage, b.Spec.ExplosionIgnites, b.FromPlayer);
                Despawn(b);
                return true;
            }

            if (b.Bounces > 0)
            {
                b.Bounces--;
                b.Velocity = Vector3.Reflect(b.Velocity, normal).normalized * b.Spec.Speed;
                b.Position = point + normal * 0.25f;
                BloodSystem.I.SpawnSparks(point, normal, 2);
                Sfx.Play(AudioSynth.HitFlesh, point, 0.15f, 1.8f);
                if (b.Spec.ExplodeOnBounce) Explode(point, b.Spec.ExplosionRadius, b.Spec.ExplosionDamage, b.Spec.ExplosionIgnites, b.FromPlayer);
                return true;
            }

            BloodSystem.I.SpawnSparks(point, normal, 4);
            Despawn(b);
            return true;
        }

        public void Explode(Vector3 point, float radius, float damage, bool ignite, bool fromPlayer)
        {
            if (radius <= 0f) return;
            Collider[] hits = Physics.OverlapSphere(point, radius, 1 << 8);
            for (int i = 0; i < hits.Length; i++)
            {
                EnemyAgent enemy = hits[i].GetComponentInParent<EnemyAgent>();
                if (enemy == null || enemy.IsDead) continue;
                float dist = Vector3.Distance(point, enemy.transform.position);
                float dmg = CombatMath.ExplosionFalloff(damage, dist, radius);
                if (dmg <= 0f) continue;
                enemy.TakeDamage(DamageInfo.Of(dmg, DamageType.Explosion), enemy.transform.position + Vector3.up, (enemy.transform.position - point).normalized);
                if (ignite) enemy.ApplyBurn(damage * 0.4f, 3f);
            }

            if (fromPlayer && PlayerPawn.I != null)
            {
                float d = Vector3.Distance(point, PlayerPawn.I.transform.position);
                if (d < radius * 0.8f) PlayerPawn.I.TakeDamage(damage * 0.22f, DamageType.Explosion, true);
            }

            BloodSystem.I.SpawnExplosion(point, radius);
            Sfx.Play(AudioSynth.Explosion, point, 0.7f, Random.Range(0.9f, 1.05f));
            if (PlayerPawn.I != null)
            {
                float d = Vector3.Distance(point, PlayerPawn.I.transform.position);
                if (CameraRig.I != null && d < 20f) CameraRig.I.AddShake(Mathf.Clamp01(1f - d / 20f) * 0.9f);
            }
            ExplosionFlash(point, radius);
        }

        private void ExplosionFlash(Vector3 point, float radius)
        {
            GameObject go = new GameObject("ExplosionLight");
            go.transform.SetParent(transform, false);
            go.transform.position = point + Vector3.up * 1.2f;
            Light light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.45f, 0.12f);
            light.intensity = 14f;
            light.range = radius * 5f;
            light.shadows = LightShadows.None;
            ExplosionLightFx fx = go.AddComponent<ExplosionLightFx>();
            fx.Life = 0.18f;
        }

        private void OnDestroy()
        {
            if (I == this) I = null;
        }
    }

    public sealed class ExplosionLightFx : MonoBehaviour
    {
        public float Life = 0.2f;
        private Light _light;

        private void Awake()
        {
            _light = GetComponent<Light>();
        }

        private void Update()
        {
            Life -= Time.deltaTime;
            if (_light != null) _light.intensity = Mathf.MoveTowards(_light.intensity, 0f, Time.deltaTime * 90f);
            if (Life <= 0f) Destroy(gameObject);
        }
    }
}
