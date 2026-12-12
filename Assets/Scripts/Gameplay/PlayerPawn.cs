using UnityEngine;
using ZombieCore;

namespace ZombieGame
{
    /// <summary>Игрок: движение, прицел, стрельба, рывок, перезарядка. Модель собирается из примитивов.</summary>
    public sealed class PlayerPawn : MonoBehaviour
    {
        public static PlayerPawn I;

        public HealthPool Health { get; private set; }
        public PlayerProgress Progress { get; private set; }
        public Loadout Weapons { get; private set; }
        public bool InputLocked;
        public bool Dead { get; private set; }
        public float DashCooldown01 { get; private set; }
        public Vector3 AimPoint { get; private set; }
        public Vector3 AimDirection { get; private set; }
        public Vector3 PlanarVelocity { get; private set; }

        private const float MoveSpeed = 6.3f;
        private const float DashSpeed = 23f;
        private const float DashDuration = 0.18f;
        private const float DashCooldown = 1.15f;

        private CharacterController _cc;
        private Transform _bodyRoot;
        private Transform _gunRoot;
        private Transform[] _muzzlePoints;
        private GameObject[] _weaponModels;
        private Light _flashLight;
        private Light _spot;
        private Camera _cam;
        private Rng _rng = new Rng(20261212);

        private Vector3 _dashDir;
        private float _dashTime;
        private float _dashCooldown;
        private float _invuln;
        private float _dashTrailTimer;
        private float _recoilVisual;
        private float _muzzleFlash;
        private float _bobTime;
        private bool _wasFlame;
        private Vector3 _prevPos;

        public static PlayerPawn Create(Transform parent, PlayerProgress progress)
        {
            GameObject go = new GameObject("Player");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(0f, 0.15f, 1.6f);

            CharacterController cc = go.AddComponent<CharacterController>();
            cc.radius = 0.45f;
            cc.height = 1.8f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.slopeLimit = 48f;
            cc.stepOffset = 0.4f;

            PlayerPawn p = go.AddComponent<PlayerPawn>();
            p.Progress = progress;
            p.Build();
            return p;
        }

        private void Build()
        {
            I = this;
            gameObject.layer = Geo.LayerPlayer;
            Weapons = new Loadout();
            Health = new HealthPool(140f + Progress.BonusMaxHealth, 60f + Progress.BonusArmor);
            _cc = GetComponent<CharacterController>();
            _cam = CameraRig.I != null ? CameraRig.I.Cam : Camera.main;
            AimDirection = Vector3.forward;

            _bodyRoot = Geo.Empty(transform, "Body", Vector3.zero).transform;
            Material cloth = Mat.Solid(new Color(0.13f, 0.15f, 0.15f), 0.1f);
            Material leather = Mat.Solid(new Color(0.18f, 0.13f, 0.10f), 0.15f);
            Material skin = Mat.Solid(new Color(0.60f, 0.48f, 0.38f), 0.2f);

            GameObject torso = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            torso.name = "Torso";
            torso.transform.SetParent(_bodyRoot, false);
            torso.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            torso.transform.localScale = new Vector3(0.78f, 0.62f, 0.62f);
            torso.GetComponent<Renderer>().sharedMaterial = cloth;
            Geo.RemoveColliders(torso);

            Geo.Sphere(_bodyRoot, "Head", new Vector3(0f, 1.72f, 0.02f), 0.46f, skin, false);
            Geo.Box(_bodyRoot, "Backpack", new Vector3(0f, 1.15f, -0.42f), new Vector3(0.6f, 0.7f, 0.28f), leather, 0f, false);
            Geo.Box(_bodyRoot, "LegL", new Vector3(-0.2f, 0.42f, 0f), new Vector3(0.26f, 0.85f, 0.3f), cloth, 0f, false);
            Geo.Box(_bodyRoot, "LegR", new Vector3(0.2f, 0.42f, 0f), new Vector3(0.26f, 0.85f, 0.3f), cloth, 0f, false);
            Geo.Box(_bodyRoot, "Vest", new Vector3(0f, 1.15f, 0.24f), new Vector3(0.66f, 0.55f, 0.22f), Mat.Solid(new Color(0.22f, 0.24f, 0.20f)), 0f, false);

            _gunRoot = Geo.Empty(_bodyRoot, "GunRoot", new Vector3(0.38f, 1.22f, 0.42f)).transform;
            BuildWeapons();
            _muzzlePoints = new Transform[4];

            GameObject flashGo = Geo.Sphere(_bodyRoot, "MuzzleFlash", new Vector3(0.38f, 1.24f, 0.95f), 0.34f, Mat.Emissive(new Color(1f, 0.75f, 0.3f), 5f), false);
            _flashLight = flashGo.AddComponent<Light>();
            _flashLight.type = LightType.Point;
            _flashLight.color = new Color(1f, 0.7f, 0.35f);
            _flashLight.intensity = 0f;
            _flashLight.range = 14f;
            flashGo.SetActive(false);

            GameObject spotGo = Geo.Empty(_bodyRoot, "Flashlight", new Vector3(0.15f, 1.45f, 0.3f));
            _spot = spotGo.AddComponent<Light>();
            _spot.type = LightType.Spot;
            _spot.color = new Color(0.85f, 0.92f, 1f);
            _spot.intensity = 3.2f;
            _spot.range = 30f;
            _spot.spotAngle = 46f;
            _spot.innerSpotAngle = 24f;
            _spot.shadows = LightShadows.None;
            spotGo.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);

