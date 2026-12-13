using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using IEEE.Noosphere.Core;
using IEEE.Noosphere.Quiz;

namespace IEEE.Noosphere.Editor
{
    /// <summary>
    /// Automates asset import settings, ScriptableObject QuestionBank creation,
    /// scene assembly, and Windows Standalone x64 executable builds.
    /// </summary>
    public static class NoosphereBuildPipeline
    {
        private const string MainScenePath = "Assets/Scenes/NoosphereMain.unity";
        private const string BuildExePath = "../Builds/Windows/IEEE_ISIMG_NOOSPHERE.exe";

        [MenuItem("Noosphere/1. Prepare Assets & ScriptableObjects")]
        public static void PrepareAssets()
        {
            ImportTmpEssentialResourcesIfNeeded();
            NoosphereTextureGenerator.GenerateAllTextures();
            ConfigureSpriteImporters("Assets/Branding/OfficialLogo");
            ConfigureSpriteImporters("Assets/Textures/Badges");
            ConfigureModelImporters("Assets/Models");
            GenerateScriptableObjectQuestionBanks();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[NoosphereBuildPipeline] Assets prepared.");
        }

        [MenuItem("Noosphere/2. Build Complete Noosphere Scene")]
        public static void BuildCompleteScene()
        {
            PrepareAssets();
            NoosphereSceneBuilder.BuildMainScene(MainScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainScenePath, true)
            };
            AssetDatabase.SaveAssets();
            Debug.Log("[NoosphereBuildPipeline] Scene built and registered in Build Settings.");
        }

        [MenuItem("Noosphere/3. Build Windows Standalone")]
        public static void BuildWindowsStandalone()
        {
            BuildCompleteScene();

            PlayerSettings.productName = "IEEE ISIMG NOOSPHERE";
            PlayerSettings.companyName = "IEEE ISIMG Student Branch";
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.runInBackground = true;

            string fullOutPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", BuildExePath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullOutPath));

            var options = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = fullOutPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[NoosphereBuildPipeline] BUILD SUCCEEDED: {fullOutPath} ({summary.totalSize / (1024f * 1024f):F2} MB)");
            }
            else
            {
                Debug.LogError($"[NoosphereBuildPipeline] BUILD FAILED: {summary.result} (Errors: {summary.totalErrors})");
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        private static void ImportTmpEssentialResourcesIfNeeded()
        {
            if (Directory.Exists(Path.Combine(Application.dataPath, "TextMesh Pro"))) return;

            string pkgDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Library", "PackageCache"));
            if (!Directory.Exists(pkgDir)) return;

            foreach (string dir in Directory.GetDirectories(pkgDir, "com.unity.ugui*"))
            {
                string tmpPkg = Path.Combine(dir, "Package Resources", "TMP Essential Resources.unitypackage");
                if (File.Exists(tmpPkg))
                {
                    AssetDatabase.ImportPackage(tmpPkg, false);
                    AssetDatabase.Refresh();
                    Debug.Log("[NoosphereBuildPipeline] Imported TMP Essential Resources.");
                    break;
                }
            }
        }

        private static void ConfigureSpriteImporters(string folderAssetPath)
        {
            // Official logo: its small "IEEE Student Branch" line needs resolution + mipmaps to stay legible
            // when the 5622 px source is drawn ~400 px wide in the HUD.
            bool isLogo = folderAssetPath.Contains("OfficialLogo");
            int maxSize = isLogo ? 2048 : 1024;
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folderAssetPath });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is TextureImporter ti)
                {
                    bool dirty = false;
                    if (ti.textureType != TextureImporterType.Sprite)
                    {
                        ti.textureType = TextureImporterType.Sprite;
                        dirty = true;
                    }
                    if (!ti.alphaIsTransparency)
                    {
                        ti.alphaIsTransparency = true;
                        dirty = true;
                    }
                    if (ti.maxTextureSize != maxSize)
                    {
                        ti.maxTextureSize = maxSize;
                        dirty = true;
                    }
                    if (isLogo && (!ti.mipmapEnabled || ti.textureCompression != TextureImporterCompression.Uncompressed))
                    {
                        ti.mipmapEnabled = true;
                        ti.textureCompression = TextureImporterCompression.Uncompressed;
                        dirty = true;
                    }
                    if (dirty) ti.SaveAndReimport();
                }
            }
        }

        private static void ConfigureModelImporters(string folderAssetPath)
        {
            string[] guids = AssetDatabase.FindAssets("t:Model", new[] { folderAssetPath });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is ModelImporter mi)
                {
                    bool dirty = false;
                    if (mi.materialImportMode != ModelImporterMaterialImportMode.ImportViaMaterialDescription)
                    {
                        mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                        dirty = true;
                    }
                    if (dirty) mi.SaveAndReimport();
                }
            }
        }

        private static void GenerateScriptableObjectQuestionBanks()
        {
            string jsonDir = Path.Combine(Application.streamingAssetsPath, "QuestionBank");
            string soDir = "Assets/ScriptableObjects/QuestionBanks";
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "ScriptableObjects", "QuestionBanks"));
            AssetDatabase.Refresh();

            if (!Directory.Exists(jsonDir)) return;
            foreach (string file in Directory.GetFiles(jsonDir, "*.json"))
            {
                var parsed = JsonUtility.FromJson<QuestionBankFile>(File.ReadAllText(file));
                if (parsed == null || string.IsNullOrEmpty(parsed.communityId)) continue;

                string assetPath = $"{soDir}/QB_{parsed.communityId}.asset";
                var existing = AssetDatabase.LoadAssetAtPath<QuestionBankAsset>(assetPath);
                if (existing == null)
                {
                    existing = ScriptableObject.CreateInstance<QuestionBankAsset>();
                    AssetDatabase.CreateAsset(existing, assetPath);
                }
                existing.communityId = parsed.communityId;
                existing.communityTitle = parsed.communityTitle;
                existing.categoryType = parsed.categoryType;
                existing.questions = parsed.questions;
                EditorUtility.SetDirty(existing);
            }
        }
    }
}
