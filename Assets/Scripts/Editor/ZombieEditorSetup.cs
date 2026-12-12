using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ZombieGame.EditorTools
{
    /// <summary>Автонастройка URP, цветового пространства и сцены при импорте.</summary>
    [InitializeOnLoad]
    public static class ZombieEditorSetup
    {
        private const string SettingsFolder = "Assets/Settings";
        private const string PipelinePath = "Assets/Settings/ZombieURP.asset";
        private const string ScenePath = "Assets/Scenes/Main.unity";
        private const string InitializedKey = "ZombiePromzona.Initialized.v2";

        static ZombieEditorSetup()
        {
            EditorApplication.delayCall += AutoSetup;
        }

        [MenuItem("Zombie/Настроить проект (URP, сцена)")]
        public static void AutoSetup()
        {
            bool fresh = !EditorPrefs.GetBool(InitializedKey, false);
            ConfigurePipeline();
            ConfigurePlayerSettings();
            ConfigureScene();
            if (fresh) EditorPrefs.SetBool(InitializedKey, true);
        }

        [MenuItem("Zombie/Открыть сцену Main")]
        public static void OpenMainScene()
        {
            if (System.IO.File.Exists(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath);
            }
            else
            {
                Debug.LogWarning("Сцена Main.unity не найдена: " + ScenePath);
            }
        }

        private static void ConfigurePipeline()
        {
            if (GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset) return;

            UniversalRenderPipelineAsset existing = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (existing == null)
            {
                if (!AssetDatabase.IsValidFolder(SettingsFolder))
                {
                    AssetDatabase.CreateFolder("Assets", "Settings");
                }

                UniversalRenderPipelineAsset asset = UniversalRenderPipelineAsset.Create();
                asset.name = "ZombieURP";
                asset.renderScale = 1f;
                asset.shadowDistance = 90f;
                asset.supportsHDR = true;
                AssetDatabase.CreateAsset(asset, PipelinePath);
                AssetDatabase.SaveAssets();
                existing = asset;
                Debug.Log("Создан URP asset: " + PipelinePath);
            }

            GraphicsSettings.defaultRenderPipeline = existing;
            QualitySettings.renderPipeline = existing;
            AssetDatabase.SaveAssets();
        }

        private static void ConfigurePlayerSettings()
        {
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.companyName = "Promzona";
            PlayerSettings.productName = "Мёртвая промзона";
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.runInBackground = true;
        }

        private static void ConfigureScene()
        {
            if (!System.IO.File.Exists(ScenePath)) return;

            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            bool present = false;
            for (int i = 0; i < scenes.Length; i++)
            {
                if (scenes[i].path == ScenePath) present = true;
            }

            if (!present)
            {
                EditorBuildSettingsScene[] next = new EditorBuildSettingsScene[scenes.Length + 1];
                next[0] = new EditorBuildSettingsScene(ScenePath, true);
                for (int i = 0; i < scenes.Length; i++) next[i + 1] = scenes[i];
                EditorBuildSettings.scenes = next;
            }

            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorSceneManager.GetActiveScene().path != ScenePath && string.IsNullOrEmpty(EditorSceneManager.GetActiveScene().path))
            {
                EditorSceneManager.OpenScene(ScenePath);
            }
        }
    }
}
