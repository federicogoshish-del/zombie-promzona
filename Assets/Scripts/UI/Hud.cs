using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ZombieCore;

namespace ZombieGame
{
    /// <summary>Интерфейс: здоровье, патроны, волны, жижа, модули, прокачка, пауза, конец.</summary>
    public sealed class Hud : MonoBehaviour
    {
        public bool ShopClosed { get; private set; }

        private RunSession _session;
        private PlayerPawn _pawn;
        private GameDirector _director;
        private Canvas _canvas;

        private CanvasGroup _hudGroup;
        private CanvasGroup _shopGroup;
        private CanvasGroup _endGroup;
        private CanvasGroup _announceGroup;
        private CanvasGroup _pauseGroup;

        private Image _healthFill;
        private Image _armorFill;
        private Image _bossFill;
        private Image _sludgeFill;
        private RectTransform _bossRoot;

        private Text _healthText;
        private Text _armorText;
        private Text _ammoText;
        private Text _weaponText;
        private Text _waveText;
        private Text _killsText;
        private Text _sludgeText;
        private Text _modulesText;
        private Text _announceTitle;
        private Text _announceSub;
        private Text _hintText;
        private Text _shopTitle;
        private Text _endTitle;
        private Text _endStats;

        private readonly List<Text> _offerLabels = new List<Text>(3);
        private readonly List<RectTransform> _offerRows = new List<RectTransform>(3);
        private List<UpgradeOffer> _offers = new List<UpgradeOffer>();
        private ModuleLoadout _modules;
        private float _announceTimer;
        private bool _shopVisible;
        private bool _endVisible;
        private float _damageFlash;

        private void Awake()
        {
            Build();
        }

        public void Bind(RunSession session, PlayerPawn pawn, GameDirector director)
        {
            _session = session;
            _pawn = pawn;
            _director = director;
        }

        private void Build()
        {
            _canvas = UiKit.CreateCanvas("HudCanvas", 10);
            _canvas.transform.SetParent(transform, false);

            _hudGroup = Group(UiKit.Stretch(_canvas.transform, "Hud", Vector2.zero, Vector2.zero));

            UiKit.Panel(_hudGroup.transform, "BottomLeft", Vector2.zero, Vector2.zero, new Vector2(36f, 36f), new Vector2(520f, 190f), new Color(0f, 0f, 0f, 0.45f));

            UiKit.Bar(_hudGroup.transform, "HealthBar", new Vector2(0f, 0f), new Vector2(54f, 168f), new Vector2(400f, 26f), new Color(0.08f, 0.05f, 0.05f, 0.9f), new Color(0.72f, 0.12f, 0.12f), out _healthFill);
            UiKit.Bar(_hudGroup.transform, "ArmorBar", new Vector2(0f, 0f), new Vector2(54f, 136f), new Vector2(400f, 16f), new Color(0.05f, 0.06f, 0.08f, 0.9f), new Color(0.32f, 0.55f, 0.85f), out _armorFill);

            _healthText = UiKit.LabelAnchored(_hudGroup.transform, "HealthText", "120", 18, Color.white, TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(0f, 0.5f), new Vector2(62f, 168f), new Vector2(300f, 26f));
            _armorText = UiKit.LabelAnchored(_hudGroup.transform, "ArmorText", "40", 14, new Color(0.7f, 0.82f, 1f), TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(0f, 0.5f), new Vector2(62f, 136f), new Vector2(300f, 16f));

            _weaponText = UiKit.LabelAnchored(_hudGroup.transform, "WeaponText", "Пистолет", 22, new Color(1f, 0.9f, 0.72f), TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(54f, 92f), new Vector2(360f, 28f));
            _ammoText = UiKit.LabelAnchored(_hudGroup.transform, "AmmoText", "12 / 120", 20, Color.white, TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(54f, 60f), new Vector2(360f, 26f));
            _sludgeText = UiKit.LabelAnchored(_hudGroup.transform, "SludgeText", "Жижа: 0:00", 16, new Color(0.7f, 0.85f, 0.45f), TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(54f, 34f), new Vector2(360f, 20f));

            _waveText = UiKit.LabelAnchored(_hudGroup.transform, "WaveText", "Волна 1 / 6", 26, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(600f, 34f));
            _killsText = UiKit.LabelAnchored(_hudGroup.transform, "KillsText", "Убито: 0", 16, new Color(0.8f, 0.8f, 0.8f), TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -64f), new Vector2(600f, 22f));
            _modulesText = UiKit.LabelAnchored(_hudGroup.transform, "ModulesText", "Модули: нет", 16, new Color(0.72f, 0.85f, 1f), TextAnchor.MiddleRight, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-36f, 40f), new Vector2(520f, 22f));
            _hintText = UiKit.LabelAnchored(_hudGroup.transform, "HintText", string.Empty, 17, new Color(1f, 0.86f, 0.5f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 96f), new Vector2(760f, 24f));

