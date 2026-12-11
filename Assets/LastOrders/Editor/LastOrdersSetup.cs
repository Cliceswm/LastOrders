using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace LastOrders.EditorTools
{
    /// <summary>
    /// Editor menu: Last Orders > Set Up Game Scene / Reset Saved Progress.
    /// The first time the project is opened, the scene and player settings are created automatically.
    /// </summary>
    [InitializeOnLoad]
    public static class LastOrdersSetup
    {
        const string SceneFolder = "Assets/LastOrders/Scenes";
        const string ScenePath = SceneFolder + "/LastOrders.unity";

        static LastOrdersSetup()
        {
            EditorApplication.delayCall += AutoSetUpOnFirstOpen;
        }

        static void AutoSetUpOnFirstOpen()
        {
            if (SessionState.GetBool("LastOrders.AutoSetup", false)) return;
            SessionState.SetBool("LastOrders.AutoSetup", true);
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            if (!File.Exists(ScenePath))
            {
                SetUpScene();
            }
            else if (SceneManager.GetActiveScene().path != ScenePath && string.IsNullOrEmpty(SceneManager.GetActiveScene().path))
            {
                EditorSceneManager.OpenScene(ScenePath); // open the game scene instead of an empty Untitled one
            }
        }

        [MenuItem("Last Orders/Set Up Game Scene")]
        public static void SetUpScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory(SceneFolder);
            ApplyPlayerSettings();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Stout;
            camGo.transform.position = new Vector3(8f, 6f, -10f);
            camGo.AddComponent<AudioListener>();

            AddGlobalLight2DIfUrp();

            new GameObject("Game").AddComponent<GameRoot>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.Refresh();
            Debug.Log("[Last Orders] Scene saved to " + ScenePath + " and set as the only scene in Build Settings. Press Play!");
        }

        static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = "Watson Melo";
            PlayerSettings.productName = "Last Orders";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
        }

        [MenuItem("Last Orders/Reset Saved Progress")]
        public static void ResetProgress()
        {
            SaveData.ResetAll();
            Debug.Log("[Last Orders] Saved bests, unlocked orders and tutorial flag cleared.");
        }

        /// <summary>
        /// URP's 2D Renderer draws sprites black when there is no 2D light. Add a Global Light 2D
        /// when URP is installed (done by reflection, so this also compiles without URP).
        /// </summary>
        static void AddGlobalLight2DIfUrp()
        {
#if UNITY_2019_3_OR_NEWER
            if (GraphicsSettings.currentRenderPipeline == null) return;
#endif
            Type lightType = Type.GetType("UnityEngine.Rendering.Universal.Light2D, Unity.RenderPipelines.Universal.Runtime");
            if (lightType == null) return;
            try
            {
                var go = new GameObject("Global Light 2D");
                Component light = go.AddComponent(lightType);
                var prop = lightType.GetProperty("lightType");
                if (prop != null && prop.CanWrite)
                {
                    object global = Enum.Parse(prop.PropertyType, "Global");
                    prop.SetValue(light, global, null);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Last Orders] Could not add a Global Light 2D automatically: " + e.Message +
                                 "\nAdd one yourself: GameObject > Light > Global Light 2D.");
            }
        }
    }

    /// <summary>Imports everything in Resources/Sprites as crisp pixel art (point filter, no compression).</summary>
    public class LastOrdersSpriteImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            string path = assetPath.Replace('\\', '/');
            if (!path.Contains("LastOrders/Resources/Sprites/")) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.spritePixelsPerUnit = 16;
        }
    }
}
