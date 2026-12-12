using System.Collections;
using UnityEngine;
using ZombieCore;
using ZombieUI;

namespace ZombieGame
{
    /// <summary>Точка входа. Собирает весь забег из кода: карту, игрока, врагов, свет, интерфейс.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class Bootstrap : MonoBehaviour
    {
        public static Bootstrap I;

        private GameObject _runRoot;
        private bool _building;

        private void Awake()
        {
            I = this;
            Application.targetFrameRate = 120;
            QualitySettings.vSyncCount = 0;
            Physics.queriesHitTriggers = false;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            AudioListener.volume = 0.85f;
            BuildRun();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoStart()
        {
            if (Object.FindFirstObjectByType<Bootstrap>() != null) return;
            GameObject go = new GameObject("Bootstrap");
            go.AddComponent<Bootstrap>();
        }

        private void BuildRun()
        {
            if (_building) return;
            _building = true;
            Time.timeScale = 1f;
            EnemyAgent.Active.Clear();
            PickupItem.All.Clear();

            _runRoot = new GameObject("Run");
            Transform root = _runRoot.transform;

            Sfx.Create(root);
            WorldBuilder.Build(root);
            LightingSetup.Apply(root);

            PlayerProgress progress = new PlayerProgress();
            PlayerPawn player = PlayerPawn.Create(root, progress);
            CameraRig.Create(root, player.transform);
            BloodSystem.Create(root);
            CombatSystem.Create(root);
            SludgeField sludge = new SludgeField(World.HalfSize, World.HalfSize, 0.20f, 14f, 5f);
            SludgeSystem.Create(root, sludge);
            TruckStation.Build(root, new Vector3(World.TruckZoneCenter.X, 0f, World.TruckZoneCenter.Z));

            Hud hud = Hud.Create(root);
            GameDirector.Create(root, hud, progress, sludge, DifficultyProfile.Default);

            _building = false;
        }

        public void RestartRun()
        {
            if (_building) return;
            StartCoroutine(RestartRoutine());
        }

        private IEnumerator RestartRoutine()
        {
            _building = true;
            Time.timeScale = 1f;
            Sfx.SetFlame(false);
            Sfx.SetAmbientVolume(0f);
            if (_runRoot != null) Destroy(_runRoot);
            _runRoot = null;
            EnemyAgent.Active.Clear();
            PickupItem.All.Clear();
            GameDirector.I = null;
            PlayerPawn.I = null;
            CombatSystem.I = null;
            BloodSystem.I = null;
            TruckStation.I = null;
            SludgeSystem.I = null;
            yield return null;
            _building = false;
            BuildRun();
        }
    }
}