            RectTransform bossBg = UiKit.Panel(_hudGroup.transform, "BossBar", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -96f), new Vector2(760f, 20f), new Color(0.1f, 0.03f, 0.03f, 0.85f));
            _bossRoot = bossBg;
            UiKit.Bar(bossBg, "BossFill", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 20f), new Color(0f, 0f, 0f, 0f), new Color(0.78f, 0.1f, 0.1f), out _bossFill);
            UiKit.LabelAnchored(bossBg.parent, "BossName", "МЯСНИК", 16, new Color(1f, 0.72f, 0.6f), TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -84f), new Vector2(400f, 18f));
            _bossRoot.gameObject.SetActive(false);

            RectTransform crosshair = UiKit.Panel(_canvas.transform, "Crosshair", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4f, 4f), new Color(1f, 1f, 1f, 0.55f));
            crosshair.anchorMin = new Vector2(0.5f, 0.5f);
            crosshair.anchorMax = new Vector2(0.5f, 0.5f);

            BuildAnnounce();
            BuildShop();
            BuildPause();
            BuildEnd();
        }

        private CanvasGroup Group(RectTransform rt)
        {
            CanvasGroup group = rt.gameObject.GetComponent<CanvasGroup>();
            if (group == null) group = rt.gameObject.AddComponent<CanvasGroup>();
            return group;
        }

        private void BuildAnnounce()
        {
            RectTransform root = UiKit.Stretch(_canvas.transform, "Announce", Vector2.zero, Vector2.zero);
            _announceGroup = Group(root);
            _announceTitle = UiKit.LabelAnchored(root, "Title", string.Empty, 54, new Color(1f, 0.9f, 0.78f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(900f, 70f));
            _announceSub = UiKit.LabelAnchored(root, "Sub", string.Empty, 24, new Color(0.85f, 0.85f, 0.85f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 70f), new Vector2(900f, 36f));
            UiKit.Show(_announceGroup, false);
        }

        private void BuildShop()
        {
            RectTransform root = UiKit.Stretch(_canvas.transform, "Shop", Vector2.zero, Vector2.zero);
            _shopGroup = Group(root);
            UiKit.Panel(root, "Dim", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000f, 3000f), new Color(0f, 0f, 0f, 0.55f));
            UiKit.Panel(root, "Box", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 470f), new Color(0.06f, 0.07f, 0.08f, 0.96f));
            _shopTitle = UiKit.LabelAnchored(root, "Title", "Прокачка у грузовика", 32, new Color(1f, 0.9f, 0.7f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 168f), new Vector2(720f, 40f));
            UiKit.LabelAnchored(root, "Help", "Выберите вариант цифрой 1–3 или мышью. Esc — закрыть.", 17, new Color(0.75f, 0.75f, 0.75f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 134f), new Vector2(720f, 24f));

            for (int i = 0; i < 3; i++)
            {
                RectTransform row = UiKit.Panel(root, "Offer" + i, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 70f - i * 92f), new Vector2(700f, 82f), new Color(0.12f, 0.13f, 0.15f, 0.95f));
                Image img = row.GetComponent<Image>();
                img.raycastTarget = true;
                Button button = row.gameObject.AddComponent<Button>();
                button.targetGraphic = img;
                int index = i;
                button.onClick.AddListener(delegate { Choose(index); });
                Text label = UiKit.LabelAnchored(row, "Text", string.Empty, 20, Color.white, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(660f, 70f));
                _offerLabels.Add(label);
                _offerRows.Add(row);
            }

            UiKit.Show(_shopGroup, false);
        }

        private void BuildPause()
        {
            RectTransform root = UiKit.Stretch(_canvas.transform, "Pause", Vector2.zero, Vector2.zero);
            _pauseGroup = Group(root);
            UiKit.Panel(root, "Dim", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000f, 3000f), new Color(0f, 0f, 0f, 0.5f));
            UiKit.LabelAnchored(root, "Title", "Пауза", 46, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(600f, 60f));
            UiKit.LabelAnchored(root, "Help", "Esc — продолжить", 20, new Color(0.8f, 0.8f, 0.8f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -30f), new Vector2(600f, 30f));
            UiKit.Show(_pauseGroup, false);
        }

        private void BuildEnd()
        {
            RectTransform root = UiKit.Stretch(_canvas.transform, "End", Vector2.zero, Vector2.zero);
            _endGroup = Group(root);
            UiKit.Panel(root, "Dim", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000f, 3000f), new Color(0f, 0f, 0f, 0.7f));
            _endTitle = UiKit.LabelAnchored(root, "Title", string.Empty, 56, new Color(1f, 0.85f, 0.6f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 90f), new Vector2(900f, 70f));
            _endStats = UiKit.LabelAnchored(root, "Stats", string.Empty, 24, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(900f, 40f));
            UiKit.LabelAnchored(root, "Help", "R — новый забег", 20, new Color(0.8f, 0.8f, 0.8f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(900f, 30f));
            UiKit.Show(_endGroup, false);
        }

        private void Update()
        {
            if (_session == null) return;
            float dt = Time.deltaTime;

            if (_announceTimer > 0f)
            {
                _announceTimer -= dt;
                if (_announceTimer <= 0f) UiKit.Show(_announceGroup, false);
            }

            if (_damageFlash > 0f)
            {
                _damageFlash -= dt * 2f;
            }

            UpdateBars();
            UpdateTexts();
            HandleKeys();

            UiKit.Show(_pauseGroup, _session.State == RunState.Paused);
        }

        private void UpdateBars()
        {
            HealthPool health = _pawn == null ? null : _pawn.Health;
            if (health != null)
            {
                UiKit.SetBar(_healthFill, health.Health01);
                UiKit.SetBar(_armorFill, health.Armor01);
                UiKit.SetText(_healthText, Mathf.CeilToInt(health.Health) + " / " + Mathf.RoundToInt(health.MaxHealth));
                UiKit.SetText(_armorText, Mathf.CeilToInt(health.Armor).ToString());
            }

            Loadout loadout = _session.Weapons;
            WeaponRuntime weapon = loadout.ActiveWeapon;
            UiKit.SetText(_ammoText, weapon.Magazine + " / " + weapon.Reserve + (weapon.IsReloading ? ("  перезарядка " + Mathf.RoundToInt(weapon.ReloadProgress01 * 100f) + "%") : string.Empty));
            UiKit.SetText(_weaponText, weapon.Definition.Name + "  [" + ((int)loadout.Active + 1) + "]");

            float sludge = _director == null ? 0f : _director.SludgeRemaining;
            int seconds = Mathf.Max(0, Mathf.RoundToInt(sludge));
            UiKit.SetText(_sludgeText, "Жижа через " + (seconds / 60) + ":" + (seconds % 60).ToString("00"));

            EnemyAgent boss = FindBoss();
            if (boss != null && boss.Health != null)
            {
                _bossRoot.gameObject.SetActive(true);
                UiKit.SetBar(_bossFill, boss.Health.Health01);
            }
            else
            {
                _bossRoot.gameObject.SetActive(false);
            }
        }

        private async void UpdateTexts()
        {
            await System.Threading.Tasks.Task.Yield();
            UiKit.SetText(_waveText, _session.Waves.Started ? ("Волна " + _session.Waves.Wave + " / " + _session.Waves.Profile.TotalWaves) : "Приготовьтесь");
            UiKit.SetText(_killsText, "Убито: " + _session.Kills + "   Счёт: " + _session.Score);
            UiKit.SetText(_modulesText, ModulesLine(_session.Modules));

            string hint = string.Empty;
            if (_session.State == RunState.Intermission && _director != null && _director.Truck != null && _pawn != null)
            {
                if (_director.Truck.InShopRange(_pawn.transform.position)) hint = "E — прокачка";
                else hint = "Идите к грузовику за прокачкой";
            }
            UiKit.SetText(_hintText, hint);
        }

        private static string ModulesLine(ModuleLoadout modules)
        {
            if (modules == null || modules.Count == 0) return "Модули: нет";
            string line = "Модули: ";
            for (int i = 0; i < modules.Slots.Count; i++)
            {
                if (i > 0) line += ", ";
                line += ModuleCatalog.Name(modules.Slots[i]);
            }
            return line;
        }

        private void HandleKeys()
        {
            if (_endVisible) return;

            if (_shopVisible)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1)) Choose(0);
                if (Input.GetKeyDown(KeyCode.Alpha2)) Choose(1);
                if (Input.GetKeyDown(KeyCode.Alpha3)) Choose(2);
                if (Input.GetKeyDown(KeyCode.Escape)) CloseShop();
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (_session.State == RunState.Playing || _session.State == RunState.Intermission) _session.Pause();
                else if (_session.State == RunState.Paused) _session.Resume();
            }
        }

        public void ShowAnnouncement(string title, string subtitle)
        {
            UiKit.SetText(_announceTitle, title);
            UiKit.SetText(_announceSub, subtitle);
            _announceTimer = 2.6f;
            UiKit.Show(_announceGroup, true);
        }

        public void ShowIntermission(List<UpgradeOffer> offers, ModuleLoadout modules)
        {
            _offers = offers ?? new List<UpgradeOffer>();
            _modules = modules;
            UiKit.SetText(_hintText, "Подойдите к грузовику и нажмите E");
        }

        public void OpenShop(List<UpgradeOffer> offers, ModuleLoadout modules)
        {
            _offers = offers ?? new List<UpgradeOffer>();
            _modules = modules;
            _shopVisible = true;
            ShopClosed = false;
            if (_session != null) _session.IntermissionRemaining = Mathf.Max(_session.IntermissionRemaining, 45f);

            for (int i = 0; i < _offerRows.Count; i++)
            {
                bool has = i < _offers.Count;
                _offerRows[i].gameObject.SetActive(has);
                if (!has) continue;
                UpgradeOffer offer = _offers[i];
                UiKit.SetText(_offerLabels[i], (i + 1) + ". " + offer.Title + "\n<size=15><color=#b8b8b8>" + offer.Detail + "</color></size>");
            }
            UiKit.Show(_shopGroup, true);
        }

        private void Choose(int index)
        {
            if (!_shopVisible || _session == null) return;
            if (index < 0 || index >= _offers.Count) return;
            _session.Upgrades.Apply(_offers[index], _session.Modules);
            ApplyToPlayer();
            CloseShop();
        }

        private void ApplyToPlayer()
        {
            HealthPool health = _pawn == null ? null : _pawn.Health;
            if (health == null || _session == null) return;
            health.SetMaxHealth(120f + _session.Upgrades.MaxHealthBonus, true);
            health.EnsureMaxArmor(40f + _session.Upgrades.ArmorBonus);
            health.Heal(15f);
        }

        public void CloseShop()
        {
            _shopVisible = false;
            ShopClosed = true;
            UiKit.Show(_shopGroup, false);
            if (_session != null && _session.State == RunState.Shopping) _session.State = RunState.Intermission;
        }

        public void ShowEnd(bool victory, RunSession session)
        {
            _endVisible = true;
            UiKit.SetText(_endTitle, victory ? "Промзона зачищена" : "Вы погибли");
            int seconds = Mathf.RoundToInt(session.RunTime);
            UiKit.SetText(_endStats, "Волна " + session.Waves.Wave + " · убито " + session.Kills + " · счёт " + session.Score + " · время " + (seconds / 60) + ":" + (seconds % 60).ToString("00"));
            UiKit.Show(_endGroup, true);
            UiKit.Show(_shopGroup, false);
        }

        private EnemyAgent FindBoss()
        {
            if (_session == null || !_session.Waves.IsBossWave) return null;
            EnemyAgent[] all = FindObjectsByType<EnemyAgent>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].Kind == EnemyKind.Boss && all[i].IsAlive) return all[i];
            }
            return null;
        }
    }
}
