using System.Collections;
using UnityEngine;
using ZombieCore;

namespace ZombieGame
{
    /// <summary>Единственный объект сцены. Собирает карту, игрока и системы при старте.</summary>
    public sealed class Bootstrap : MonoBehaviour
    {
        public const int Seed = 20251;

        public DifficultyProfile Difficulty = DifficultyProfile.Default;

        [Header("Ссылки (заполняются автоматически)")]
        public WorldBuilder World;
        public RunSession Session;

        private void Awake()
        {
            QualitySettings.vSyncCount = 1;
            Application.targetFrameRate = 144;
            Physics.gravity = new Vector3(0f, -24f, 0f);
        }

        private IEnumerator Start()
        {
            Rng rng = new Rng(Seed);
            Session = new RunSession(Difficulty);

            if (World == null) World = GetComponent<WorldBuilder>();
            if (World == null) World = gameObject.AddComponent<WorldBuilder>();
            World.Build(rng);

            if (GetComponent<LightingSetup>() == null) gameObject.AddComponent<LightingSetup>();

            GameObject player = PlayerPawn.Create(World.PlayerSpawn, Session, rng);
            CameraRig rig = CameraRig.Create(player.transform);
            if (rig != null)
            {
                rig.sludge = null;
                rig.SetSludge(World.Sludge);
            }

            BloodSystem blood = gameObject.AddComponent<BloodSystem>();
            CombatSystem combat = gameObject.AddComponent<CombatSystem>();
            combat.Init(Session, blood, rig, rng);

            SludgeSystem sludge = gameObject.AddComponent<SludgeSystem>();
            sludge.Init(World.Sludge, World.GroundRenderer);

            TruckStation truck = TruckStation.Create(World.PlayerSpawn, Session);

            GameObject hudGo = new GameObject("HUD");
            hudGo.transform.SetParent(player.transform, false);
            Hud hud = hudGo.AddComponent<Hud>();

            PickupField pickups = gameObject.AddComponent<PickupField>();
            pickups.Init(Session, combat);

            AudioSynth audio = gameObject.AddComponent<AudioSynth>();

            GameDirector director = gameObject.AddComponent<GameDirector>();
            director.Init(Session, World, player, combat, blood, truck, hud, audio, rng);

            // Пара врагов уже гуляет по карте, чтобы игрок сразу видел движение.
            for (int i = 0; i < 3; i++)
            {
                V2 spot = World.RandomSpawnPoint(rng, World.PlayerSpawn, 38f);
                EnemyAgent.Spawn(EnemyKind.Walker, new Vector3(spot.X, 0f, spot.Z), 1f, director, i * 0.12f);
                yield return null;
            }

            yield return new WaitForSeconds(1.4f);
            if (Session != null && !Session.Waves.Started) director.BeginRun();
        }

        public static Bootstrap Find()
        {
            return FindFirstObjectByType<Bootstrap>();
        }
    }
}
