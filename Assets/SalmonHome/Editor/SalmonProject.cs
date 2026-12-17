using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace SalmonHome.Editor
{
    public static class SalmonProject
    {
        public const string ScenePath = "Assets/SalmonHome/Scenes/TheWayHome.unity";
        [MenuItem("Salmon/Set up The Way Home")]
        public static string Setup()
        {
            if (EditorApplication.isPlaying) return "Stop Play mode before setting up the scene.";
            Directory.CreateDirectory("Assets/SalmonHome/Scenes"); Directory.CreateDirectory("Assets/SalmonHome/Resources/SalmonArt");
            if (!File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset"))
                TMPro.TMP_PackageResourceImporter.ImportResources(true, false, false);
            var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/SalmonHome/Resources/SalmonSprite.mat");
            if (!mat) { mat = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")); AssetDatabase.CreateAsset(mat, "Assets/SalmonHome/Resources/SalmonSprite.mat"); }
            BakeArt();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)); camera.tag = "MainCamera";
            camera.transform.position = new Vector3(-.8f, 1.7f, -10); camera.GetComponent<Camera>().orthographic = true; camera.GetComponent<Camera>().orthographicSize = 5.625f;
            new GameObject("Salmon - The Way Home").AddComponent<SalmonGame>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.companyName = "Salmon Resilience"; PlayerSettings.productName = "Salmon - The Way Home";
            PlayerSettings.defaultScreenWidth = 1280; PlayerSettings.defaultScreenHeight = 720; PlayerSettings.runInBackground = false;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip; PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true; PlayerSettings.WebGL.template = "PROJECT:SalmonRiver";
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Low);
            QualitySettings.vSyncCount = 0; QualitySettings.antiAliasing = 0;
            AssetDatabase.SaveAssets();
            return ScenePath;
        }
        [MenuItem("Salmon/Export original pixel sprites")]
        public static void BakeArt()
        {
            Directory.CreateDirectory("Assets/SalmonHome/Resources/SalmonArt");
            string[] names = { "Fish0", "Fish1", "Fish2", "Fish3", "Rock0", "Rock1", "Rock2", "Rock3", "Pine0", "Pine1", "Pine2", "Pine3", "Sky", "Mountain", "Water", "Fall", "Bed", "Reed", "Log", "Bird", "Wave", "Pixel" };
            foreach (string name in names)
            {
                string path = "Assets/SalmonHome/Resources/SalmonArt/" + name + ".png";
                if (File.Exists(path)) continue;
                var sprite = PixelArt.Get(name); File.WriteAllBytes(path, sprite.texture.EncodeToPNG());
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = PixelArt.PPU; importer.filterMode = FilterMode.Point; importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings); settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = new Vector2(sprite.pivot.x / sprite.texture.width, sprite.pivot.y / sprite.texture.height); importer.SetTextureSettings(settings); importer.SaveAndReimport();
            }
        }
    }
}
