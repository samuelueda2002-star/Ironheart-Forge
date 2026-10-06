#if UNITY_EDITOR
using System.IO;
using MasterSmith;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MasterSmith.Editor
{
    [InitializeOnLoad]
    internal static class MasterSmithPrototypeBuilder
    {
        private const string RootFolder = "Assets/MasterSmith";
        private const string ScenesFolder = RootFolder + "/Scenes";
        private const string MenuScenePath = ScenesFolder + "/MainMenu.unity";
        private const string WorkshopScenePath = ScenesFolder + "/Workshop.unity";
        private const string GameScenePath = ScenesFolder + "/ForgeGame.unity";
        private const string WorkshopTexturePath = RootFolder + "/Resources/MasterSmith/Art/Workshop.jpg";

        static MasterSmithPrototypeBuilder()
        {
            EditorApplication.delayCall += BuildIfNeeded;
        }

        [MenuItem("Ironheart Forge/Rebuild Playable Prototype")]
        private static void RebuildFromMenu()
        {
            BuildPrototype();
        }

        [MenuItem("Ironheart Forge/Create Workshop Scene")]
        private static void CreateWorkshopFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            {
                Debug.LogWarning("[Ironheart Forge] Saia do Play Mode e aguarde a compilacao antes de criar a oficina.");
                return;
            }

            BuildWorkshopScene();
        }

        private static void BuildIfNeeded()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            {
                return;
            }

            bool coreScenesExist = File.Exists(MenuScenePath) && File.Exists(GameScenePath);
            if (!coreScenesExist)
            {
                BuildPrototype();
                return;
            }

            if (!File.Exists(WorkshopScenePath))
            {
                BuildWorkshopScene();
            }
        }

        private static void BuildPrototype()
        {
            if (!Directory.Exists(RootFolder))
            {
                Directory.CreateDirectory(RootFolder);
            }

            if (!Directory.Exists(ScenesFolder))
            {
                Directory.CreateDirectory(ScenesFolder);
            }

            if (!File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset"))
            {
                TMP_PackageResourceImporter.ImportResources(true, false, false);
            }

            ConfigureWorkshopTexture();
            CreateScene<MainMenuController>(MenuScenePath, "MainMenuController");
            CreateScene<WorkshopSceneController>(WorkshopScenePath, "WorkshopSceneController");
            CreateScene<ForgeGameController>(GameScenePath, "ForgeGameController");

            ConfigureBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);
            Debug.Log("[Ironheart Forge] Playable prototype created: MainMenu -> Workshop -> ForgeGame. Press Play to test.");
        }

        private static void BuildWorkshopScene()
        {
            if (!Directory.Exists(ScenesFolder))
            {
                Directory.CreateDirectory(ScenesFolder);
            }

            ConfigureWorkshopTexture();
            CreateScene<WorkshopSceneController>(WorkshopScenePath, "WorkshopSceneController");
            ConfigureBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);
            Debug.Log("[Ironheart Forge] Workshop scene created and added to Build Settings.");
        }

        private static void ConfigureWorkshopTexture()
        {
            AssetDatabase.ImportAsset(WorkshopTexturePath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = AssetImporter.GetAtPath(WorkshopTexturePath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError("[Ironheart Forge] Workshop texture not found at " + WorkshopTexturePath);
                return;
            }

            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 4096;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
        }

        private static void ConfigureBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MenuScenePath, true),
                new EditorBuildSettingsScene(WorkshopScenePath, true),
                new EditorBuildSettingsScene(GameScenePath, true)
            };
        }

        private static void CreateScene<T>(string path, string rootName) where T : Component
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject root = new GameObject(rootName);
            root.AddComponent<T>();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, path);
        }
    }
}
#endif
