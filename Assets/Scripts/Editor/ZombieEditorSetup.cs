using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using ZombieGame;

namespace ZombieGame.EditorTools
{
    /// <summary>Автонастройка проекта: URP, цветовое пространство, сцена, build settings.</summary>
    [InitializeOnLoad]
    public static class ZombieEditorSetup
    {
        private const string ScenePath = "Assets/Scenes/Main.unity";
        private const string SettingsFolder = "Assets/Settings";
        private const string UrpPath = SettingsFolder + "/ZombieURP.asset";
        private const string RendererPath = SettingsFolder + "/ZombieRenderer.asset";
        private const string SessionKey = "ZombieSetupDone";

        static ZombieEditorSetup()
        {
            EditorApplication.delayCall += AutoSetup;
        }

        private static void AutoSetup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            EnsureProject(false);
            if (!SessionState.GetBool(SessionKey, false))
            {
                SessionState.SetBool(SessionKey, true);
                OpenMainSceneIfNeeded();
            }
        }

        [MenuItem("Zombie/Настроить проект (URP, сцена)")]
        public static void SetupMenu()
        {
            EnsureProject(true);
            OpenMainSceneIfNeeded();
            EditorUtility.DisplayDialog("Зомби-шутер", "Проект настроен. Откройте сцену Assets/Scenes/Main.unity и нажмите Play.", "Ок");
        }

        [MenuItem("Zombie/Открыть сцену Main")]
        public static void OpenSceneMenu()
        {
            EnsureScene();
            if (EditorApplication.isPlaying) return;
            EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Zombie/Пересоздать сцену Main")]
        public static void RecreateSceneMenu()
        {
            if (File.Exists(ScenePath)) AssetDatabase.DeleteAsset(ScenePath);
            EnsureScene();
            OpenMainSceneIfNeeded();
        }

        public static void EnsureProject(bool verbose)
        {
            EnsureFolders();
            SetupUrp(verbose);
            SetupPlayerSettings();
            EnsureScene();
            AddSceneToBuild();
            AssetDatabase.SaveAssets();
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
            if (!AssetDatabase.IsValidFolder(SettingsFolder)) AssetDatabase.CreateFolder("Assets", "Settings");
        }

        private static void SetupUrp(bool verbose)
        {
            UniversalRenderPipelineAsset asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpPath);
            if (asset == null)
            {
                try
                {
                    UniversalRendererData renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
                    if (renderer == null)
                    {
                        renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                        AssetDatabase.CreateAsset(renderer, RendererPath);
                    }
                    asset = UniversalRenderPipelineAsset.Create(renderer);
                    AssetDatabase.CreateAsset(asset, UrpPath);
                    EditorUtility.SetDirty(asset);
                    EditorUtility.SetDirty(renderer);
                    if (verbose) Debug.Log("Zombie: создан URP asset " + UrpPath);
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning("Zombie: не удалось создать URP asset. Игра запустится на встроенном рендере. " + e.Message);
                    return;
                }
            }

            if (asset == null) return;
            GraphicsSettings.defaultRenderPipeline = asset;
            string[] levels = QualitySettings.names;
            for (int i = 0; i < levels.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = asset;
            }
            if (levels.Length > 0) QualitySettings.SetQualityLevel(levels.Length - 1, false);
            AssetDatabase.SaveAssets();
        }

        private static void SetupPlayerSettings()
        {
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.productName = "Мёртвая промзона";
            PlayerSettings.companyName = "Local Games";
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.runInBackground = true;
        }

        private static void EnsureScene()
        {
            if (!File.Exists(ScenePath)) CreateScene();
        }

        private static void CreateScene()
        {
            if (EditorApplication.isPlaying) return;
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject go = new GameObject("Bootstrap");
            go.AddComponent<Bootstrap>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            Debug.Log("Zombie: создана сцена " + ScenePath);
        }

        private static void AddSceneToBuild()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            for (int i = 0; i < scenes.Length; i++)
            {
                if (scenes[i].path == ScenePath) return;
            }
            EditorBuildSettingsScene[] next = new EditorBuildSettingsScene[scenes.Length + 1];
            System.Array.Copy(scenes, next, scenes.Length);
            next[scenes.Length] = new EditorBuildSettingsScene(ScenePath, true);
            EditorBuildSettings.scenes = next;
        }

        private static void OpenMainSceneIfNeeded()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Scene active = SceneManager.GetActiveScene();
            if (active.path == ScenePath) return;
            if (string.IsNullOrEmpty(active.path) && !active.isDirty)
            {
                EditorSceneManager.OpenScene(ScenePath);
            }
        }
    }
}
