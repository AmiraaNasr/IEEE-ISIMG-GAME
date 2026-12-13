using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using IEEE.Noosphere.Audio;
using IEEE.Noosphere.Core;
using IEEE.Noosphere.Player;
using IEEE.Noosphere.Quiz;
using IEEE.Noosphere.UI;
using IEEE.Noosphere.World;

namespace IEEE.Noosphere.Editor
{
    /// <summary>
    /// Programmatically constructs the complete playable NoosphereMain.unity scene,
    /// combining Blender 3D models, reflective plaza surfaces, URP bloom/lighting,
    /// starry twilight sky with planets, 6 colorful community portals & themed islands,
    /// Knowledge Core temple rotunda, trees/planters/architecture, and a professional HUD.
    /// </summary>
    public static class NoosphereSceneBuilder
    {
        private static readonly Color ColDeepNavy = new Color(0.03f, 0.06f, 0.14f);
        private static readonly Color ColPanelBg = new Color(0.04f, 0.09f, 0.21f, 0.94f);
        private static readonly Color ColCardBg = new Color(0.07f, 0.14f, 0.30f, 0.95f);
        private static readonly Color ColCyan = new Color(0f, 0.90f, 1f);
        private static readonly Color ColIEEEBlue = new Color(0f, 0.48f, 0.78f);
        private static readonly Color ColWhite = new Color(0.96f, 0.98f, 1f);

        private static Dictionary<string, Material> _matCache;

        private struct PortalSpec
        {
            public string id;
            public string shortTitle;
            public string fullTitle;
            public string categoryTag;
            public float angleDeg;
            public string landmarkFbx;
            public string iconPath;
            public Color color;
            public string matKey;
        }

        private static readonly PortalSpec[] CommunitySpecs =
        {
            new PortalSpec
            {
                id = "CIS", shortTitle = "CIS", fullTitle = "Computational Intelligence Society",
                categoryTag = "Technical Chapter", angleDeg = -64f,
                landmarkFbx = "Assets/Models/CIS_Landmark.fbx",
                iconPath = "Assets/Textures/Generated/icon_cis.png",
                color = new Color(0.149f, 0.706f, 0.890f), matKey = "Mat_VioletGlow"
            },
            new PortalSpec
            {
                id = "CS", shortTitle = "CS", fullTitle = "Computer Society",
                categoryTag = "Technical Chapter", angleDeg = -44f,
                landmarkFbx = "Assets/Models/CS_Landmark.fbx",
                iconPath = "Assets/Textures/Generated/icon_cs.png",
                color = new Color(0.976f, 0.639f, 0.110f), matKey = "Mat_EmeraldGlow"
            },
            new PortalSpec
            {
                id = "RAS", shortTitle = "RAS", fullTitle = "Robotics & Automation Society",
                categoryTag = "Technical Chapter", angleDeg = -25f,
                landmarkFbx = "Assets/Models/RAS_Landmark.fbx",
                iconPath = "Assets/Textures/Generated/icon_ras.png",
                color = new Color(0.325f, 0.220f, 0.302f), matKey = "Mat_AmberGlow"
            },
            new PortalSpec
            {
                id = "IAS", shortTitle = "IAS", fullTitle = "Industry Applications Society",
                categoryTag = "Technical Chapter", angleDeg = 25f,
                landmarkFbx = "Assets/Models/IAS_Landmark.fbx",
                iconPath = "Assets/Textures/Generated/icon_ias.png",
                color = new Color(0.0f, 0.604f, 0.267f), matKey = "Mat_GoldGlow"
            },
            new PortalSpec
            {
                id = "WIE", shortTitle = "WIE", fullTitle = "Women in Engineering",
                categoryTag = "Affinity Group", angleDeg = 44f,
                landmarkFbx = "Assets/Models/WIE_Landmark.fbx",
                iconPath = "Assets/Textures/Generated/icon_wie.png",
                color = new Color(0.475f, 0.212f, 0.557f), matKey = "Mat_MagentaGlow"
            },
            new PortalSpec
            {
                id = "SIGHT", shortTitle = "SIGHT", fullTitle = "Special Interest Group on\nHumanitarian Technology",
                categoryTag = "Affinity Group", angleDeg = 64f,
                landmarkFbx = "Assets/Models/SIGHT_Landmark.fbx",
                iconPath = "Assets/Textures/Generated/icon_sight.png",
                color = new Color(1.0f, 1.0f, 1.0f), matKey = "Mat_CyanGlow"
            }
        };

        // Layout constants live in NoosphereWorldLayout (shared with the runtime fix-up pass)
        private const float TerraceZ = NoosphereWorldLayout.TerraceZ;
        private const float CoreCenterZ = NoosphereWorldLayout.CoreCenterZ;
        private const float CoreSphereDrop = NoosphereWorldLayout.CoreSphereDrop;

