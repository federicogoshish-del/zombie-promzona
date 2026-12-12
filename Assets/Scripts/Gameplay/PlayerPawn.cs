using UnityEngine;
using ZombieCore;

namespace ZombieGame
{
    /// <summary>Игрок: движение, прицел, стрельба, рывок, получение урона.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerPawn : MonoBehaviour
    {
        public const float MoveSpeed = 8.2f;
        public const float SprintMultiplier = 1f;
        public const float DashSpeed = 26f;
        public const float DashTime = 0.16f;
        public const float DashCooldown = 1.4f;

        public RunSession Session;

        private CharacterController _controller;
        private Transform _visual;
        private Transform _weaponPivot;
        private Transform _muzzle;
        private Transform _flash;
        private CameraRig _rig;
        private AudioSynth _audio;
        private CombatSystem _combat;
        private PickupField _pickups;
        private Hud _hud;
        private TruckStation _truck;

        private float _dashRemaining;
        private float _dashCooldown;
        private float _invulnerable;
        private float _aimAngle;
        private float _muzzleTimer;
        private Vector3 _velocity;
        private Vector3 _dashDirection;
        private float _healthRegenDelay;
        private float _sludgeTick;
        private float _footstepTimer;
        private Rng _rng = new Rng(99);

        public static GameObject Create(Vector3 position, RunSession session, Rng rng)
        {
            GameObject go = new GameObject("Player");
            go.transform.position = position;
            CharacterController controller = go.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.38f;
            controller.center = new Vector3(0f, 0.95f, 0f);
            controller.slopeLimit = 50f;
            controller.stepOffset = 0.42f;

            PlayerPawn pawn = go.AddComponent<PlayerPawn>();
            pawn.Session = session;
            pawn._controller = controller;
            pawn._rng = rng;
            pawn.BuildVisual();
            return go;
        }

        private void Start()
        {
            _rig = GetComponentInChildren<CameraRig>();
            if (_rig == null && Camera.main != null) _rig = Camera.main.GetComponent<CameraRig>();
            _audio = Bootstrap.Find() == null ? null : Bootstrap.Find().GetComponent<AudioSynth>();
            _combat = Bootstrap.Find() == null ? null : Bootstrap.Find().GetComponent<CombatSystem>();
            _pickups = Bootstrap.Find() == null ? null : Bootstrap.Find().GetComponent<PickupField>();
            _hud = GetComponentInChildren<Hud>();
            _truck = FindFirstObjectByType<TruckStation>();
        }

        private void BuildVisual()
        {
            _visual = new GameObject("Visual").transform;
            _visual.SetParent(transform, false);

            Material coat = MaterialCache.Get("player_coat", new Color(0.22f, 0.26f, 0.2f), 0.25f, 0.5f);
            Material skin = MaterialCache.Get("player_skin", new Color(0.62f, 0.48f, 0.38f), 0.1f, 0.6f);
            Material dark = MaterialCache.Get("player_dark", new Color(0.1f, 0.1f, 0.11f), 0.2f, 0.45f);

            Part.Create(_visual, "Body", new Vector3(0f, 1.05f, 0f), new Vector3(0.62f, 0.9f, 0.42f), coat);
            Part.Create(_visual, "Head", new Vector3(0f, 1.72f, 0f), new Vector3(0.32f, 0.34f, 0.32f), skin);
            Part.Create(_visual, "Helmet", new Vector3(0f, 1.86f, 0f), new Vector3(0.36f, 0.18f, 0.36f), dark);
            Part.Create(_visual, "LegL", new Vector3(-0.17f, 0.36f, 0f), new Vector3(0.22f, 0.72f, 0.26f), dark);
            Part.Create(_visual, "LegR", new Vector3(0.17f, 0.36f, 0f), new Vector3(0.22f, 0.72f, 0.26f), dark);
            Part.Create(_visual, "ArmL", new Vector3(-0.38f, 1.15f, 0.12f), new Vector3(0.16f, 0.52f, 0.16f), coat);
            Part.Create(_visual, "ArmR", new Vector3(0.38f, 1.15f, 0.12f), new Vector3(0.16f, 0.52f, 0.16f), coat);

            _weaponPivot = new GameObject("WeaponPivot").transform;
            _weaponPivot.SetParent(_visual, false);
            _weaponPivot.localPosition = new Vector3(0.32f, 1.12f, 0.3f);

            Part.Create(_weaponPivot, "Gun", new Vector3(0f, 0f, 0.32f), new Vector3(0.1f, 0.16f, 0.62f), dark);
            Part.Create(_weaponPivot, "Mag", new Vector3(0f, -0.16f, 0.28f), new Vector3(0.09f, 0.22f, 0.12f), dark);

            _muzzle = new GameObject("Muzzle").transform;
            _muzzle.SetParent(_weaponPivot, false);
            _muzzle.localPosition = new Vector3(0f, 0f, 0.66f);

            _flash = new GameObject("MuzzleFlash").transform;
            _flash.SetParent(_muzzle, false);
            Light light = _flash.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 4.5f;
            light.intensity = 0f;
            light.color = new Color(1f, 0.75f, 0.4f);
        }

        private void Update()
        {
            if (Session == null) return;

            if (Session.State == RunState.Paused || Session.IsOver)
            {
                if (Session.State == RunState.Paused || Session.State == RunState.Dead) TryRestart();
                return;
            }

            if (Session.State == RunState.Shopping)
            {
                AimUpdate();
                if (Input.GetKeyDown(KeyCode.Escape) || _hud != null && _hud.ShopClosed) Session.State = RunState.Intermission;
                return;
            }

            MoveUpdate();
            AimUpdate();
            WeaponUpdate();
            SludgeUpdate();
        }

        private void TryRestart()
        {
            if (Session.State == RunState.Dead && Input.GetKeyDown(KeyCode.R))
            {
                GameDirector.ReloadScene();
            }
        }

        private void MoveUpdate()
        {
            float dt = Time.deltaTime;
            Vector3 input = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
            if (input.sqrMagnitude > 1f) input.Normalize();

            float speed = MoveSpeed * Mathf.Max(0.5f, Session.Upgrades.MoveSpeedMultiplier);
            _dashCooldown = Mathf.Max(0f, _dashCooldown - dt);

            if (Input.GetKeyDown(KeyCode.LeftShift) && _dashCooldown <= 0f && input.sqrMagnitude > 0.01f)
            {
                _dashRemaining = DashTime;
                _dashCooldown = DashCooldown;
                _dashDirection = input.normalized;
                _invulnerable = DashTime + 0.18f;
                if (_audio != null) _audio.Reload();
            }

            Vector3 planarVelocity;
            if (_dashRemaining > 0f)
            {
                _dashRemaining -= dt;
                planarVelocity = _dashDirection * DashSpeed;
            }
            else
            {
                planarVelocity = input * speed;
            }

            _velocity = Vector3.MoveTowards(_velocity, planarVelocity, 60f * dt);

            if (!_controller.isGrounded) _velocity.y -= 30f * dt;
            else _velocity.y = -1f;

            if (input.sqrMagnitude > 0.05f && _dashRemaining <= 0f)
            {
                _footstepTimer -= dt;
                if (_footstepTimer <= 0f)
                {
                    _footstepTimer = 0.32f;
                }
            }

            _controller.Move(_velocity * dt);

            Vector3 clamped = transform.position;
            float limit = 98f;
            clamped.x = Mathf.Clamp(clamped.x, -limit, limit);
            clamped.z = Mathf.Clamp(clamped.z, -limit, limit);
            if (clamped != transform.position) transform.position = clamped;

            if (_invulnerable > 0f) _invulnerable -= dt;
        }

        private void AimUpdate()
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            Plane plane = new Plane(Vector3.up, Vector3.up * 1.05f);
            float dist;
            if (plane.Raycast(ray, out dist))
            {
                Vector3 point = ray.GetPoint(dist);
                Vector3 dir = point - transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f)
                {
                    _aimAngle = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                    _visual.rotation = Quaternion.Euler(0f, _aimAngle, 0f);
                    if (_rig != null) _rig.SetAim(new Vector2(dir.x, dir.z).normalized);
                }
            }
        }

        private void WeaponUpdate()
        {
            Loadout loadout = Session.Weapons;
            if (Input.GetKeyDown(KeyCode.Alpha1)) loadout.Select(WeaponKind.Pistol);
            if (Input.GetKeyDown(KeyCode.Alpha2)) loadout.Select(WeaponKind.Shotgun);
            if (Input.GetKeyDown(KeyCode.Alpha3)) loadout.Select(WeaponKind.Rifle);
            if (Input.GetKeyDown(KeyCode.Alpha4)) loadout.Select(WeaponKind.Flamethrower);

            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.01f) loadout.Cycle(scroll > 0 ? 1 : -1);

            if (Input.GetKeyDown(KeyCode.R))
            {
                if (loadout.ActiveWeapon.BeginReload() && _audio != null) _audio.Reload();
            }

            if (Input.GetMouseButton(0) && Input.GetKey(KeyCode.Escape) == false)
            {
                WeaponRuntime weapon = loadout.ActiveWeapon;
                if (weapon.TryFire() > 0)
                {
                    Vector3 origin = _muzzle.position;
                    if (_combat != null) _combat.Fire(origin, _visual.forward, transform);
                    if (_audio != null) _audio.Shot(loadout.Active.Kind);
                    if (_rig != null) _rig.AddRecoil(weapon.Definition.Recoil * 0.5f);
                    _muzzleTimer = 0.05f;
                }
            }

            if (loadout.ActiveWeapon.Magazine <= 0 && !loadout.ActiveWeapon.IsReloading)
            {
                if (loadout.ActiveWeapon.BeginReload() && _audio != null) _audio.Reload();
            }

            _muzzleTimer -= Time.deltaTime;
            if (_flash != null)
            {
                Light l = _flash.GetComponent<Light>();
                if (l != null) l.intensity = _muzzleTimer > 0f ? 3.2f : 0f;
            }
        }

        private void SludgeUpdate()
        {
            if (_truck == null) return;
            float px = transform.position.x;
            float pz = transform.position.z;
            Vector2 point = new Vector2(px, pz);

            bool inSafe = _truck.InSafeZone(transform.position);
            if (!inSafe)
            {
                _sludgeTick -= Time.deltaTime;
                if (_sludgeTick <= 0f)
                {
                    _sludgeTick = 0.5f;
                    if (_invulnerable <= 0f) TakeDamage(7f);
                }
            }

            if (_truck.InShopRange(transform.position) && _pickups != null && Session.Loot.Count == 0)
            {
                _pickups.SetPlayerPosition(transform.position);
            }

            if (_pickups != null) _pickups.SetPlayerPosition(transform.position);

            if (Session.State == RunState.Intermission && _truck.InShopRange(transform.position) && Input.GetKeyDown(KeyCode.E))
            {
                Session.State = RunState.Shopping;
                if (_hud != null) _hud.OpenShop(Session.Upgrades.RollOffers(_rng, Session.Modules), Session.Modules);
            }
        }

        public void TakeDamage(float amount)
        {
            if (Session == null || Session.IsOver) return;
            if (_invulnerable > 0f) return;

            HealthPool health = Session.PlayerHealth.HasValue ? Session.PlayerHealth.Value : null;
            if (health == null) return;
            DamageReport report = health.Apply(DamageInfo.Of(amount, DamageType.Melee));
            if (report.AnyDamage)
            {
                _invulnerable = 0.28f;
                if (_audio != null) _audio.Hurt();
                if (_rig != null) _rig.Shake(0.55f);
                if (report.Killed) Session.KillPlayer();
            }
        }

        public void AddAmmo(WeaponKind kind, int amount)
        {
            if (Session == null) return;
            Session.Weapons.AddAmmo(kind, amount);
        }

        public float AimAngle
        {
            get { return _aimAngle; }
        }

        public HealthPool Health
        {
            get { return Session == null || !Session.PlayerHealth.HasValue ? null : Session.PlayerHealth.Value; }
        }

        public Vector3 MuzzlePosition
        {
            get { return _muzzle == null ? transform.position : _muzzle.position; }
        }
    }
}
