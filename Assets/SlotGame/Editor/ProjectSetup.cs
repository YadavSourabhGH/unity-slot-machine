using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PocketArcade.Editor
{
    /// <summary>Creates repeatable Unity assets and the single-scene Web build.</summary>
    public static class ProjectSetup
    {
        private const string Root = "Assets/SlotGame";
        private const string ScenePath = Root + "/Scenes/Arcade.unity";
        private const string ConfigPath = Root + "/Configuration/SlotGameConfig.asset";
        private const string PrefabPath = Root + "/Prefabs/SlotGame.prefab";

        [InitializeOnLoadMethod]
        private static void OnEditorLoaded()
        {
            EditorApplication.delayCall += () =>
            {
                if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode ||
                    File.Exists(ScenePath)) return;
                PrepareProject();
            };
        }

        [MenuItem("Pocket Arcade/Prepare Project")]
        public static void PrepareProject()
        {
            Directory.CreateDirectory(Root + "/Scenes");
            Directory.CreateDirectory(Root + "/Configuration");
            Directory.CreateDirectory(Root + "/Prefabs");
            AssetDatabase.Refresh();
            ConfigureTextures();
            var config = AssetDatabase.LoadAssetAtPath<SlotGameConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<SlotGameConfig>();
                config.cabinet = LoadSprite("cabinet");
                config.symbols = new[]
                {
                    Symbol("Seven", "seven", 25),
                    Symbol("Cherries", "cherries", 5),
                    Symbol("Bell", "bell", 10),
                    Symbol("Bar", "bar", 15)
                };
                AssetDatabase.CreateAsset(config, ConfigPath);
            }
            config.CreateRules();
            ConfigurePlayer();

            // Never overwrite a scene or prefab the developer may have edited.
            if (!File.Exists(ScenePath))
            {
                var previous = SceneManager.GetActiveScene();
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                SceneManager.SetActiveScene(scene);
                var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                cameraObject.tag = "MainCamera";
                var camera = cameraObject.GetComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = UIFactory.Ink;
                camera.cullingMask = 0;
                camera.orthographic = true;
                camera.allowHDR = false;
                camera.allowMSAA = false;

                GameObject game;
                var existingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                if (existingPrefab != null)
                    game = (GameObject)PrefabUtility.InstantiatePrefab(existingPrefab, scene);
                else
                {
                    game = new GameObject("Slot Game");
                    game.AddComponent<GameController>().Configure(config);
                    PrefabUtility.SaveAsPrefabAssetAndConnect(game, PrefabPath, InteractionMode.AutomatedAction);
                }
                // The HTML accessibility controls address this exact scene object.
                game.name = "Slot Game";
                EditorSceneManager.SaveScene(scene, ScenePath);
                EditorSceneManager.CloseScene(scene, true);
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("Pocket Arcade is ready. Open Assets/SlotGame/Scenes/Arcade.unity and press Play.");
        }

        [MenuItem("Pocket Arcade/Open Game Scene")]
        public static void OpenGameScene()
        {
            PrepareProject();
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Pocket Arcade/Build Web")]
        public static void BuildWeb()
        {
            PrepareProject();
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
                throw new BuildFailedException("Install Web Build Support for this Editor in Unity Hub.");
            string output = Path.GetFullPath("Builds/Web");
            Directory.CreateDirectory(output);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = output,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Web build failed. See the Unity build log.");

            // Static-host configuration ships beside index.html.
            File.Copy("Deployment/netlify.toml", Path.Combine(output, "netlify.toml"), true);
            File.Copy("Deployment/_headers", Path.Combine(output, "_headers"), true);
            File.Copy("Deployment/vercel.json", Path.Combine(output, "vercel.json"), true);
            Debug.Log("Web build complete: " + output);
        }

        private static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "Pocket Arcade";
            PlayerSettings.productName = "Jackpot — Pocket Arcade";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.defaultWebScreenWidth = 1000;
            PlayerSettings.defaultWebScreenHeight = 1000;
            PlayerSettings.runInBackground = false;
            PlayerSettings.colorSpace = ColorSpace.Gamma;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.WebGL, ScriptingImplementation.IL2CPP);
            // Low stripping avoids accidentally removing reflected UI types.
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Low);
            PlayerSettings.WebGL.template = "PROJECT:PocketArcade";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            // Static hosts may omit Content-Encoding. Unity's fallback supports
            // the generated .unityweb files without special server middleware.
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.nameFilesAsHashes = true;
            PlayerSettings.WebGL.threadsSupport = false;
            PlayerSettings.WebGL.initialMemorySize = 64;
            PlayerSettings.WebGL.maximumMemorySize = 256;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            QualitySettings.antiAliasing = 0;
            QualitySettings.shadows = ShadowQuality.Disable;
            QualitySettings.vSyncCount = 0;
            QualitySettings.pixelLightCount = 0;
        }

        private static SymbolDefinition Symbol(string label, string file, int multiplier)
        {
            return new SymbolDefinition { displayName = label, sprite = LoadSprite(file), payoutMultiplier = multiplier };
        }

        private static Sprite LoadSprite(string name) =>
            AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Art/" + name + ".png");

        private static void ConfigureTextures()
        {
            foreach (string path in Directory.GetFiles(Root + "/Art", "*.png"))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path.Replace('\\', '/'));
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.isReadable = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = 1024;
                importer.spritePixelsPerUnit = 100;
                importer.SaveAndReimport();
            }
        }
    }
}