        public static void BuildMainScene(string scenePath)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(Application.dataPath, "..", scenePath)));
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Materials"));

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _matCache = BuildMaterials();

            SetupEnvironmentAndLighting();

            // Root managers container
            var systemsRoot = new GameObject("--- SYSTEMS ---");
            var bootstrap = systemsRoot.AddComponent<GameBootstrap>();
            bootstrap.localizationManager = systemsRoot.AddComponent<LocalizationManager>();
            bootstrap.stateManager = systemsRoot.AddComponent<GameStateManager>();
            bootstrap.scoreManager = systemsRoot.AddComponent<ScoreManager>();
            bootstrap.badgeManager = systemsRoot.AddComponent<BadgeManager>();
            bootstrap.progressionManager = systemsRoot.AddComponent<ProgressionManager>();
            bootstrap.saveManager = systemsRoot.AddComponent<SaveManager>();
            bootstrap.exhibitionMode = systemsRoot.AddComponent<ExhibitionModeManager>();
            bootstrap.inputManager = systemsRoot.AddComponent<InputManager>();
            bootstrap.interactionSystem = systemsRoot.AddComponent<InteractionSystem>();
            bootstrap.destinationManager = systemsRoot.AddComponent<DestinationManager>();
            bootstrap.questionDatabase = systemsRoot.AddComponent<QuestionDatabase>();
            bootstrap.quizManager = systemsRoot.AddComponent<QuizManager>();
            bootstrap.audioManager = systemsRoot.AddComponent<AudioManager>();

            AssignAudioClips(bootstrap.audioManager);
            AssignBadgeSprites(bootstrap);

            // Build 3D World
            var worldRoot = new GameObject("--- NOOSPHERE WORLD ---");
            var coreController = BuildCentralPlazaAndCore(worldRoot.transform, bootstrap.destinationManager);
            bootstrap.knowledgeCore = coreController;

            BuildWelcomePavilion(worldRoot.transform, bootstrap.destinationManager);
            var portalWorldPositions = BuildSixPortalsAndIslands(worldRoot.transform, bootstrap.destinationManager, coreController);
            BuildArchitectureAndFoliage(worldRoot.transform);
            BuildCosmicSkyProps(worldRoot.transform);

            // Spawn & Attract Camera targets (frames the robot + staircase + 6 portals + Knowledge Core!)
            var spawnGo = new GameObject("PlayerSpawnPoint");
            spawnGo.transform.SetParent(worldRoot.transform);
            spawnGo.transform.position = new Vector3(0f, 0.05f, -13.5f);
            spawnGo.transform.rotation = Quaternion.identity;
            bootstrap.playerSpawnPoint = spawnGo.transform;

            var attractCam = new GameObject("AttractCamPoint");
            attractCam.transform.SetParent(worldRoot.transform);
            attractCam.transform.position = new Vector3(0f, 4.6f, -20.5f);
            bootstrap.attractCamPoint = attractCam.transform;

            var attractTarget = new GameObject("AttractLookTarget");
            attractTarget.transform.SetParent(worldRoot.transform);
            attractTarget.transform.position = new Vector3(0f, 6.2f, 19.0f);
            bootstrap.attractLookTarget = attractTarget.transform;

            // Player & Camera
            var player = BuildPlayer(spawnGo.transform.position);
            bootstrap.playerController = player;

            var camManager = BuildMainCamera();
            bootstrap.cameraManager = camManager;

            // UI & EventSystem
            var uiManager = BuildCanvasUI(portalWorldPositions);
            bootstrap.uiManager = uiManager;

            // Bake layout + colliders + island zones exactly as the runtime pass applies them
            NoosphereWorldLayout.Apply(coreController, bootstrap.attractLookTarget);

            EditorSceneManager.SaveScene(scene, scenePath);
            Debug.Log($"[NoosphereSceneBuilder] Saved redesigned scene to {scenePath}");
        }

        private static Dictionary<string, Material> BuildMaterials()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var dict = new Dictionary<string, Material>();

            Material MakeMat(string fileName, Color baseCol, float metallic, float smoothness,
                Color? emission = null, float emIntensity = 1f, Texture2D mainTex = null, Texture2D emTex = null, bool transparent = false)
            {
                string path = $"Assets/Materials/{fileName}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(urpLit);
                    AssetDatabase.CreateAsset(mat, path);
                }
                mat.shader = urpLit;
                mat.SetColor("_BaseColor", baseCol);
                mat.SetFloat("_Metallic", metallic);
                mat.SetFloat("_Smoothness", smoothness);
                if (mainTex != null) mat.SetTexture("_BaseMap", mainTex);

                if (transparent)
                {
                    mat.SetFloat("_Surface", 1f);
                    mat.SetFloat("_Blend", 0f);
                    mat.SetOverrideTag("RenderType", "Transparent");
                    mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                    mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                    mat.SetInt("_ZWrite", 0);
                    mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    mat.renderQueue = 3000;
                }
                else
                {
                    mat.SetFloat("_Surface", 0f);
                    mat.SetOverrideTag("RenderType", "Opaque");
                    mat.SetInt("_SrcBlend", (int)BlendMode.One);
                    mat.SetInt("_DstBlend", (int)BlendMode.Zero);
                    mat.SetInt("_ZWrite", 1);
                    mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    mat.renderQueue = -1;
                }

                if (emission.HasValue)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", emission.Value * emIntensity);
                    if (emTex != null) mat.SetTexture("_EmissionMap", emTex);
                }
                else
                {
                    mat.DisableKeyword("_EMISSION");
                }
                EditorUtility.SetDirty(mat);
                return mat;
            }

            var plazaAlb = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Generated/plaza_floor_albedo.png");
            var plazaEm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Generated/plaza_floor_emissive.png");
            var globeTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Generated/knowledge_globe_tex.png");
            var craterTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Generated/planet_crater.png");
            var gasTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Generated/planet_gas.png");

            dict["Mat_DarkNavy"] = MakeMat("Mat_DarkNavy", new Color(0.06f, 0.11f, 0.24f), 0.50f, 0.72f);
            dict["Mat_MidnightSlate"] = MakeMat("Mat_MidnightSlate", new Color(0.11f, 0.18f, 0.34f), 0.55f, 0.76f);
            dict["Mat_BrushedSilver"] = MakeMat("Mat_BrushedSilver", new Color(0.76f, 0.83f, 0.92f), 0.85f, 0.82f);
            dict["Mat_CrispWhite"] = MakeMat("Mat_CrispWhite", new Color(0.94f, 0.97f, 1.0f), 0.15f, 0.76f);
            dict["Mat_CyanGlow"] = MakeMat("Mat_CyanGlow", ColCyan, 0.1f, 0.92f, ColCyan, 2.4f);
            dict["Mat_IEEEBlue"] = MakeMat("Mat_IEEEBlue", ColIEEEBlue, 0.35f, 0.80f, new Color(0.05f, 0.58f, 1.0f), 1.6f);
            dict["Mat_VioletGlow"] = MakeMat("Mat_VioletGlow", new Color(0.58f, 0.24f, 1f), 0.2f, 0.85f, new Color(0.58f, 0.24f, 1f), 2.4f);
            dict["Mat_AmberGlow"] = MakeMat("Mat_AmberGlow", new Color(1f, 0.48f, 0f), 0.2f, 0.85f, new Color(1f, 0.48f, 0f), 2.4f);
            dict["Mat_GoldGlow"] = MakeMat("Mat_GoldGlow", new Color(1f, 0.74f, 0.08f), 0.2f, 0.85f, new Color(1f, 0.74f, 0.08f), 2.3f);
            dict["Mat_TealGlow"] = MakeMat("Mat_TealGlow", new Color(0f, 0.82f, 0.72f), 0.2f, 0.85f, new Color(0f, 0.82f, 0.72f), 2.2f);
            dict["Mat_EmeraldGlow"] = MakeMat("Mat_EmeraldGlow", new Color(0.976f, 0.639f, 0.110f), 0.2f, 0.85f, new Color(0.976f, 0.639f, 0.110f), 2.3f);
            dict["Mat_MagentaGlow"] = MakeMat("Mat_MagentaGlow", new Color(1f, 0.18f, 0.50f), 0.2f, 0.85f, new Color(1f, 0.18f, 0.50f), 2.4f);

            // Reflective glossy deck floor
            dict["Mat_DeckGrid"] = MakeMat("Mat_DeckGrid", Color.white, 0.64f, 0.94f, new Color(0.0f, 0.65f, 0.95f), 0.55f, plazaAlb, plazaEm);
            dict["Mat_KnowledgeGlobe"] = MakeMat("Mat_KnowledgeGlobe", Color.white, 0.1f, 0.85f, new Color(0.24f, 0.72f, 1.0f), 2.1f, globeTex, globeTex);
            dict["Mat_PortalGlass"] = MakeMat("Mat_PortalGlass", new Color(0.2f, 0.75f, 1f, 0.42f), 0.1f, 0.95f, new Color(0.2f, 0.75f, 1f), 1.5f, null, null, true);

            dict["Mat_TreeBark"] = MakeMat("Mat_TreeBark", new Color(0.26f, 0.18f, 0.13f), 0.0f, 0.22f);
            dict["Mat_Foliage"] = MakeMat("Mat_Foliage", new Color(0.14f, 0.58f, 0.28f), 0.0f, 0.35f);
            dict["Mat_FlowerViolet"] = MakeMat("Mat_FlowerViolet", new Color(0.86f, 0.24f, 0.96f), 0.0f, 0.45f, new Color(0.86f, 0.24f, 0.96f), 0.7f);
            dict["Mat_PlanetCrater"] = MakeMat("Mat_PlanetCrater", Color.white, 0.0f, 0.25f, new Color(0.28f, 0.36f, 0.58f), 0.65f, craterTex);
            dict["Mat_PlanetGas"] = MakeMat("Mat_PlanetGas", Color.white, 0.0f, 0.30f, new Color(0.26f, 0.52f, 0.92f), 0.75f, gasTex);

            return dict;
        }

        private static void ApplyNoosphereMaterials(GameObject root, bool isDeckGrid = false)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    string mName = mats[i] != null ? mats[i].name : "";
                    if (isDeckGrid && r.gameObject.name.Contains("PlatformDeck"))
                    {
                        mats[i] = _matCache["Mat_DeckGrid"];
                        continue;
                    }
                    foreach (var kv in _matCache)
                    {
                        if (mName.Contains(kv.Key))
                        {
                            mats[i] = kv.Value;
                            break;
                        }
                    }
                }
                r.sharedMaterials = mats;
            }
        }

        private static void SetupEnvironmentAndLighting()
        {
            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                var skyMat = new Material(skyShader);
                skyMat.SetColor("_SkyTint", new Color(0.03f, 0.09f, 0.26f));
                skyMat.SetColor("_GroundColor", new Color(0.01f, 0.03f, 0.08f));
                skyMat.SetFloat("_Exposure", 1.05f);
                skyMat.SetFloat("_AtmosphereThickness", 0.55f);
                skyMat.SetFloat("_SunSize", 0.018f);
                AssetDatabase.CreateAsset(skyMat, "Assets/Materials/Mat_NoosphereSky.mat");
                RenderSettings.skybox = skyMat;
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.22f, 0.36f, 0.65f);
            RenderSettings.ambientEquatorColor = new Color(0.12f, 0.22f, 0.42f);
            RenderSettings.ambientGroundColor = new Color(0.05f, 0.09f, 0.18f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.04f, 0.09f, 0.22f);
            RenderSettings.fogDensity = 0.0032f;

            // Directional Key Light (crisp twilight moonlight + warm horizon rim)
            var dirGo = new GameObject("Directional Key Light");
            var dirLight = dirGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = new Color(0.88f, 0.94f, 1.0f);
            dirLight.intensity = 1.45f;
            dirLight.shadows = LightShadows.Soft;
            dirGo.transform.rotation = Quaternion.Euler(38f, -28f, 0f);

            var fillGo = new GameObject("Horizon Rim Light");
            var fillLight = fillGo.AddComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.color = new Color(0.45f, 0.42f, 1.0f);
            fillLight.intensity = 0.55f;
            fillGo.transform.rotation = Quaternion.Euler(20f, 145f, 0f);

            // Global Realtime Box-Projected Reflection Probe for the glossy reflective plaza floor
            var probeGo = new GameObject("PlazaReflectionProbe");
            probeGo.transform.position = new Vector3(0f, 3.0f, 2.0f);
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.EveryFrame;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
            probe.resolution = 512;
            probe.hdr = true;
            probe.boxProjection = true;
            probe.size = new Vector3(72f, 36f, 72f);

            // Post Processing Volume (Bloom + Vignette + Color Adjustments)
            var volGo = new GameObject("Noosphere PostProcess Volume");
            var volume = volGo.AddComponent<Volume>();
            volume.isGlobal = true;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, "Assets/Materials/NoosphereVolumeProfile.asset");
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.value = 0.85f;
            bloom.threshold.value = 0.95f;
            bloom.scatter.value = 0.68f;
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.value = 0.20f;
            var tonemap = profile.Add<Tonemapping>(true);
            tonemap.mode.value = TonemappingMode.ACES;
            volume.sharedProfile = profile;
        }

        private static KnowledgeCoreController BuildCentralPlazaAndCore(Transform parent, DestinationManager destMgr)
        {
            var hubGo = new GameObject("CentralHub");
            hubGo.transform.SetParent(parent);

            // Main Reflective Plaza Deck (radius ~37m, top at y = 0.00 so camera is always inside plaza)
            var platPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/IslandPlatform.fbx");
            if (platPrefab != null)
            {
                var hubPlat = (GameObject)PrefabUtility.InstantiatePrefab(platPrefab, hubGo.transform);
                hubPlat.name = "HubIslandPlatform";
                hubPlat.transform.localScale = new Vector3(2.55f, 2.55f, 1f); // FBX root: local Z is vertical
                ApplyNoosphereMaterials(hubPlat, true);

                var deckMesh = FindDeepChild(hubPlat.transform, "PlatformDeck");
                if (deckMesh != null)
                {
                    var mc = deckMesh.gameObject.AddComponent<MeshCollider>();
                    mc.convex = true;
                }
            }
            // Backup crisp flat collider matching plaza center
            AddFlatPlatformCollider(hubGo.transform, "HubFloorCollider", Vector3.zero, 68f, 1f, 68f);

            // Elevated Knowledge Core Sanctuary Terrace (y = 1.60). Kept well behind the RAS/IAS quiz
            // stations (they sit near z ~ 20, x ~ +-6.5) so the player can walk up to them at ground level.
            const float TerraceScale = NoosphereWorldLayout.TerraceScale;              // deck radius = 14.5 * scale ~ 10.9 m
            float terraceFrontZ = TerraceZ - 14.5f * TerraceScale * 0.98f;

            // Grand Central Staircase: 12 m run, 1.60 m rise, ending flush with the terrace front edge.
            // The FBX ascends toward -Z once imported (Blender +Y -> Unity -Z), so it is turned 180 deg
            // to ascend toward +Z like the ramp collider below.
            const float StairRun = 12.0f;
            const float StairRise = 1.60f;
            float stairCenterZ = terraceFrontZ + 0.2f - StairRun * 0.5f;
            var stairPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/GrandStaircase.fbx");
            if (stairPrefab != null)
            {
                var stairGo = (GameObject)PrefabUtility.InstantiatePrefab(stairPrefab, hubGo.transform);
                stairGo.name = "GrandStaircase";
                stairGo.transform.position = new Vector3(0f, 0f, stairCenterZ);
                ApplyNoosphereMaterials(stairGo);
            }
            // Smooth ramp collider over the staircase so robot climbs effortlessly.
            // Raised by half a step so feet stay within +-6 cm of the visible treads.
            var rampGo = new GameObject("StairRampCollider");
            rampGo.transform.SetParent(hubGo.transform);
            float slopeDeg = Mathf.Atan2(StairRise, StairRun) * Mathf.Rad2Deg;
            float rampLen = Mathf.Sqrt(StairRun * StairRun + StairRise * StairRise);
            rampGo.transform.position = new Vector3(0f, StairRise * 0.5f - 0.15f + 0.06f, stairCenterZ);
            rampGo.transform.rotation = Quaternion.Euler(-slopeDeg, 0f, 0f);
            var rampCol = rampGo.AddComponent<BoxCollider>();
            rampCol.size = new Vector3(9.0f, 0.30f, rampLen + 0.4f);

            // Balustrade side colliders
            for (int side = -1; side <= 1; side += 2)
            {
                var wallColGo = new GameObject(side < 0 ? "StairRailCol_L" : "StairRailCol_R");
                wallColGo.transform.SetParent(hubGo.transform);
                wallColGo.transform.position = new Vector3(side * 4.7f, 1.3f, stairCenterZ);
                wallColGo.transform.rotation = Quaternion.Euler(-slopeDeg, 0f, 0f);
                wallColGo.AddComponent<BoxCollider>().size = new Vector3(0.45f, 1.4f, rampLen);
            }

            if (platPrefab != null)
            {
                var terrace = (GameObject)PrefabUtility.InstantiatePrefab(platPrefab, hubGo.transform);
                terrace.name = "KnowledgeCoreTerrace";
                terrace.transform.position = new Vector3(0f, 1.60f, TerraceZ);
                terrace.transform.localScale = new Vector3(TerraceScale, TerraceScale, 0.8f);
                ApplyNoosphereMaterials(terrace, true);
                var deck = FindDeepChild(terrace.transform, "PlatformDeck");
                if (deck != null) deck.gameObject.AddComponent<MeshCollider>().convex = true;
            }
            // Inscribed square (side < R * sqrt2) so no invisible ledge sticks out past the round deck
            AddFlatPlatformCollider(hubGo.transform, "TerraceFloorCollider", new Vector3(0f, 1.60f, TerraceZ), 15f, 1f, 15f);

            // The Knowledge Core
            var coreGo = new GameObject("TheKnowledgeCore");
            coreGo.transform.SetParent(hubGo.transform);
            coreGo.transform.position = new Vector3(0f, 1.60f, CoreCenterZ);
            var controller = CoreControllerFromModel(coreGo);

            // Official IEEE ISIMG SB Logo + NOOSPHERE title displayed cleanly in front of the Knowledge Core lattice
            CreateWorldLogoSign(coreGo.transform, new Vector3(0f, 12.6f - CoreSphereDrop, -5.55f), new Vector2(4.8f, 1.45f), "CoreOfficialLogo", Quaternion.identity);
            CreateWorldText(coreGo.transform,
                "<b>NOOSPHERE</b>\n<size=62%>Explore • Learn • Connect</size>",
                new Vector3(0f, 10.1f - CoreSphereDrop, -5.55f),
                Quaternion.identity,
                7.2f,
                ColWhite,
                new Vector2(9.2f, 3.6f));

            // Core Interactive Terminal neatly on right side of upper terrace (leaving center staircase vista open)
            var termGo = InstantiateFbx("Assets/Models/QuizStation.fbx", hubGo.transform, "CoreTerminalStation",
                new Vector3(4.8f, 1.60f, TerraceZ - 7.4f), Quaternion.Euler(0f, -145f, 0f));
            if (termGo != null)
            {
                var station = termGo.AddComponent<DestinationStation>();
                station.stationId = "CORE_TERMINAL";
                station.kind = StationKind.CoreTerminal;
                station.displayTitle = "Knowledge Core Central Terminal";
                station.promptVerb = "Inspect Knowledge Core & IEEE ISIMG Info";
                station.beaconRenderer = FindChildRenderer(termGo.transform, "StationScreenGlow");
                CreateFocusPoints(termGo.transform, station, new Vector3(0f, 2.2f, 3.4f), new Vector3(0f, 1.5f, 0f));

                destMgr.bindings.Add(new DestinationManager.DestinationBinding
                {
                    id = "CORE_TERMINAL",
                    station = station,
                    fastTravelPoint = termGo.transform
                });
            }

            // Ambient cosmic motes around the Hub
            CreateAmbientParticles(hubGo.transform, new Vector3(0f, 7.5f, 8f), 26f, ColCyan);

            return controller;
        }

        private static KnowledgeCoreController CoreControllerFromModel(GameObject coreGo)
        {
            var ctrl = coreGo.AddComponent<KnowledgeCoreController>();
            var corePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/KnowledgeCore.fbx");
            if (corePrefab != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(corePrefab, coreGo.transform);
                inst.name = "KnowledgeCoreMesh";
                ApplyNoosphereMaterials(inst);

                ctrl.innerSphere = FindDeepChild(inst.transform, "CoreInnerSphere");
                ctrl.outerLattice = FindDeepChild(inst.transform, "CoreOuterLattice");
                ctrl.ringAlpha = FindDeepChild(inst.transform, "CoreRing_Alpha");
                ctrl.ringBeta = FindDeepChild(inst.transform, "CoreRing_Beta");
                ctrl.ringGamma = FindDeepChild(inst.transform, "CoreRing_Gamma");

                // Lower the whole globe assembly (world-space, all parts share the same pivot height)
                foreach (var part in new[] { ctrl.innerSphere, ctrl.outerLattice, ctrl.ringAlpha, ctrl.ringBeta, ctrl.ringGamma })
                    if (part != null) part.position += Vector3.down * CoreSphereDrop;

                if (ctrl.innerSphere != null)
                {
                    var r = ctrl.innerSphere.GetComponent<Renderer>();
                    if (r != null) r.sharedMaterial = _matCache["Mat_KnowledgeGlobe"];
                }
            }

            var lightGo = new GameObject("CorePointLight");
            lightGo.transform.SetParent(coreGo.transform);
            lightGo.transform.localPosition = new Vector3(0f, 10.6f - CoreSphereDrop, 0f);
            var pl = lightGo.AddComponent<Light>();
            pl.type = LightType.Point;
            pl.color = new Color(0.20f, 0.72f, 1.0f);
            pl.intensity = 10f;
            pl.range = 65f;
            ctrl.corePointLight = pl;

            var burstGo = new GameObject("FinaleBurstParticles");
            burstGo.transform.SetParent(coreGo.transform);
            burstGo.transform.localPosition = new Vector3(0f, 10.6f - CoreSphereDrop, 0f);
            var ps = burstGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 3.0f;
            main.startLifetime = 2.4f;
            main.startSpeed = 16f;
            main.startSize = 0.5f;
            main.startColor = ColCyan;
            var em = ps.emission;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 220) });
            em.rateOverTime = 0;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 3.0f;
            burstGo.GetComponent<ParticleSystemRenderer>().material = _matCache["Mat_CyanGlow"];
            ctrl.finaleBurstParticles = ps;

            // Pedestal collider around rotunda pillars (leaving front stairs approachable)
            var col = coreGo.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 3.0f, 0f);
            col.radius = 4.2f;
            col.height = 6f;

            return ctrl;
        }

        private static void BuildWelcomePavilion(Transform parent, DestinationManager destMgr)
        {
            var pavGo = new GameObject("WelcomePavilion_Zone");
            pavGo.transform.SetParent(parent);
            pavGo.transform.position = new Vector3(-14.5f, 0f, -11.5f);
            pavGo.transform.rotation = Quaternion.Euler(0f, 40f, 0f);

            var pavPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/WelcomePavilion.fbx");
            if (pavPrefab != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(pavPrefab, pavGo.transform);
                inst.name = "WelcomePavilionMesh";
                ApplyNoosphereMaterials(inst);
            }

            CreateWorldLogoSign(pavGo.transform, new Vector3(0f, 3.65f, -2.25f), new Vector2(4.0f, 1.25f), "PavilionOfficialLogo", Quaternion.identity);
            CreateWorldText(pavGo.transform,
                "IEEE ISIMG STUDENT BRANCH\nFounded: 23 December 2023\n4 Technical Chapters (CIS, CS, RAS, IAS)\n2 Affinity Groups (WIE, SIGHT)",
                new Vector3(0f, 1.55f, -2.25f),
                Quaternion.identity,
                2.7f,
                ColWhite,
                new Vector2(5.2f, 2.2f));

            var stGo = InstantiateFbx("Assets/Models/QuizStation.fbx", pavGo.transform, "PavilionHistoryStation",
                new Vector3(0f, 0.30f, -0.1f), Quaternion.Euler(0f, 180f, 0f));
            if (stGo != null)
            {
                var station = stGo.AddComponent<DestinationStation>();
                station.stationId = "ISIMG_SB";
                station.kind = StationKind.WelcomePavilionQuiz;
                station.displayTitle = "IEEE ISIMG SB Welcome Pavilion";
                station.promptVerb = "Discover History & Take SB Quiz";
                station.beaconRenderer = FindChildRenderer(stGo.transform, "StationScreenGlow");
                CreateFocusPoints(stGo.transform, station, new Vector3(0f, 2.2f, 3.2f), new Vector3(0f, 1.5f, -1.5f));

                var sp = new GameObject("PavilionFastTravel");
                sp.transform.SetParent(pavGo.transform);
                sp.transform.localPosition = new Vector3(0f, 0.35f, -4.5f);

                destMgr.bindings.Add(new DestinationManager.DestinationBinding
                {
                    id = "ISIMG_SB",
                    station = station,
                    fastTravelPoint = sp.transform
                });
            }
        }

        private static Dictionary<string, Vector3> BuildSixPortalsAndIslands(Transform parent, DestinationManager destMgr, KnowledgeCoreController coreCtrl)
        {
            var portalPositions = new Dictionary<string, Vector3>();
            var portalPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/CommunityPortal.fbx");
            var platPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/IslandPlatform.fbx");

            Vector3 arcOrigin = new Vector3(0f, 0f, -2.0f);
            float portalArcRadius = 24.5f;
            float islandRadius = 56.0f;

            foreach (var s in CommunitySpecs)
            {
                float rad = s.angleDeg * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad));
                Vector3 portalPos = arcOrigin + dir * portalArcRadius;
                portalPositions[s.id] = portalPos;

                // 1. PORTAL ON CENTRAL PLAZA RIM (clearly visible in main vista!)
                var portalRoot = new GameObject($"Portal_{s.id}");
                portalRoot.transform.SetParent(parent);
                portalRoot.transform.position = portalPos;
                // Face inward toward spawn/plaza center
                portalRoot.transform.rotation = Quaternion.LookRotation(-dir, Vector3.up);

                if (portalPrefab != null)
                {
                    var pInst = (GameObject)PrefabUtility.InstantiatePrefab(portalPrefab, portalRoot.transform);
                    pInst.name = $"{s.id}_PortalMesh";
                    ApplyNoosphereMaterials(pInst);
                    TintPortalInstance(pInst, s.color);
                }

                // Pillar colliders so player walks cleanly through the open arch
                for (int side = -1; side <= 1; side += 2)
                {
                    var pCol = new GameObject($"PillarCol_{(side < 0 ? "L" : "R")}");
                    pCol.transform.SetParent(portalRoot.transform);
                    pCol.transform.localPosition = new Vector3(side * 2.35f, 2.0f, 0f);
                    pCol.AddComponent<BoxCollider>().size = new Vector3(0.8f, 4.0f, 1.0f);
                }

                // Colored light pool on reflective floor in front of portal
                var pLightGo = new GameObject($"PortalLight_{s.id}");
                pLightGo.transform.SetParent(portalRoot.transform);
                pLightGo.transform.localPosition = new Vector3(0f, 1.9f, 3.2f);
                var pLight = pLightGo.AddComponent<Light>();
                pLight.type = LightType.Point;
                pLight.color = s.color;
                pLight.intensity = 18f;
                pLight.range = 19f;

                // Community Acronym + Full Name inside upper portal arch (high contrast white)
                CreateWorldText(portalRoot.transform,
                    $"<b>{s.shortTitle}</b>",
                    new Vector3(0f, 5.25f, 0.34f),
                    Quaternion.Euler(0f, 180f, 0f),
                    7.8f,
                    ColWhite,
                    new Vector2(3.8f, 1.1f));

                CreateWorldText(portalRoot.transform,
                    $"<b>{s.fullTitle}</b>",
                    new Vector3(0f, 4.12f, 0.34f),
                    Quaternion.Euler(0f, 180f, 0f),
                    2.85f,
                    ColWhite,
                    new Vector2(3.9f, 1.3f));

                // Community Emblem Sprite glowing inside portal gate
                var iconSprite = AssetDatabase.LoadAssetAtPath<Sprite>(s.iconPath);
                if (iconSprite != null)
                {
                    CreateWorldIconSign(portalRoot.transform, iconSprite, Color.Lerp(s.color, ColWhite, 0.72f), new Vector3(0f, 2.15f, 0.28f), new Vector2(2.35f, 2.35f), $"{s.id}_PortalIcon", Quaternion.Euler(0f, 180f, 0f));
                }

                // 2. LIGHT BRIDGE FROM PORTAL TO ISLAND
                Vector3 islandPos = arcOrigin + dir * islandRadius;
                BuildLightBridge(parent, arcOrigin, dir, portalArcRadius + 2.8f, islandRadius - 14.0f, s.color, $"Bridge_{s.id}");

                // 3. THEMED COMMUNITY ISLAND BEHIND PORTAL
                var destGo = new GameObject($"Destination_{s.id}");
                destGo.transform.SetParent(parent);
                destGo.transform.position = islandPos;
                destGo.transform.rotation = Quaternion.LookRotation(-dir, Vector3.up);

                if (platPrefab != null)
                {
                    var plat = (GameObject)PrefabUtility.InstantiatePrefab(platPrefab, destGo.transform);
                    plat.name = $"{s.id}_Platform";
                    ApplyNoosphereMaterials(plat, true);
                    var deck = FindDeepChild(plat.transform, "PlatformDeck");
                    if (deck != null) deck.gameObject.AddComponent<MeshCollider>().convex = true;
                }
                AddFlatPlatformCollider(destGo.transform, $"{s.id}_FloorCollider", Vector3.zero, 27f, 1f, 27f);

                var lmPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(s.landmarkFbx);
                if (lmPrefab != null)
                {
                    var lm = (GameObject)PrefabUtility.InstantiatePrefab(lmPrefab, destGo.transform);
                    lm.name = $"{s.id}_Landmark";
                    lm.transform.localPosition = new Vector3(0f, 0f, -3.5f);
                    ApplyNoosphereMaterials(lm);
                    AttachCommunityAnimations(s.id, lm.transform);
                }

                CreateWorldText(destGo.transform,
                    $"<b>{s.shortTitle}</b>\n{s.fullTitle}\n[{s.categoryTag}]",
                    new Vector3(0f, 7.0f, -3.5f),
                    Quaternion.Euler(0f, 180f, 0f),
                    4.0f,
                    s.color,
                    new Vector2(10f, 3.2f));

                // 4. INTERACTIVE QUIZ STATION RIGHT AT THE PORTAL DAIS (wrapped so FBX stays upright)
                var stGo = InstantiateFbx("Assets/Models/QuizStation.fbx", portalRoot.transform, $"{s.id}_QuizStation",
                    new Vector3(3.3f, 0f, 2.0f), Quaternion.Euler(0f, -20f, 0f));
                if (stGo != null)
                {
                    var station = stGo.AddComponent<DestinationStation>();
                    station.stationId = s.id;
                    station.kind = StationKind.CommunityQuiz;
                    station.displayTitle = $"{s.shortTitle} — {s.fullTitle.Replace("\n", " ")}";
                    station.promptVerb = "Start Community Quiz";
                    station.beaconRenderer = FindChildRenderer(stGo.transform, "StationScreenGlow");
                    station.beaconLight = pLight;

                    CreateFocusPoints(portalRoot.transform, station, new Vector3(0f, 2.8f, 6.2f), new Vector3(0f, 2.6f, 0f));

                    // Zone discovery trigger on island
                    var trig = destGo.AddComponent<SphereCollider>();
                    trig.isTrigger = true;
                    trig.radius = 12f;

                    var fastPt = new GameObject($"{s.id}_FastTravel");
                    fastPt.transform.SetParent(portalRoot.transform);
                    fastPt.transform.localPosition = new Vector3(0f, 0.3f, 5.2f);
                    fastPt.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

                    destMgr.bindings.Add(new DestinationManager.DestinationBinding
                    {
                        id = s.id,
                        station = station,
                        fastTravelPoint = fastPt.transform
                    });
                }

                // Energy Conduit from Portal top to Knowledge Core
                CreateConduitLink(parent, coreCtrl, s.id, portalPos + Vector3.up * 5.8f, new Vector3(0f, 12.2f - CoreSphereDrop, CoreCenterZ), s.color);
                CreateAmbientParticles(destGo.transform, new Vector3(0f, 4f, 0f), 10f, s.color);
            }

            return portalPositions;
        }

        private static void TintPortalInstance(GameObject portalObj, Color color)
        {
            foreach (var r in portalObj.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.gameObject.name;
                if (n.Contains("Glow") || n.Contains("GateRing"))
                {
                    var m = new Material(_matCache["Mat_CyanGlow"]);
                    m.SetColor("_BaseColor", color);
                    m.SetColor("_EmissionColor", color * 2.8f);
                    r.sharedMaterial = m;
                }
                else if (n.Contains("Curtain") || n.Contains("HeaderPlate"))
                {
                    var m = new Material(_matCache["Mat_PortalGlass"]);
                    Color darkBase = Color.Lerp(color, new Color(0.02f, 0.04f, 0.10f), n.Contains("HeaderPlate") ? 0.65f : 0.45f);
                    Color glassCol = new Color(darkBase.r, darkBase.g, darkBase.b, n.Contains("HeaderPlate") ? 0.80f : 0.46f);
                    m.SetColor("_BaseColor", glassCol);
                    m.SetColor("_EmissionColor", color * (n.Contains("HeaderPlate") ? 0.42f : 1.30f));
                    r.sharedMaterial = m;
                }
            }
        }

        private static void BuildArchitectureAndFoliage(Transform parent)
        {
            var envGo = new GameObject("ArchitectureAndFoliage");
            envGo.transform.SetParent(parent);

            var obsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/ObservatoryBuilding.fbx");
            var spirePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/SpireTower.fbx");
            var saucerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/HoverSaucer.fbx");
            var treePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/StylizedTree.fbx");
            var planterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/PlanterBed.fbx");
            var holoPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/HoloTable.fbx");

            // Futuristic background observatories & spires framing the skyline
            if (obsPrefab != null)
            {
                Vector3[] obsPos = { new Vector3(-36f, -3f, 26f), new Vector3(-28f, 1f, 44f), new Vector3(32f, -3f, 36f) };
                float[] obsScale = { 1.15f, 0.85f, 1.0f };
                for (int i = 0; i < obsPos.Length; i++)
                {
                    var o = (GameObject)PrefabUtility.InstantiatePrefab(obsPrefab, envGo.transform);
                    o.transform.position = obsPos[i];
                    o.transform.localScale = Vector3.one * obsScale[i];
                    ApplyNoosphereMaterials(o);
                }
            }

            if (spirePrefab != null)
            {
                Vector3[] spirePos = { new Vector3(26f, -4f, 46f), new Vector3(40f, -4f, 26f), new Vector3(-42f, -4f, 12f) };
                for (int i = 0; i < spirePos.Length; i++)
                {
                    var sp = (GameObject)PrefabUtility.InstantiatePrefab(spirePrefab, envGo.transform);
                    sp.transform.position = spirePos[i];
                    sp.transform.localScale = new Vector3(1f, 0.85f + i * 0.15f, 1f);
                    ApplyNoosphereMaterials(sp);
                }
            }

            if (saucerPrefab != null)
            {
                var saucer = (GameObject)PrefabUtility.InstantiatePrefab(saucerPrefab, envGo.transform);
                saucer.name = "SkyObservatorySaucer";
                saucer.transform.position = new Vector3(26f, 24f, 54f);
                saucer.transform.rotation = Quaternion.Euler(14f, -15f, -6f);
                ApplyNoosphereMaterials(saucer);
                // Check imported orientation: if SaucerOuterRing is taller in Y than Z, align horizontally
                var ring = FindDeepChild(saucer.transform, "SaucerOuterRing");
                if (ring != null)
                {
                    var rr = ring.GetComponent<Renderer>();
                    if (rr != null && rr.bounds.size.y > rr.bounds.size.z * 1.5f)
                    {
                        saucer.transform.rotation = Quaternion.Euler(-78f, -15f, -6f);
                    }
                }
                var anim = saucer.AddComponent<EnvironmentalAnimator>();
                anim.mode = MotionMode.HoverY;
                anim.speed = 0.6f;
                anim.amplitude = 0.7f;
            }

            // Lush Plaza Planter Beds & Trees (mirroring the reference foreground/midground greenery!)
            Vector3[] planterCoords =
            {
                new Vector3(-13.5f, 0f, -5.0f),
                new Vector3(13.5f, 0f, -9.5f),
                new Vector3(-21.5f, 0f, -1.5f),
                new Vector3(21.5f, 0f, -1.5f),
                new Vector3(-8.0f, 0f, 2.5f),
                new Vector3(8.0f, 0f, 2.5f)
            };

            for (int i = 0; i < planterCoords.Length; i++)
            {
                Vector3 pos = planterCoords[i];
                if (planterPrefab != null)
                {
                    var p = (GameObject)PrefabUtility.InstantiatePrefab(planterPrefab, envGo.transform);
                    p.name = $"PlazaPlanter_{i + 1}";
                    p.transform.position = pos;
                    p.transform.localScale = i < 2 ? new Vector3(1.15f, 1f, 0.85f) : new Vector3(0.75f, 0.9f, 0.75f);
                    ApplyNoosphereMaterials(p);
                    var pCol = p.AddComponent<CapsuleCollider>();
                    pCol.radius = 3.4f;
                    pCol.height = 1.2f;
                }

                // Stylized tree in larger planters (wrapped so FBX stays upright!)
                if (treePrefab != null && (i == 0 || i == 2 || i == 3))
                {
                    var t = InstantiateFbx("Assets/Models/StylizedTree.fbx", envGo.transform, $"PlazaTree_{i + 1}",
                        pos + new Vector3(0f, 0.45f, 0f), Quaternion.Euler(0f, i * 65f, 0f));
                    if (t != null)
                    {
                        t.transform.localScale = Vector3.one * (i == 0 ? 1.15f : 1.0f);
                        SetLayerRecursive(t, 2);
                    }
                }

                // Ornamental shrubs & glowing purple flowers
                for (int b = 0; b < 5; b++)
                {
                    float a = b * 1.25f;
                    var bush = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    bush.name = $"PlanterShrub_{i}_{b}";
                    bush.transform.SetParent(envGo.transform);
                    bush.transform.position = pos + new Vector3(Mathf.Cos(a) * 1.6f, 0.65f, Mathf.Sin(a) * 1.3f);
                    bush.transform.localScale = new Vector3(0.85f, 0.55f, 0.85f);
                    Object.DestroyImmediate(bush.GetComponent<Collider>());
                    bush.GetComponent<Renderer>().sharedMaterial = (b % 2 == 0) ? _matCache["Mat_Foliage"] : _matCache["Mat_FlowerViolet"];
                    bush.layer = 2;
                }
            }

            // Foreground-Right Holographic Mini-Globe Table (wrapped so FBX stays upright!)
            if (holoPrefab != null)
            {
                var holo = InstantiateFbx("Assets/Models/HoloTable.fbx", envGo.transform, "PlazaHoloGlobeTable",
                    new Vector3(11.8f, 0f, -10.5f), Quaternion.Euler(0f, -30f, 0f));
                if (holo != null)
                {
                    var globe = FindDeepChild(holo.transform, "HoloTableGlobe");
                    if (globe != null)
                    {
                        globe.GetComponent<Renderer>().sharedMaterial = _matCache["Mat_KnowledgeGlobe"];
                        globe.gameObject.AddComponent<EnvironmentalAnimator>().mode = MotionMode.RotateY;
                    }
                    var hCol = holo.AddComponent<CapsuleCollider>();
                    hCol.radius = 1.85f;
                    hCol.height = 2.4f;
                }
            }
        }

        private static void BuildCosmicSkyProps(Transform parent)
        {
            var skyGo = new GameObject("CosmicSkyProps");
            skyGo.transform.SetParent(parent);

            // Large cratered planet upper-left (matching reference sky!)
            var p1 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            p1.name = "SkyPlanet_Left";
            p1.transform.SetParent(skyGo.transform);
            p1.transform.position = new Vector3(-34f, 34f, 76f);
            p1.transform.localScale = Vector3.one * 14f;
            Object.DestroyImmediate(p1.GetComponent<Collider>());
            p1.GetComponent<Renderer>().sharedMaterial = _matCache["Mat_PlanetCrater"];
            p1.layer = 2;

            // Distant blue gas moon upper-right
            var p2 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            p2.name = "SkyPlanet_Right";
            p2.transform.SetParent(skyGo.transform);
            p2.transform.position = new Vector3(38f, 38f, 88f);
            p2.transform.localScale = Vector3.one * 8f;
            Object.DestroyImmediate(p2.GetComponent<Collider>());
            p2.GetComponent<Renderer>().sharedMaterial = _matCache["Mat_PlanetGas"];
            p2.layer = 2;

            // Starfield particle dome
            var starsGo = new GameObject("StarfieldDome");
            starsGo.transform.SetParent(skyGo.transform);
            starsGo.transform.position = new Vector3(0f, 15f, 10f);
            var ps = starsGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 9999f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.75f);
            main.maxParticles = 450;
            main.startColor = new Color(0.85f, 0.94f, 1f, 0.9f);
            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 450) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 120f;
            starsGo.GetComponent<ParticleSystemRenderer>().material = _matCache["Mat_CyanGlow"];
        }

        private static void AttachCommunityAnimations(string id, Transform lmRoot)
        {
            if (id == "CIS")
            {
                var core = FindDeepChild(lmRoot, "CIS_NeuralCore");
                if (core != null) core.gameObject.AddComponent<EnvironmentalAnimator>().mode = MotionMode.RotateY;
                for (int i = 1; i <= 6; i++)
                {
                    var node = FindDeepChild(lmRoot, $"CIS_Node_{i}");
                    if (node != null)
                    {
                        var anim = node.gameObject.AddComponent<EnvironmentalAnimator>();
                        anim.mode = MotionMode.HoverY;
                        anim.speed = 1.6f;
                        anim.amplitude = 0.35f;
                        anim.phaseOffset = i * 0.8f;
                    }
                }
            }
            else if (id == "RAS")
            {
                var arm = FindDeepChild(lmRoot, "RAS_LowerArm");
                if (arm != null)
                {
                    var anim = arm.gameObject.AddComponent<EnvironmentalAnimator>();
                    anim.mode = MotionMode.OscillateY;
                    anim.speed = 1.2f;
                    anim.amplitude = 28f;
                }
                var lidar = FindDeepChild(lmRoot, "RAS_RoverLidar");
                if (lidar != null)
                {
                    var anim = lidar.gameObject.AddComponent<EnvironmentalAnimator>();
                    anim.mode = MotionMode.RotateY;
                    anim.speed = 160f;
                }
            }
            else if (id == "IAS")
            {
                var crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
                crate.name = "IAS_MovingCrate";
                crate.transform.SetParent(lmRoot);
                crate.transform.localPosition = new Vector3(0f, 1.25f, 2.2f);
                crate.transform.localScale = new Vector3(0.65f, 0.55f, 0.65f);
                crate.GetComponent<Renderer>().sharedMaterial = _matCache["Mat_GoldGlow"];
                var anim = crate.AddComponent<EnvironmentalAnimator>();
                anim.mode = MotionMode.ConveyorSlideX;
                anim.speed = 1.6f;
                anim.amplitude = 3.2f;
            }
            else if (id == "WIE")
            {
                var anim = lmRoot.gameObject.AddComponent<EnvironmentalAnimator>();
                anim.mode = MotionMode.RotateY;
                anim.speed = 10f;
            }
            else if (id == "SIGHT")
            {
                var hub = FindDeepChild(lmRoot, "SIGHT_TurbineHub");
                if (hub != null)
                {
                    var anim = hub.gameObject.AddComponent<EnvironmentalAnimator>();
                    anim.mode = MotionMode.RotateZ;
                    anim.speed = 70f;
                }
            }
        }

        private static void BuildLightBridge(Transform parent, Vector3 origin, Vector3 dir, float startR, float endR, Color accent, string name)
        {
            float length = endR - startR;
            Vector3 mid = origin + dir * ((startR + endR) * 0.5f);
            var bridge = new GameObject(name);
            bridge.transform.SetParent(parent);
            bridge.transform.position = mid;
            bridge.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);

            var deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
            deck.name = "BridgeDeck";
            deck.transform.SetParent(bridge.transform);
            deck.transform.localPosition = new Vector3(0f, -0.15f, 0f);
            deck.transform.localScale = new Vector3(4.6f, 0.30f, length + 2.0f);
            deck.GetComponent<Renderer>().sharedMaterial = _matCache["Mat_MidnightSlate"];

            for (int side = -1; side <= 1; side += 2)
            {
                var rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rail.name = side < 0 ? "Rail_L" : "Rail_R";
                rail.transform.SetParent(bridge.transform);
                rail.transform.localPosition = new Vector3(side * 2.25f, 0.35f, 0f);
                rail.transform.localScale = new Vector3(0.14f, 0.65f, length + 1.5f);
                var rMat = new Material(_matCache["Mat_CyanGlow"]);
                rMat.SetColor("_BaseColor", accent);
                rMat.SetColor("_EmissionColor", accent * 2.2f);
                rail.GetComponent<Renderer>().sharedMaterial = rMat;
            }
        }

        private static void CreateConduitLink(Transform parent, KnowledgeCoreController coreCtrl, string id, Vector3 start, Vector3 end, Color accent)
        {
            var go = new GameObject($"Conduit_{id}");
            go.transform.SetParent(parent);

            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.SetPosition(0, start);
            lr.SetPosition(1, end);
            lr.useWorldSpace = true;
            lr.sharedMaterial = new Material(_matCache["Mat_CyanGlow"]);

            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = $"NodeOrb_{id}";
            orb.transform.SetParent(go.transform);
            orb.transform.position = Vector3.Lerp(end, start, 0.25f);
            orb.transform.localScale = Vector3.one * 0.75f;
            Object.DestroyImmediate(orb.GetComponent<Collider>());
            orb.GetComponent<Renderer>().sharedMaterial = new Material(_matCache["Mat_CyanGlow"]);

            var pulse = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            pulse.name = $"PulsePacket_{id}";
            pulse.transform.SetParent(go.transform);
            pulse.transform.localScale = Vector3.one * 0.55f;
            Object.DestroyImmediate(pulse.GetComponent<Collider>());
            pulse.GetComponent<Renderer>().sharedMaterial = _matCache["Mat_CyanGlow"];
            pulse.SetActive(false);

            coreCtrl.conduits.Add(new KnowledgeCoreController.ConduitLink
            {
                communityId = id,
                beamLine = lr,
                nodeOrbRenderer = orb.GetComponent<Renderer>(),
                pulsePacket = pulse.transform,
                activeColor = accent,
                isActive = false
            });
        }

        private static void CreateAmbientParticles(Transform parent, Vector3 localPos, float radius, Color color)
        {
            var go = new GameObject("AmbientMotes");
            go.transform.SetParent(parent);
            go.transform.localPosition = localPos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 4.5f;
            main.startSpeed = 0.45f;
            main.startSize = 0.16f;
            main.maxParticles = 45;
            main.startColor = new Color(color.r, color.g, color.b, 0.75f);
            var em = ps.emission;
            em.rateOverTime = 10f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius;
            go.GetComponent<ParticleSystemRenderer>().material = _matCache["Mat_CyanGlow"];
        }

        private static void CreateWorldLogoSign(Transform parent, Vector3 localPos, Vector2 size, string name, Quaternion? localRot = null)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Branding/OfficialLogo/sb logo.png");
            if (sprite == null) return;
            CreateWorldIconSign(parent, sprite, Color.white, localPos, size, name, localRot);
        }

        private static void CreateWorldIconSign(Transform parent, Sprite sprite, Color tint, Vector3 localPos, Vector2 size, string name, Quaternion? localRot = null)
        {
            var signGo = new GameObject(name);
            signGo.transform.SetParent(parent);
            signGo.transform.localPosition = localPos;
            signGo.transform.localRotation = localRot ?? Quaternion.identity;

            var canvas = signGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = signGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(512f, 512f * (size.y / size.x));
            rt.localScale = Vector3.one * (size.x / 512f);

            var imgGo = new GameObject("EmblemImage");
            imgGo.transform.SetParent(signGo.transform, false);
            var img = imgGo.AddComponent<Image>();
            img.sprite = sprite;
            img.color = tint;
            img.preserveAspect = true;
            StretchRect(imgGo.GetComponent<RectTransform>());
        }

        private static void CreateWorldText(Transform parent, string text, Vector3 localPos, Quaternion localRot, float fontSize, Color color, Vector2 rectSize)
        {
            var go = new GameObject("HoloSignText");
            go.transform.SetParent(parent);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;

            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = rectSize;
        }

        private static void AddFlatPlatformCollider(Transform parent, string name, Vector3 localPos, float sx, float sy, float sz)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.localPosition = localPos + new Vector3(0f, -sy * 0.5f, 0f);
            var bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(sx, sy, sz);
        }

        private static void CreateFocusPoints(Transform parent, DestinationStation station, Vector3 camOffset, Vector3 lookOffset)
        {
            var camPt = new GameObject("CameraFocusPoint");
            camPt.transform.SetParent(parent);
            camPt.transform.localPosition = camOffset;
            station.cameraFocusPoint = camPt.transform;

            var lookPt = new GameObject("LookAtPoint");
            lookPt.transform.SetParent(parent);
            lookPt.transform.localPosition = lookOffset;
            station.lookAtPoint = lookPt.transform;
        }

        private static PlayerController BuildPlayer(Vector3 spawnPos)
        {
            var playerGo = new GameObject("Player");
            playerGo.tag = "Player";
            playerGo.transform.position = spawnPos;

            var cc = playerGo.AddComponent<CharacterController>();
            cc.skinWidth = 0.02f;
            cc.height = 1.80f;
            cc.radius = 0.34f;
            cc.center = new Vector3(0f, 0.90f, 0f);
            cc.stepOffset = 0.45f;
            cc.slopeLimit = 50f;

            var avatarPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/ExplorerAvatar.fbx");
            if (avatarPrefab != null)
            {
                // Wrap in ExplorerAvatar container rotated 180 deg on Y so imported FBX axis conversion stays upright
                var avatarWrapper = new GameObject("ExplorerAvatar");
                avatarWrapper.transform.SetParent(playerGo.transform, false);
                avatarWrapper.transform.localPosition = new Vector3(0f, -cc.skinWidth, 0f);
                avatarWrapper.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

                var avatar = (GameObject)PrefabUtility.InstantiatePrefab(avatarPrefab, avatarWrapper.transform);
                avatar.name = "ExplorerAvatarMesh";
                ApplyNoosphereMaterials(avatar);
            }

            var pc = playerGo.AddComponent<PlayerController>();
            pc.ConfigureCharacterController();
            pc.CacheAvatarParts();
            return pc;
        }

        private static CameraManager BuildMainCamera()
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 450f;
            cam.fieldOfView = 58f;
            camGo.AddComponent<AudioListener>();
            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            return camGo.AddComponent<CameraManager>();
        }

        private static void AssignAudioClips(AudioManager am)
        {
            am.ambientClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/noosphere_ambient.wav");
            am.uiHoverClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/ui_hover.wav");
            am.uiClickClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/ui_click.wav");
            am.uiBackClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/ui_back.wav");
            am.correctClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/quiz_correct.wav");
            am.wrongClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/quiz_wrong.wav");
            am.nodeActivateClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/node_activate.wav");
            am.finaleClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/finale_fanfare.wav");
            am.footstepClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/footstep_tech.wav");
        }

        private static void AssignBadgeSprites(GameBootstrap bootstrap)
        {
            string[] paths =
            {
                "Assets/Textures/Badges/badge_cis.png",
                "Assets/Textures/Badges/badge_cs.png",
                "Assets/Textures/Badges/badge_ras.png",
                "Assets/Textures/Badges/badge_ias.png",
                "Assets/Textures/Badges/badge_wie.png",
                "Assets/Textures/Badges/badge_sight.png",
                "Assets/Textures/Badges/badge_noosphere.png"
            };
            bootstrap.badgeSprites.Clear();
            foreach (string p in paths)
            {
                bootstrap.badgeSprites.Add(AssetDatabase.LoadAssetAtPath<Sprite>(p));
            }
        }

        // ==================== CANVAS UI BUILDER (PROFESSIONAL HUD) ====================
        private static UIManager BuildCanvasUI(Dictionary<string, Vector3> portalPositions)
        {
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            var canvasGo = new GameObject("NoosphereCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var ui = canvasGo.AddComponent<UIManager>();
            Sprite officialLogo = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Branding/OfficialLogo/sb logo.png");
            Sprite portraitSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Textures/Generated/hud_robot_portrait.png");
            Sprite circleSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Textures/Generated/ui_circle.png");
            Sprite ringSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Textures/Generated/ui_ring.png");
            Sprite pillSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Textures/Generated/ui_pill.png");

            // 1. ATTRACT PANEL
            ui.attractPanel = CreatePanel(canvasGo.transform, "AttractPanel", new Color(0.02f, 0.05f, 0.13f, 0.78f));
            AddLogoImage(ui.attractPanel.transform, officialLogo, new Vector2(0, 260), new Vector2(560, 180));
            CreateTMP(ui.attractPanel.transform, "IEEE ISIMG NOOSPHERE", 68, FontStyles.Bold, ColWhite, new Vector2(0, 95), new Vector2(1300, 90));
            CreateTMP(ui.attractPanel.transform, "THE KNOWLEDGE QUEST", 34, FontStyles.Bold, ColCyan, new Vector2(0, 25), new Vector2(900, 50));
            ui.attractTaglineText = CreateTMP(ui.attractPanel.transform, "Explore. Discover. Connect. Innovate.", 28, FontStyles.Italic, new Color(0.82f, 0.90f, 1f), new Vector2(0, -45), new Vector2(900, 46));
            CreateTMP(ui.attractPanel.transform, "IEEE ISIMG Student Branch  •  Founded 23 December 2023  •  TSYP 14", 22, FontStyles.Normal, new Color(0.70f, 0.82f, 0.96f), new Vector2(0, -110), new Vector2(1100, 40));
            ui.attractPressStartText = CreateTMP(ui.attractPanel.transform, "PRESS ANY BUTTON OR CLICK TO BEGIN", 30, FontStyles.Bold, ColCyan, new Vector2(0, -240), new Vector2(1000, 56));

            // 2. OPENING / WELCOME PANEL
            ui.openingPanel = CreatePanel(canvasGo.transform, "OpeningPanel", ColPanelBg);
            AddLogoImage(ui.openingPanel.transform, officialLogo, new Vector2(0, 320), new Vector2(420, 130));
            ui.openingTitleText = CreateTMP(ui.openingPanel.transform, "Welcome to The Noosphere", 50, FontStyles.Bold, ColWhite, new Vector2(0, 180), new Vector2(1200, 70));
            ui.openingBodyText = CreateTMP(ui.openingPanel.transform, "Welcome text", 26, FontStyles.Normal, new Color(0.88f, 0.94f, 1f), new Vector2(0, 35), new Vector2(1150, 190));
            CreateTMP(ui.openingPanel.transform, "4 Technical Chapters: CIS, CS, RAS, IAS   •   2 Affinity Groups: WIE, SIGHT", 24, FontStyles.Bold, ColCyan, new Vector2(0, -100), new Vector2(1200, 44));
            ui.openingContinueButton = CreateButton(ui.openingPanel.transform, "Begin Exploration", new Vector2(-180, -210), new Vector2(310, 68), ColIEEEBlue);
            ui.openingFreeExploreButton = CreateButton(ui.openingPanel.transform, "Free Exploration Mode", new Vector2(180, -210), new Vector2(310, 68), ColCardBg);

            // 3. PROFESSIONAL HUD PANEL (Matching Reference Layout)
            ui.hudPanel = CreateTransparentContainer(canvasGo.transform, "HudPanel");

            // Top-Left: Robot Portrait + Level + Progress Bar + Score
            var topLeft = CreateGlassCard(ui.hudPanel.transform, "TopLeftPlayerCard", new Vector2(-700, 445), new Vector2(440, 108), pillSprite, new Color(0.05f, 0.12f, 0.28f, 0.88f));
            var portraitBg = new GameObject("RobotPortrait");
            portraitBg.transform.SetParent(topLeft.transform, false);
            var pImg = portraitBg.AddComponent<Image>();
            pImg.sprite = portraitSprite ?? circleSprite;
            pImg.preserveAspect = true;
            var prt = portraitBg.GetComponent<RectTransform>();
            prt.anchoredPosition = new Vector2(-162, 0);
            prt.sizeDelta = new Vector2(88, 88);

            ui.hudLevelText = CreateTMP(topLeft.transform, "Level 1", 26, FontStyles.Bold, ColWhite, new Vector2(-20, 26), new Vector2(210, 34), TextAlignmentOptions.Left);
            ui.hudScoreText = CreateTMP(topLeft.transform, "0 PTS", 22, FontStyles.Bold, ColCyan, new Vector2(130, 26), new Vector2(140, 32), TextAlignmentOptions.Right);

            var barBg = CreateCard(topLeft.transform, "ProgressBarBg", new Vector2(46, -4), new Vector2(290, 16), new Color(0.04f, 0.08f, 0.18f, 0.95f));
            var barFillGo = new GameObject("Fill");
            barFillGo.transform.SetParent(barBg.transform, false);
            var fillImg = barFillGo.AddComponent<Image>();
            fillImg.color = ColCyan;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillAmount = 0f;
            StretchRect(barFillGo.GetComponent<RectTransform>());
            ui.hudProgressFill = fillImg;

            ui.hudProgressText = CreateTMP(topLeft.transform, "0 / 6 Communities", 18, FontStyles.Normal, new Color(0.82f, 0.92f, 1f), new Vector2(46, -28), new Vector2(290, 26), TextAlignmentOptions.Right);

            // Top-Right: Official IEEE ISIMG SB Logo (already contains branch name) + Verified Founding Date
            var topRight = CreateGlassCard(ui.hudPanel.transform, "TopRightBranchCard", new Vector2(685, 445), new Vector2(465, 96), pillSprite, new Color(0.05f, 0.12f, 0.28f, 0.88f));
            AddLogoImage(topRight.transform, officialLogo, new Vector2(-108, 0), new Vector2(200, 62));
            var divider = CreateCard(topRight.transform, "Divider", new Vector2(6, 0), new Vector2(2, 54), new Color(0.25f, 0.85f, 1f, 0.55f));
            _ = divider;
            CreateTMP(topRight.transform, "Established:\n<color=#FFFFFF>Dec. 23, 2023</color>", 18, FontStyles.Bold, ColCyan, new Vector2(120, 0), new Vector2(195, 58), TextAlignmentOptions.Left);

            // Bottom-Left: Controls Guide + Circular Radar Minimap
            var controlsCard = CreateGlassCard(ui.hudPanel.transform, "ControlsGuideCard", new Vector2(-775, -210), new Vector2(290, 200), pillSprite, new Color(0.04f, 0.10f, 0.22f, 0.86f));
            CreateTMP(controlsCard.transform, "Controls Guide", 21, FontStyles.Bold, ColCyan, new Vector2(0, 72), new Vector2(246, 30), TextAlignmentOptions.Left);
            ui.hudControlsGuideText = CreateTMP(controlsCard.transform, "WASD   : Move\nMouse  : Look\nE          : Interact\nTab      : Map\nEsc      : Pause", 19, FontStyles.Normal, new Color(0.90f, 0.95f, 1f), new Vector2(0, -14), new Vector2(246, 136), TextAlignmentOptions.Left);

            // Circular Radar Minimap bottom-left
            var radarRoot = new GameObject("MinimapRadar");
            radarRoot.transform.SetParent(ui.hudPanel.transform, false);
            var radarRt = radarRoot.AddComponent<RectTransform>();
            radarRt.anchoredPosition = new Vector2(-815, -425);
            radarRt.sizeDelta = new Vector2(180, 180);

            var rBg = radarRoot.AddComponent<Image>();
            rBg.sprite = circleSprite;
            rBg.color = new Color(0.03f, 0.08f, 0.20f, 0.88f);

            var rOuterRing = new GameObject("OuterRing");
            rOuterRing.transform.SetParent(radarRoot.transform, false);
            var rRingImg = rOuterRing.AddComponent<Image>();
            rRingImg.sprite = ringSprite;
            rRingImg.color = new Color(0.15f, 0.85f, 1f, 0.85f);
            StretchRect(rOuterRing.GetComponent<RectTransform>());

            var rInnerRing = new GameObject("InnerRing");
            rInnerRing.transform.SetParent(radarRoot.transform, false);
            var rInnerImg = rInnerRing.AddComponent<Image>();
            rInnerImg.sprite = ringSprite;
            rInnerImg.color = new Color(0.25f, 0.65f, 0.95f, 0.40f);
            rInnerRing.GetComponent<RectTransform>().sizeDelta = new Vector2(96, 96);

            CreateTMP(radarRoot.transform, "N", 16, FontStyles.Bold, ColCyan, new Vector2(0, 74), new Vector2(28, 22));

            var playerArrow = new GameObject("PlayerArrow");
            playerArrow.transform.SetParent(radarRoot.transform, false);
            var pArrImg = playerArrow.AddComponent<Image>();
            pArrImg.sprite = circleSprite;
            pArrImg.color = ColWhite;
            playerArrow.GetComponent<RectTransform>().sizeDelta = new Vector2(14, 14);

            var minimap = radarRoot.AddComponent<MinimapRadar>();
            minimap.playerArrowRect = playerArrow.GetComponent<RectTransform>();
            minimap.radarRadiusPixels = 72f;
            minimap.radarRangeMeters = 45f;

            foreach (var s in CommunitySpecs)
            {
                if (!portalPositions.TryGetValue(s.id, out Vector3 wPos)) continue;
                var blipGo = new GameObject($"Blip_{s.id}");
                blipGo.transform.SetParent(radarRoot.transform, false);
                var bImg = blipGo.AddComponent<Image>();
                bImg.sprite = circleSprite;
                bImg.color = s.color;
                var bRt = blipGo.GetComponent<RectTransform>();
                bRt.sizeDelta = new Vector2(14, 14);
                minimap.blips.Add(new MinimapRadar.RadarBlip
                {
                    id = s.id,
                    blipRect = bRt,
                    blipImage = bImg,
                    worldPosition = wPos,
                    baseColor = s.color
                });
            }
            ui.minimapRadar = minimap;

            // Bottom-Center: Official Welcome / Status Banner
            var statusBanner = CreateGlassCard(ui.hudPanel.transform, "StatusBanner", new Vector2(0, -458), new Vector2(740, 88), pillSprite, new Color(0.04f, 0.11f, 0.25f, 0.90f));
            AddLogoImage(statusBanner.transform, officialLogo, new Vector2(-248, 0), new Vector2(170, 54));
            ui.statusBannerTitleText = CreateTMP(statusBanner.transform, "Welcome to IEEE ISIMG <color=#FFB81C>NOOSPHERE</color>!", 21, FontStyles.Bold, ColWhite, new Vector2(88, 14), new Vector2(490, 32), TextAlignmentOptions.Left);
            ui.statusBannerSubtitleText = CreateTMP(statusBanner.transform, "Explore the 6 chapters & affinity groups and test your knowledge!", 16, FontStyles.Normal, new Color(0.82f, 0.92f, 1f), new Vector2(88, -14), new Vector2(490, 26), TextAlignmentOptions.Left);

            // Bottom-Right: Clean Keycap Interact Prompt
            ui.interactPromptRoot = CreateGlassCard(ui.hudPanel.transform, "InteractPrompt", new Vector2(710, -458), new Vector2(380, 76), pillSprite, new Color(0.04f, 0.14f, 0.30f, 0.94f));
            var keyCircle = new GameObject("KeyBadge");
            keyCircle.transform.SetParent(ui.interactPromptRoot.transform, false);
            var kcImg = keyCircle.AddComponent<Image>();
            kcImg.sprite = circleSprite;
            kcImg.color = new Color(0.10f, 0.80f, 0.45f, 1f);
            var kcRt = keyCircle.GetComponent<RectTransform>();
            kcRt.anchoredPosition = new Vector2(-145, 0);
            kcRt.sizeDelta = new Vector2(44, 44);
            ui.interactPromptKeyText = CreateTMP(keyCircle.transform, "E", 22, FontStyles.Bold, ColWhite, Vector2.zero, new Vector2(40, 40));
            ui.interactPromptText = CreateTMP(ui.interactPromptRoot.transform, "Press [E] to Interact", 20, FontStyles.Bold, ColWhite, new Vector2(28, 0), new Vector2(270, 58), TextAlignmentOptions.Left);
            ui.interactPromptRoot.SetActive(false);

            // Dynamic Toast Banner (positioned cleanly above bottom status banner so it never hides the Knowledge Core!)
            ui.toastRoot = CreateGlassCard(ui.hudPanel.transform, "ToastBanner", new Vector2(0, -356), new Vector2(700, 56), pillSprite, new Color(0.04f, 0.24f, 0.46f, 0.95f));
            ui.toastText = CreateTMP(ui.toastRoot.transform, "", 22, FontStyles.Bold, ColWhite, Vector2.zero, new Vector2(650, 44));
            ui.toastRoot.SetActive(false);

            // 4. QUIZ & COMMUNITY STATION PANEL
            ui.quizPanel = CreatePanel(canvasGo.transform, "QuizPanel", new Color(0.02f, 0.05f, 0.14f, 0.88f));
            var qCard = CreateCard(ui.quizPanel.transform, "QuizCard", Vector2.zero, new Vector2(1180, 760), ColPanelBg);
            ui.quizCategoryBadgeText = CreateTMP(qCard.transform, "TECHNICAL CHAPTER", 20, FontStyles.Bold, ColCyan, new Vector2(0, 325), new Vector2(600, 36));
            ui.quizCommunityTitleText = CreateTMP(qCard.transform, "Community Title", 36, FontStyles.Bold, ColWhite, new Vector2(0, 275), new Vector2(1080, 56));

            ui.quizIntroSubpanel = CreateTransparentContainer(qCard.transform, "QuizIntroSubpanel");
            ui.quizIntroSummaryText = CreateTMP(ui.quizIntroSubpanel.transform, "Summary", 28, FontStyles.Normal, new Color(0.88f, 0.94f, 1f), new Vector2(0, 40), new Vector2(960, 240));
            ui.quizStartChallengeButton = CreateButton(ui.quizIntroSubpanel.transform, "Start Challenge", new Vector2(-180, -210), new Vector2(300, 68), ColIEEEBlue);
            ui.quizLeaveButton = CreateButton(ui.quizIntroSubpanel.transform, "Return to World", new Vector2(180, -210), new Vector2(300, 68), ColCardBg);

            ui.quizQuestionSubpanel = CreateTransparentContainer(qCard.transform, "QuizQuestionSubpanel");
            ui.quizCounterText = CreateTMP(ui.quizQuestionSubpanel.transform, "Question 1 of 3", 22, FontStyles.Bold, new Color(0.7f, 0.85f, 1f), new Vector2(0, 215), new Vector2(500, 36));
            ui.quizQuestionText = CreateTMP(ui.quizQuestionSubpanel.transform, "Question text", 28, FontStyles.Bold, ColWhite, new Vector2(0, 138), new Vector2(1040, 105));

            ui.quizOptionButtons = new Button[4];
            ui.quizOptionLabels = new TMP_Text[4];
            for (int i = 0; i < 4; i++)
            {
                var btn = CreateButton(ui.quizQuestionSubpanel.transform, $"Option {i + 1}", new Vector2(0, 25 - i * 74), new Vector2(980, 60), ColCardBg);
                ui.quizOptionButtons[i] = btn;
                ui.quizOptionLabels[i] = btn.GetComponentInChildren<TMP_Text>();
                ui.quizOptionLabels[i].fontSize = 21;
                ui.quizOptionLabels[i].alignment = TextAlignmentOptions.Left;
                var lrt = ui.quizOptionLabels[i].GetComponent<RectTransform>();
                lrt.offsetMin = new Vector2(24, 4);
                lrt.offsetMax = new Vector2(-24, -4);
            }

            ui.quizHintButton = CreateButton(ui.quizQuestionSubpanel.transform, "Show Hint", new Vector2(-380, -285), new Vector2(210, 52), ColCardBg);
            ui.quizHintBox = CreateCard(ui.quizQuestionSubpanel.transform, "HintBox", new Vector2(120, -285), new Vector2(740, 56), new Color(0.08f, 0.20f, 0.38f, 0.96f));
            ui.quizHintText = CreateTMP(ui.quizHintBox.transform, "", 20, FontStyles.Italic, ColCyan, Vector2.zero, new Vector2(700, 48));

            ui.quizFeedbackBox = CreateCard(ui.quizQuestionSubpanel.transform, "FeedbackBox", new Vector2(0, -140), new Vector2(1000, 270), new Color(0.03f, 0.08f, 0.20f, 0.98f));
            ui.quizFeedbackTitleText = CreateTMP(ui.quizFeedbackBox.transform, "Feedback", 30, FontStyles.Bold, ColCyan, new Vector2(0, 86), new Vector2(900, 46));
            ui.quizFeedbackBodyText = CreateTMP(ui.quizFeedbackBox.transform, "Explanation", 23, FontStyles.Normal, ColWhite, new Vector2(0, 6), new Vector2(920, 110));
            ui.quizContinueButton = CreateButton(ui.quizFeedbackBox.transform, "Continue", new Vector2(0, -86), new Vector2(280, 56), ColIEEEBlue);
            ui.quizContinueButtonLabel = ui.quizContinueButton.GetComponentInChildren<TMP_Text>();

            // 5. WORLD MAP PANEL
            ui.mapPanel = CreatePanel(canvasGo.transform, "MapPanel", ColPanelBg);
            AddLogoImage(ui.mapPanel.transform, officialLogo, new Vector2(-660, 430), new Vector2(280, 88));
            ui.mapTitleText = CreateTMP(ui.mapPanel.transform, "NOOSPHERE WORLD MAP", 44, FontStyles.Bold, ColWhite, new Vector2(0, 420), new Vector2(900, 64));

            for (int i = 0; i < 6; i++)
            {
                var btn = CreateButton(ui.mapPanel.transform, $"Community {i + 1}", new Vector2(-360, 220 - i * 94), new Vector2(620, 78), ColCardBg);
                var lbl = btn.GetComponentInChildren<TMP_Text>();
                lbl.fontSize = 20;
                ui.mapCommunityButtons.Add(btn);
                ui.mapCommunityLabels.Add(lbl);
            }
            var detailCard = CreateCard(ui.mapPanel.transform, "MapDetailCard", new Vector2(360, 0), new Vector2(680, 520), ColCardBg);
            ui.mapSelectedDetailText = CreateTMP(detailCard.transform, "", 25, FontStyles.Normal, ColWhite, new Vector2(0, 50), new Vector2(620, 340));
            ui.mapFastTravelButton = CreateButton(detailCard.transform, "Fast Travel", new Vector2(0, -185), new Vector2(300, 64), ColIEEEBlue);
            ui.mapCloseButton = CreateButton(ui.mapPanel.transform, "Close Map", new Vector2(0, -420), new Vector2(280, 60), ColCardBg);

            // 6. PAUSE PANEL
            ui.pausePanel = CreatePanel(canvasGo.transform, "PausePanel", ColPanelBg);
            CreateTMP(ui.pausePanel.transform, "PAUSED", 52, FontStyles.Bold, ColWhite, new Vector2(0, 300), new Vector2(600, 70));
            ui.pauseResumeButton = CreateButton(ui.pausePanel.transform, "Resume Exploration", new Vector2(0, 170), new Vector2(420, 64), ColIEEEBlue);
            ui.pauseMapButton = CreateButton(ui.pausePanel.transform, "World Map", new Vector2(0, 90), new Vector2(420, 64), ColCardBg);
            ui.pauseBadgesButton = CreateButton(ui.pausePanel.transform, "Achievement Badges", new Vector2(0, 10), new Vector2(420, 64), ColCardBg);
            ui.pauseSettingsButton = CreateButton(ui.pausePanel.transform, "Settings", new Vector2(0, -70), new Vector2(420, 64), ColCardBg);
            ui.pauseFinishTourButton = CreateButton(ui.pausePanel.transform, "View Results & Summary", new Vector2(0, -150), new Vector2(420, 64), ColCardBg);
            ui.pauseRestartButton = CreateButton(ui.pausePanel.transform, "Restart Visitor Session", new Vector2(0, -230), new Vector2(420, 64), new Color(0.45f, 0.14f, 0.22f));

            // 7. SETTINGS PANEL
            ui.settingsPanel = CreatePanel(canvasGo.transform, "SettingsPanel", ColPanelBg);
            CreateTMP(ui.settingsPanel.transform, "SETTINGS", 48, FontStyles.Bold, ColWhite, new Vector2(0, 330), new Vector2(600, 64));
            CreateTMP(ui.settingsPanel.transform, "Graphics Quality", 24, FontStyles.Bold, ColCyan, new Vector2(-240, 200), new Vector2(320, 44));
            ui.settingsQualityDropdown = CreateDropdown(ui.settingsPanel.transform, new Vector2(180, 200), new Vector2(360, 52), new List<string> { "Low (Performance)", "Medium (Balanced)", "High (Exhibition)" });
            ui.settingsMasterSlider = CreateLabeledSlider(ui.settingsPanel.transform, "Master Volume", 110);
            ui.settingsSfxSlider = CreateLabeledSlider(ui.settingsPanel.transform, "Effects Volume", 30);
            ui.settingsMusicSlider = CreateLabeledSlider(ui.settingsPanel.transform, "Ambient Volume", -50);
            ui.settingsCameraToggleButton = CreateButton(ui.settingsPanel.transform, "Third-Person (Press to Switch)", new Vector2(0, -150), new Vector2(480, 60), ColCardBg);
            ui.settingsCameraModeLabel = ui.settingsCameraToggleButton.GetComponentInChildren<TMP_Text>();
            ui.settingsBackButton = CreateButton(ui.settingsPanel.transform, "Back", new Vector2(0, -260), new Vector2(280, 60), ColIEEEBlue);

            // 8. BADGES PANEL
            ui.badgesPanel = CreatePanel(canvasGo.transform, "BadgesPanel", ColPanelBg);
            CreateTMP(ui.badgesPanel.transform, "VISITOR ACHIEVEMENT BADGES", 44, FontStyles.Bold, ColWhite, new Vector2(0, 410), new Vector2(1000, 64));
            ui.badgesDisclaimerText = CreateTMP(ui.badgesPanel.transform, "Game achievements only", 20, FontStyles.Italic, ColCyan, new Vector2(0, 350), new Vector2(1100, 40));
            for (int i = 0; i < 7; i++)
            {
                int col = i % 4;
                int row = i / 4;
                float x = (row == 0) ? (-495 + col * 330) : (-330 + col * 330);
                float y = row == 0 ? 140 : -140;
                var card = CreateCard(ui.badgesPanel.transform, $"BadgeCard_{i}", new Vector2(x, y), new Vector2(290, 240), ColCardBg);
                var iconGo = new GameObject("Icon");
                iconGo.transform.SetParent(card.transform, false);
                var iconImg = iconGo.AddComponent<Image>();
                iconImg.preserveAspect = true;
                var irt = iconGo.GetComponent<RectTransform>();
                irt.anchoredPosition = new Vector2(0, 35);
                irt.sizeDelta = new Vector2(120, 120);

                var bTitle = CreateTMP(card.transform, "Badge", 22, FontStyles.Bold, ColWhite, new Vector2(0, -55), new Vector2(270, 36));
                var bStatus = CreateTMP(card.transform, "LOCKED", 18, FontStyles.Bold, ColCyan, new Vector2(0, -90), new Vector2(260, 30));

                ui.badgeIconImages.Add(iconImg);
                ui.badgeTitleTexts.Add(bTitle);
                ui.badgeStatusTexts.Add(bStatus);
            }
            ui.badgesBackButton = CreateButton(ui.badgesPanel.transform, "Back", new Vector2(0, -390), new Vector2(280, 60), ColIEEEBlue);

            // 9. FINALE PANEL
            ui.finalePanel = CreatePanel(canvasGo.transform, "FinalePanel", new Color(0.02f, 0.06f, 0.16f, 0.45f));
            ui.finaleTitleText = CreateTMP(ui.finalePanel.transform, "THE KNOWLEDGE CORE IS AWAKENED", 54, FontStyles.Bold, ColCyan, new Vector2(0, 280), new Vector2(1400, 80));
            ui.finaleSubtitleText = CreateTMP(ui.finalePanel.transform, "Different disciplines. One connected community. One shared future.", 32, FontStyles.Italic, ColWhite, new Vector2(0, 200), new Vector2(1300, 56));

            // 10. RESULTS PANEL
            ui.resultsPanel = CreatePanel(canvasGo.transform, "ResultsPanel", ColPanelBg);
            AddLogoImage(ui.resultsPanel.transform, officialLogo, new Vector2(0, 340), new Vector2(440, 140));
            CreateTMP(ui.resultsPanel.transform, "NOOSPHERE QUEST SUMMARY", 48, FontStyles.Bold, ColWhite, new Vector2(0, 200), new Vector2(1100, 64));
            ui.resultsScoreText = CreateTMP(ui.resultsPanel.transform, "FINAL SCORE", 34, FontStyles.Bold, ColCyan, new Vector2(0, 85), new Vector2(1000, 96));
            ui.resultsProgressText = CreateTMP(ui.resultsPanel.transform, "PROGRESS", 28, FontStyles.Normal, ColWhite, new Vector2(0, -25), new Vector2(1000, 96));
            ui.resultsInviteText = CreateTMP(ui.resultsPanel.transform, "Visit IEEE ISIMG SB!", 24, FontStyles.Italic, new Color(0.84f, 0.92f, 1f), new Vector2(0, -145), new Vector2(1100, 90));
            ui.resultsKeepExploringButton = CreateButton(ui.resultsPanel.transform, "Keep Exploring", new Vector2(-185, -270), new Vector2(310, 66), ColCardBg);
            ui.resultsNewVisitorButton = CreateButton(ui.resultsPanel.transform, "New Visitor Session", new Vector2(185, -270), new Vector2(310, 66), ColIEEEBlue);

            // Start with only AttractPanel active (GameBootstrap enforces state on startup too)
            ui.openingPanel.SetActive(false);
            ui.hudPanel.SetActive(false);
            ui.quizPanel.SetActive(false);
            ui.mapPanel.SetActive(false);
            ui.pausePanel.SetActive(false);
            ui.settingsPanel.SetActive(false);
            ui.badgesPanel.SetActive(false);
            ui.finalePanel.SetActive(false);
            ui.resultsPanel.SetActive(false);

            return ui;
        }

        // ==================== UI PRIMITIVE HELPERS ====================
        private static GameObject CreatePanel(Transform parent, string name, Color bg)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = bg;
            StretchRect(go.GetComponent<RectTransform>());
            return go;
        }

        private static GameObject CreateTransparentContainer(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            StretchRect(go.AddComponent<RectTransform>());
            return go;
        }

        private static GameObject CreateCard(Transform parent, string name, Vector2 pos, Vector2 size, Color? color = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color ?? ColCardBg;
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return go;
        }

        private static GameObject CreateGlassCard(Transform parent, string name, Vector2 pos, Vector2 size, Sprite sprite, Color tint)
        {
            var go = CreateCard(parent, name, pos, size, tint);
            if (sprite != null)
            {
                var img = go.GetComponent<Image>();
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
            }
            return go;
        }

        private static void AddLogoImage(Transform parent, Sprite sprite, Vector2 pos, Vector2 size)
        {
            var go = new GameObject("OfficialLogo");
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static TMP_Text CreateTMP(Transform parent, string text, float size, FontStyles style, Color color, Vector2 pos, Vector2 boxSize, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = boxSize;
            return tmp;
        }

        private static Button CreateButton(Transform parent, string label, Vector2 pos, Vector2 size, Color normalColor)
        {
            var go = new GameObject($"Btn_{label}");
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = Color.white;
            var btn = go.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = normalColor;
            colors.highlightedColor = Color.Lerp(normalColor, ColCyan, 0.35f);
            colors.selectedColor = Color.Lerp(normalColor, ColCyan, 0.55f);
            colors.pressedColor = ColCyan;
            colors.colorMultiplier = 1f;
            btn.colors = colors;

            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var txt = CreateTMP(go.transform, label, 24, FontStyles.Bold, ColWhite, Vector2.zero, size - new Vector2(16, 8));
            StretchRect(txt.GetComponent<RectTransform>());
            return btn;
        }

        private static Slider CreateLabeledSlider(Transform parent, string label, float yPos)
        {
            CreateTMP(parent, label, 24, FontStyles.Bold, ColCyan, new Vector2(-240, yPos), new Vector2(320, 44));

            var root = new GameObject($"Slider_{label}");
            root.transform.SetParent(parent, false);
            var rt = root.AddComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(180, yPos);
            rt.sizeDelta = new Vector2(360, 28);

            var bg = new GameObject("Background");
            bg.transform.SetParent(root.transform, false);
            bg.AddComponent<Image>().color = new Color(0.12f, 0.22f, 0.42f);
            StretchRect(bg.GetComponent<RectTransform>());

            var fillArea = CreateTransparentContainer(root.transform, "Fill Area");
            var fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            fill.AddComponent<Image>().color = ColCyan;
            StretchRect(fill.GetComponent<RectTransform>());

            var handleArea = CreateTransparentContainer(root.transform, "Handle Slide Area");
            var handle = new GameObject("Handle");
            handle.transform.SetParent(handleArea.transform, false);
            handle.AddComponent<Image>().color = ColWhite;
            handle.GetComponent<RectTransform>().sizeDelta = new Vector2(24, 34);

            var slider = root.AddComponent<Slider>();
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handle.GetComponent<RectTransform>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.8f;
            return slider;
        }

        private static TMP_Dropdown CreateDropdown(Transform parent, Vector2 pos, Vector2 size, List<string> options)
        {
            var go = new GameObject("Dropdown_Quality");
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = ColCardBg;
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var dd = go.AddComponent<TMP_Dropdown>();
            var label = CreateTMP(go.transform, options[0], 22, FontStyles.Bold, ColWhite, Vector2.zero, size - new Vector2(24, 8));
            dd.captionText = label;

            var template = CreateCard(go.transform, "Template", new Vector2(0, -110), new Vector2(size.x, 150), ColPanelBg);
            var sr = template.AddComponent<ScrollRect>();
            var viewport = CreateTransparentContainer(template.transform, "Viewport");
            viewport.AddComponent<RectMask2D>();
            var content = CreateTransparentContainer(viewport.transform, "Content");
            var vlg = content.AddComponent<VerticalLayoutGroup>();
            vlg.childControlWidth = true;
            vlg.childForceExpandWidth = true;
            vlg.childControlHeight = false;
            var contentRt = content.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0, 1);
            contentRt.anchorMax = new Vector2(1, 1);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.sizeDelta = new Vector2(0, 140);

            var item = new GameObject("Item");
            item.transform.SetParent(content.transform, false);
            var itemImg = item.AddComponent<Image>();
            itemImg.color = ColCardBg;
            var itemToggle = item.AddComponent<Toggle>();
            itemToggle.targetGraphic = itemImg;
            item.GetComponent<RectTransform>().sizeDelta = new Vector2(size.x, 42);
            var itemText = CreateTMP(item.transform, "Option", 20, FontStyles.Normal, ColWhite, Vector2.zero, new Vector2(size.x - 20, 38));

            sr.content = contentRt;
            sr.viewport = viewport.GetComponent<RectTransform>();
            dd.template = template.GetComponent<RectTransform>();
            dd.itemText = itemText;
            template.SetActive(false);

            dd.ClearOptions();
            dd.AddOptions(options);
            return dd;
        }

        private static void StretchRect(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform t in go.transform)
                SetLayerRecursive(t.gameObject, layer);
        }

        private static GameObject InstantiateFbx(string assetPath, Transform parent, string name, Vector3 localPos, Quaternion localRot)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null) return null;
            var wrapper = new GameObject(name);
            wrapper.transform.SetParent(parent, false);
            wrapper.transform.localPosition = localPos;
            wrapper.transform.localRotation = localRot;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, wrapper.transform);
            inst.name = $"{name}_Mesh";
            ApplyNoosphereMaterials(inst);
            return wrapper;
        }

        private static Transform FindDeepChild(Transform parent, string name)
        {
            foreach (Transform t in parent.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        private static Renderer FindChildRenderer(Transform parent, string name)
        {
            var t = FindDeepChild(parent, name);
            return t != null ? t.GetComponent<Renderer>() : null;
        }
    }
}