            Geo.SetLayer(gameObject, Geo.LayerPlayer);
            _prevPos = transform.position;
        }

        private void BuildWeapons()
        {
            _weaponModels = new GameObject[4];
            Material dark = Palette.DarkMetalMat;
            Material wood = Palette.WoodMat;
            Material metal = Palette.MetalMat;

            GameObject pistol = Geo.Empty(_gunRoot, "W_Pistol", Vector3.zero);
            Geo.Box(pistol.transform, "Slide", new Vector3(0f, 0f, 0.22f), new Vector3(0.13f, 0.16f, 0.48f), dark, 0f, false);
            Geo.Box(pistol.transform, "Grip", new Vector3(0f, -0.15f, 0.04f), new Vector3(0.12f, 0.24f, 0.14f), wood, 0f, false);
            _weaponModels[0] = pistol;

            GameObject shotgun = Geo.Empty(_gunRoot, "W_Shotgun", Vector3.zero);
            Geo.Box(shotgun.transform, "Barrel", new Vector3(0f, 0.02f, 0.5f), new Vector3(0.15f, 0.15f, 1.05f), dark, 0f, false);
            Geo.Box(shotgun.transform, "Pump", new Vector3(0f, -0.07f, 0.44f), new Vector3(0.2f, 0.14f, 0.3f), wood, 0f, false);
            Geo.Box(shotgun.transform, "Stock", new Vector3(0f, -0.05f, -0.32f), new Vector3(0.14f, 0.2f, 0.45f), wood, 0f, false);
            _weaponModels[1] = shotgun;

            GameObject rifle = Geo.Empty(_gunRoot, "W_Rifle", Vector3.zero);
            Geo.Box(rifle.transform, "Body", new Vector3(0f, 0f, 0.36f), new Vector3(0.14f, 0.17f, 0.9f), dark, 0f, false);
            Geo.Box(rifle.transform, "Barrel", new Vector3(0f, 0.03f, 0.95f), new Vector3(0.08f, 0.08f, 0.45f), metal, 0f, false);
            Geo.Box(rifle.transform, "Mag", new Vector3(0f, -0.19f, 0.36f), new Vector3(0.12f, 0.32f, 0.22f), metal, 0f, false);
            Geo.Box(rifle.transform, "Stock", new Vector3(0f, -0.02f, -0.2f), new Vector3(0.12f, 0.18f, 0.4f), Palette.WoodMat, 0f, false);
            _weaponModels[2] = rifle;

            GameObject flame = Geo.Empty(_gunRoot, "W_Flamethrower", Vector3.zero);
            Geo.Box(flame.transform, "Body", new Vector3(0f, 0f, 0.3f), new Vector3(0.22f, 0.2f, 0.75f), Palette.RustMat, 0f, false);
            Geo.Cylinder(flame.transform, "Nozzle", new Vector3(0f, 0.02f, 0.78f), 0.1f, 0.4f, metal, false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Geo.Cylinder(flame.transform, "Tank", new Vector3(0f, 0.05f, -0.32f), 0.2f, 0.55f, Mat.Solid(new Color(0.3f, 0.35f, 0.2f)), false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Geo.Box(flame.transform, "FlameJet", new Vector3(0f, 0.02f, 1.1f), new Vector3(0.16f, 0.16f, 0.5f), Mat.Emissive(new Color(1f, 0.45f, 0.1f), 3f), 0f, false);
            _weaponModels[3] = flame;

            RefreshWeaponModel();
        }

        private void RefreshWeaponModel()
        {
            if (_weaponModels == null) return;
            int active = (int)Weapons.Active;
            for (int i = 0; i < _weaponModels.Length; i++)
            {
                if (_weaponModels[i] != null) _weaponModels[i].SetActive(i == active);
            }
        }

        public Vector3 MuzzlePosition
        {
            get
            {
                if (_gunRoot == null) return transform.position + Vector3.up * 1.2f;
                return _gunRoot.position + _bodyRoot.forward * 0.95f;
            }
        }

        private void Update()
        {
            if (Dead)
            {
                Sfx.SetFlame(false);
                return;
            }

            if (!InputLocked)
            {
                UpdateAim();
                UpdateMovement();
                UpdateCombat();
                UpdateWeaponSwitch();
                if (Input.GetKeyDown(KeyCode.E) && GameDirector.I != null) GameDirector.I.Interact();
            }
            else
            {
                Sfx.SetFlame(false);
            }

            UpdateTimers();
            UpdateVisuals();
        }

        private void UpdateAim()
        {
            Camera cam = CameraRig.I != null ? CameraRig.I.Cam : _cam;
            if (cam == null) return;
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            Plane plane = new Plane(Vector3.up, new Vector3(0f, 1.1f, 0f));
            float enter;
            if (plane.Raycast(ray, out enter))
            {
                AimPoint = ray.GetPoint(enter);
            }
            Vector3 flat = AimPoint - transform.position;
            flat.y = 0f;
            if (flat.sqrMagnitude > 0.04f)
            {
                AimDirection = flat.normalized;
                _bodyRoot.rotation = Quaternion.Slerp(_bodyRoot.rotation, Quaternion.LookRotation(AimDirection, Vector3.up), Time.deltaTime * 22f);
            }
        }

        private void UpdateMovement()
        {
            Vector3 input = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
            if (input.sqrMagnitude > 1f) input.Normalize();

            bool dashPressed = Input.GetKeyDown(KeyCode.LeftShift);
            if (dashPressed && _dashCooldown <= 0f)
            {
                _dashDir = input.sqrMagnitude > 0.01f ? input.normalized : AimDirection;
                _dashTime = DashDuration;
                _dashCooldown = DashCooldown;
                _invuln = Mathf.Max(_invuln, 0.26f);
                if (CameraRig.I != null) CameraRig.I.SetSprint(true);
                Sfx.Play(AudioSynth.Slam, transform.position, 0.25f, 1.8f);
            }

            Vector3 move;
            if (_dashTime > 0f)
            {
                move = _dashDir * DashSpeed;
                _dashTrailTimer -= Time.deltaTime;
                if (_dashTrailTimer <= 0f)
                {
                    _dashTrailTimer = 0.035f;
                    BloodSystem.I.QuickGhost(transform.position + Vector3.up * 1f);
                }
            }
            else
            {
                move = input * (MoveSpeed * Progress.MoveSpeedMultiplier);
                if (CameraRig.I != null) CameraRig.I.SetSprint(false);
            }

            move.y = _cc.isGrounded ? -3f : -24f;
            _cc.Move(move * Time.deltaTime);
            PlanarVelocity = new Vector3(_cc.velocity.x, 0f, _cc.velocity.z);

            Vector3 clamped = transform.position;
            clamped.x = Mathf.Clamp(clamped.x, -World.PlayableHalf, World.PlayableHalf);
            clamped.z = Mathf.Clamp(clamped.z, -World.PlayableHalf, World.PlayableHalf);
            if (clamped != transform.position)
            {
                _cc.enabled = false;
                transform.position = clamped;
                _cc.enabled = true;
            }
        }

        private void UpdateCombat()
        {
            WeaponRuntime weapon = Weapons.ActiveWeapon;
            if (Input.GetKeyDown(KeyCode.R)) TryReload();

            if (weapon.Magazine <= 0 && !weapon.IsReloading)
            {
                if (weapon.BeginReload())
                {
                    Sfx.Play2D(AudioSynth.Reload, 0.3f, 1.2f);
                }
                else if (Input.GetMouseButtonDown(0))
                {
                    Sfx.Play2D(AudioSynth.Empty, 0.35f);
                }
            }

            bool wantFire = Input.GetMouseButton(0) && !weapon.IsReloading && weapon.Magazine > 0;
            if (wantFire && weapon.CanFire) Fire(weapon);

            bool flameOn = weapon.Definition.Kind == WeaponKind.Flamethrower && Input.GetMouseButton(0) && weapon.Magazine > 0 && !weapon.IsReloading;
            Sfx.SetFlame(flameOn);
        }

        private void Fire(WeaponRuntime weapon)
        {
            int shots = weapon.TryFire();
            if (shots <= 0) return;

            WeaponDefinition def = weapon.Definition;
            ShotPattern pattern = ModuleCombiner.Build(def, Progress.Modules, _rng);
            Vector3 origin = MuzzlePosition;
            if (CombatSystem.I != null)
            {
                CombatSystem.I.FirePlayer(pattern, origin, AimDirection, Progress.DamageMultiplier, transform.position);
            }

            if (CameraRig.I != null) CameraRig.I.AddRecoil(pattern.Recoil);
            _recoilVisual = Mathf.Min(0.2f, _recoilVisual + pattern.Recoil * 0.02f);
            _muzzleFlash = 0.055f;
            if (_flashLight != null)
            {
                _flashLight.gameObject.SetActive(true);
                _flashLight.intensity = 8f;
                _flashLight.transform.position = origin;
            }

            switch (def.Kind)
            {
                case WeaponKind.Shotgun:
                    Sfx.Play2D(AudioSynth.Shotgun, 0.55f, Random.Range(0.94f, 1.06f));
                    CameraRig.I.AddShake(0.22f);
                    break;
                case WeaponKind.Rifle:
                    Sfx.Play2D(AudioSynth.Rifle, 0.35f, Random.Range(0.95f, 1.08f));
                    CameraRig.I.AddShake(0.035f);
                    break;
                case WeaponKind.Flamethrower:
                    break;
                default:
                    Sfx.Play2D(AudioSynth.Pistol, 0.45f, Random.Range(0.96f, 1.05f));
                    CameraRig.I.AddShake(0.06f);
                    break;
            }
        }

        private void TryReload()
        {
            WeaponRuntime weapon = Weapons.ActiveWeapon;
            if (weapon.BeginReload())
            {
                Sfx.Play2D(AudioSynth.Reload, 0.4f, Random.Range(0.95f, 1.05f));
                if (GameDirector.I != null) GameDirector.I.Hud.ShowHint("Перезарядка", 0.7f);
            }
        }

        private void UpdateWeaponSwitch()
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) SelectWeapon(WeaponKind.Pistol);
            if (Input.GetKeyDown(KeyCode.Alpha2)) SelectWeapon(WeaponKind.Shotgun);
            if (Input.GetKeyDown(KeyCode.Alpha3)) SelectWeapon(WeaponKind.Rifle);
            if (Input.GetKeyDown(KeyCode.Alpha4)) SelectWeapon(WeaponKind.Flamethrower);
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.05f)
            {
                Weapons.Cycle(scroll > 0f ? 1 : -1);
                OnWeaponChanged();
            }
        }

        private void SelectWeapon(WeaponKind kind)
        {
            Weapons.Select(kind);
            OnWeaponChanged();
        }

        private void OnWeaponChanged()
        {
            Sfx.Play2D(AudioSynth.Reload, 0.25f, 1.6f);
            RefreshWeaponModel();
        }

        private void UpdateTimers()
        {
            Weapons.Tick(Time.deltaTime);
            if (_dashTime > 0f) _dashTime -= Time.deltaTime;
            if (_dashCooldown > 0f) _dashCooldown -= Time.deltaTime;
            if (_invuln > 0f) _invuln -= Time.deltaTime;
            if (_muzzleFlash > 0f)
            {
                _muzzleFlash -= Time.deltaTime;
                if (_flashLight != null)
                {
                    _flashLight.intensity = Mathf.MoveTowards(_flashLight.intensity, 0f, Time.deltaTime * 120f);
                    if (_muzzleFlash <= 0f) _flashLight.gameObject.SetActive(false);
                }
            }
            DashCooldown01 = 1f - Mathf.Clamp01(_dashCooldown / DashCooldown);
        }

        private void UpdateVisuals()
        {
            if (_bodyRoot == null) return;
            _bobTime += Time.deltaTime * (2f + PlanarVelocity.magnitude * 1.4f);
            float bob = Mathf.Sin(_bobTime) * 0.035f * Mathf.Clamp01(PlanarVelocity.magnitude / 6f);
            _gunRoot.localPosition = new Vector3(0.38f, 1.22f + bob - _recoilVisual * 0.4f, 0.42f - _recoilVisual);
            _gunRoot.localRotation = Quaternion.Euler(-_recoilVisual * 30f, 0f, 0f);
            _recoilVisual = Mathf.MoveTowards(_recoilVisual, 0f, Time.deltaTime * 1.6f);
            if (_bodyRoot != null && PlanarVelocity.magnitude > 0.1f)
            {
                _bodyRoot.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(_bobTime)) * 0.03f, 0f);
            }
        }

        public DamageReport TakeDamage(float amount, DamageType type, bool bypassArmor, bool feedback = true)
        {
            if (Dead) return new DamageReport();
            if (_invuln > 0f && type != DamageType.Sludge) return new DamageReport();
            DamageReport report = Health.Apply(DamageInfo.Of(amount, type, bypassArmor));
            if (report.AnyDamage && feedback)
            {
                if (CameraRig.I != null) CameraRig.I.AddShake(Mathf.Clamp01(report.HealthLost / 25f) * 0.7f);
                if (GameDirector.I != null) GameDirector.I.Hud.FlashDamage(Mathf.Clamp01(report.HealthLost / 30f));
                Sfx.Play(AudioSynth.HitFlesh, transform.position, 0.5f, Random.Range(0.8f, 1f));
                BloodSystem.I.SpawnBlood(transform.position + Vector3.up * 1f, Vector3.up, 0.6f, Palette.BloodBright);
            }
            if (report.Killed) Die();
            return report;
        }

        public void Heal(float amount)
        {
            Health.Heal(amount);
        }

        public void AddArmor(float amount)
        {
            Health.AddArmor(amount);
        }

        public void ApplyProgress()
        {
            Health.SetMaxHealth(140f + Progress.BonusMaxHealth, true);
            Health.EnsureMaxArmor(60f + Progress.BonusArmor);
            if (Progress.BonusArmor > 0f) Health.AddArmor(Progress.BonusArmor * 0.25f);
        }

        public void RefillAmmo()
        {
            Weapons.RefillAll();
        }

        public void AddAmmo(WeaponKind kind, int amount)
        {
            Weapons.AddAmmo(kind, amount);
        }

        private void Die()
        {
            if (Dead) return;
            Dead = true;
            InputLocked = true;
            Health.SetHealth(0f);
            if (CameraRig.I != null) CameraRig.I.SetDead(true);
            Sfx.Play2D(AudioSynth.Death, 0.8f);
            if (_bodyRoot != null)
            {
                _bodyRoot.localRotation = Quaternion.Euler(0f, _bodyRoot.localEulerAngles.y, 78f);
                _bodyRoot.localPosition = new Vector3(0f, 0.35f, 0f);
            }
            if (GameDirector.I != null) GameDirector.I.OnPlayerDied();
        }
    }
}
