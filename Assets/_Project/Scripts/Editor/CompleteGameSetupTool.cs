using System;
using System.Collections.Generic;
using System.IO;
using NextSpeed.AI;
using NextSpeed.Airborne;
using NextSpeed.Audio;
using NextSpeed.CameraSystem;
using NextSpeed.Core;
using NextSpeed.Drift;
using NextSpeed.Garage;
using NextSpeed.Input;
using NextSpeed.Nitro;
using NextSpeed.Progression;
using NextSpeed.Race;
using NextSpeed.Save;
using NextSpeed.Track;
using NextSpeed.UI;
using NextSpeed.Vehicle.Core;
using NextSpeed.Vehicle.Data;
using NextSpeed.Vehicle.Input;
using NextSpeed.Vehicle.Physics;
using NextSpeed.Vehicle.Visuals;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NextSpeed.Editor
{
    /// <summary>
    /// Master automated builder for the complete NEXT SPEED 3D Arcade Racing game:
    /// generates 4 Car classes, 3 AI Difficulty configs, 3 distinct TrackData + 3 full Track scenes,
    /// 6 Career Events, GameCatalog, upgraded PlayerVehicle prefab, Bootstrap, MainMenu, Garage,
    /// and builds the standalone Windows 64-bit Release executable under Builds/Windows/NEXT SPEED.exe.
    /// </summary>
    public static class CompleteGameSetupTool
    {
        private const string SoRoot = "Assets/_Project/ScriptableObjects";
        private const string CarsDir = SoRoot + "/Cars";
        private const string TracksDir = SoRoot + "/Tracks";
        private const string AiDir = SoRoot + "/AI";
        private const string CareerDir = SoRoot + "/Career";
        private const string CatalogPath = SoRoot + "/GameCatalog.asset";
        private const string PrefabPath = "Assets/_Project/Prefabs/Vehicles/Player/PlayerVehicle.prefab";
        private const string CarVisualsDir = "Assets/_Project/Prefabs/Vehicles/Visuals";
        private const string InputActionsPath = "Assets/_Project/Settings/Input/NextSpeed_InputActions.inputactions";
        private const string MaterialsDir = "Assets/_Project/Materials";
        private const string ConvertedCarsMatDir = MaterialsDir + "/ConvertedCars";
        private const string TrackMeshesDir = MaterialsDir + "/Tracks";
        private const string TrackTexturesDir = MaterialsDir + "/Textures";
        private const string VolumesDir = MaterialsDir + "/Volumes";
        private const string WallPhysMatPath = MaterialsDir + "/PMAT_Wall_Frictionless.asset";
        private const string ScenesDir = "Assets/_Project/Scenes";
        private const string WindowsReleasePath = "Builds/Windows/NEXT SPEED.exe";

        // Downloaded third-party 3D vehicle & environment assets
        private const string ArcadeGrayCarPath = "Assets/ARCADE - FREE Racing Car/Prefabs (Meshes Only)/Free Racing Car Gray Variant.prefab";
        private const string ArcadeBlueCarPath = "Assets/ARCADE - FREE Racing Car/Prefabs (Meshes Only)/Free Racing Car Blue Variant.prefab";
        private const string ArcadeRedCarPath = "Assets/ARCADE - FREE Racing Car/Prefabs (Meshes Only)/Free Racing Car Red Variant.prefab";
        private const string SportCarPrefabPath = "Assets/SportCar/Prefabs/SportCar_1.prefab";
        private const string SportShowroomFloorMatPath = "Assets/SportCar/Materials/Floor.mat";
        private const string NightSkyboxPath = "Assets/ARCADE - FREE Racing Car/Skybox/Night/Night Skybox.mat";
        private const string DaySkyboxPath = "Assets/ARCADE - FREE Racing Car/Skybox/Day/Day Skybox.mat";
        private const string MountainSkyboxPath = "Assets/SportCar/Materials/Skybox.mat";
        private const string BedrillDir = "Assets/BEDRILL/Track_Environment_Free/Prefabs";
        private const string BedrillMatPath = "Assets/BEDRILL/Track_Environment_Free/Materials/Environment_Free_Material.mat";
        private const string BedrillUrpMatOutPath = ConvertedCarsMatDir + "/URP_BEDRILL_TrackEnv.mat";

        private static readonly Color ObsidianNavy = Hex("#0A0E17", 0.93f);
        private static readonly Color ObsidianDeep = Hex("#070A12", 1.00f);
        private static readonly Color CarbonSlate = Hex("#161E2E", 0.96f);
        private static readonly Color NeonCyan = Hex("#00E5FF", 1.00f);
        private static readonly Color ElectricAmber = Hex("#FF9E00", 1.00f);
        private static readonly Color HyperMagenta = Hex("#D500F9", 1.00f);
        private static readonly Color CrimsonPulse = Hex("#FF2A55", 1.00f);
        private static readonly Color VoltLime = Hex("#39FF14", 1.00f);
        private static readonly Color PureFrost = Hex("#F4F7FA", 1.00f);
        private static readonly Color CoolSteel = Hex("#8E9BB0", 1.00f);

        private static readonly string[] ReleaseScenes =
        {
            $"{ScenesDir}/{SceneNames.Bootstrap}.unity",
            $"{ScenesDir}/{SceneNames.MainMenu}.unity",
            $"{ScenesDir}/{SceneNames.Garage}.unity",
            $"{ScenesDir}/{SceneNames.RaceCity}.unity",
            $"{ScenesDir}/{SceneNames.RaceCoastal}.unity",
            $"{ScenesDir}/{SceneNames.RaceMountain}.unity"
        };

        [MenuItem("NEXT SPEED/FULL GAME/1. Build All Assets, Cars, Tracks & Scenes")]
        public static void BuildAllAssetsAndScenes()
        {
            Debug.Log("[NEXT SPEED][FULL GAME] Starting complete game asset & scene generation...");
            EnsureDirectories();
            ConfigureGlobalProjectSettings();

            InputActionAsset inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            PhysicsMaterial wallPhysMat = EnsureWallPhysMaterial();

            // 1. Create 4 Cars, 3 AI Configs, 3 TrackData, 6 Career Events, and GameCatalog
            VehicleData[] cars = CreateFourCars();
            GameObject[] carVisualPrefabs = BuildFourRealCarVisualPrefabs(cars);
            AIDifficultyConfig[] aiConfigs = CreateAiDifficultyConfigs();
            TrackData[] tracks = CreateThreeTrackDataAssets();
            CareerEventData[] careerEvents = CreateSixCareerEvents(tracks);
            GameCatalog catalog = CreateOrUpdateCatalog(cars, tracks, careerEvents);

            // 2. Upgrade PlayerVehicle.prefab with Nitro, Drift, Airborne, frictionless chassis & real 3D car visual
            GameObject vehiclePrefab = UpgradePlayerVehiclePrefab(cars[0], inputAsset, carVisualPrefabs[0], wallPhysMat);

            // 3. Build Bootstrap, MainMenu, Garage with Asphalt 9 Showroom Lighting & URP Post-Processing
            BuildBootstrapScene(ReleaseScenes[0], inputAsset, catalog);
            BuildMainMenuScene(ReleaseScenes[1], inputAsset, carVisualPrefabs[2] != null ? carVisualPrefabs[2] : vehiclePrefab);
            BuildGarageScene(ReleaseScenes[2], inputAsset, vehiclePrefab);

            // 4. Build 3 Distinct Complete Race Tracks
            BuildCityRaceScene(ReleaseScenes[3], tracks[0], vehiclePrefab, aiConfigs, inputAsset, wallPhysMat);
            BuildCoastalRaceScene(ReleaseScenes[4], tracks[1], vehiclePrefab, aiConfigs, inputAsset, wallPhysMat);
            BuildMountainRaceScene(ReleaseScenes[5], tracks[2], vehiclePrefab, aiConfigs, inputAsset, wallPhysMat);

            // 5. Register all scenes in Build Settings (release scenes first, Test_Vehicle last)
            RegisterBuildSettings();

            // Clean up obsolete un-prefixed shared track meshes if present
            AssetDatabase.DeleteAsset($"{TrackMeshesDir}/MESH_track_Road.asset");
            AssetDatabase.DeleteAsset($"{TrackMeshesDir}/MESH_track_Walls.asset");
            AssetDatabase.DeleteAsset($"{TrackMeshesDir}/MESH_track_Curbs.asset");

            File.WriteAllText($"{TrackMeshesDir}/track_gp_v4.txt", "gp_v4_pine_trees_fixed");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[NEXT SPEED][FULL GAME] Complete game generation finished! Ready to Play from 00_Bootstrap.unity or Build Windows 64-bit.");
        }

        [MenuItem("NEXT SPEED/FULL GAME/2. Build Windows 64-bit Release (Builds/Windows/NEXT SPEED.exe)")]
        public static void BuildWindows64Release()
        {
            for (int i = 0; i < ReleaseScenes.Length; i++)
            {
                if (!File.Exists(ReleaseScenes[i]))
                {
                    BuildAllAssetsAndScenes();
                    break;
                }
            }

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
            }

            PlayerSettings.SetArchitecture(NamedBuildTarget.Standalone, 1);

            string dir = Path.GetDirectoryName(WindowsReleasePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var options = new BuildPlayerOptions
            {
                scenes = ReleaseScenes,
                locationPathName = WindowsReleasePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None // Development Build OFF for release
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            Debug.Log($"[NEXT SPEED][RELEASE BUILD] Result={summary.result}, Errors={summary.totalErrors}, Warnings={summary.totalWarnings}, Size={summary.totalSize} bytes, Output={summary.outputPath}");

            if (summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException($"Windows 64-bit Release build failed: {summary.result} (Errors: {summary.totalErrors})");
            }
        }

        private static void EnsureDirectories()
        {
            string[] dirs =
            {
                SoRoot, CarsDir, TracksDir, AiDir, CareerDir,
                "Assets/_Project/Prefabs/Vehicles/Player",
                CarVisualsDir,
                MaterialsDir,
                ConvertedCarsMatDir,
                TrackMeshesDir,
                TrackTexturesDir,
                VolumesDir,
                ScenesDir
            };

            bool createdAny = false;
            for (int i = 0; i < dirs.Length; i++)
            {
                if (!Directory.Exists(dirs[i]))
                {
                    Directory.CreateDirectory(dirs[i]);
                    createdAny = true;
                }
            }

            if (createdAny)
            {
                AssetDatabase.Refresh();
            }
        }

        private static void ConfigureGlobalProjectSettings()
        {
            PlayerSettings.productName = "NEXT SPEED";
            PlayerSettings.companyName = "NextSpeed Studio";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.allowFullscreenSwitch = true;
            PlayerSettings.SetArchitecture(NamedBuildTarget.Standalone, 1);
            EditorSettings.serializationMode = SerializationMode.ForceText;

            Time.fixedDeltaTime = 0.01f;
            Time.maximumDeltaTime = 0.05f;
        }

        private static void RegisterBuildSettings()
        {
            var list = new List<EditorBuildSettingsScene>();
            for (int i = 0; i < ReleaseScenes.Length; i++)
            {
                list.Add(new EditorBuildSettingsScene(ReleaseScenes[i], true));
            }

            string testScene = $"{ScenesDir}/{SceneNames.TestVehicle}.unity";
            if (File.Exists(testScene))
            {
                list.Add(new EditorBuildSettingsScene(testScene, false));
            }

            EditorBuildSettings.scenes = list.ToArray();
        }

        private static VehicleData[] CreateFourCars()
        {
            VehicleData c1 = LoadOrCreate<VehicleData>($"{CarsDir}/01_NS01_ApexGT.asset");
            c1.ConfigureCarProfile("ns01_apex_gt", "NS-01 Apex GT", VehicleClass.ClassC, 0, 245f, 26f, 1.12f, 1.08f, 1.05f, "#1E6BFF", "#00E5FF");
            EditorUtility.SetDirty(c1);

            VehicleData c2 = LoadOrCreate<VehicleData>($"{CarsDir}/02_NS02_ViperRS.asset");
            c2.ConfigureCarProfile("ns02_viper_rs", "NS-02 Viper RS", VehicleClass.ClassB, 2500, 280f, 30f, 1.20f, 1.16f, 1.12f, "#FF2A55", "#FF9E00");
            EditorUtility.SetDirty(c2);

            VehicleData c3 = LoadOrCreate<VehicleData>($"{CarsDir}/03_NS03_PhantomX.asset");
            c3.ConfigureCarProfile("ns03_phantom_x", "NS-03 Phantom X", VehicleClass.ClassA, 6000, 315f, 34f, 1.28f, 1.24f, 1.18f, "#FF9E00", "#00E5FF");
            EditorUtility.SetDirty(c3);

            VehicleData c4 = LoadOrCreate<VehicleData>($"{CarsDir}/04_NS04_HyperionS.asset");
            c4.ConfigureCarProfile("ns04_hyperion_s", "NS-04 Hyperion S", VehicleClass.ClassS, 12000, 350f, 39f, 1.36f, 1.32f, 1.28f, "#8E24AA", "#D500F9");
            EditorUtility.SetDirty(c4);

            return new[] { c1, c2, c3, c4 };
        }

        private static AIDifficultyConfig[] CreateAiDifficultyConfigs()
        {
            AIDifficultyConfig easy = LoadOrCreate<AIDifficultyConfig>($"{AiDir}/AI_Easy.asset");
            easy.Configure(AIDifficulty.Easy, 0.80f, 0.35f, 0.05f);
            EditorUtility.SetDirty(easy);

            AIDifficultyConfig normal = LoadOrCreate<AIDifficultyConfig>($"{AiDir}/AI_Normal.asset");
            normal.Configure(AIDifficulty.Normal, 0.94f, 0.65f, 0.08f);
            EditorUtility.SetDirty(normal);

            AIDifficultyConfig hard = LoadOrCreate<AIDifficultyConfig>($"{AiDir}/AI_Hard.asset");
            hard.Configure(AIDifficulty.Hard, 1.04f, 0.88f, 0.10f);
            EditorUtility.SetDirty(hard);

            return new[] { easy, normal, hard };
        }

        private static TrackData[] CreateThreeTrackDataAssets()
        {
            TrackData city = LoadOrCreate<TrackData>($"{TracksDir}/Track_City.asset");
            city.Configure("track_city", "Neo Harbor City", SceneNames.RaceCity,
                "Grand Prix urban night circuit with sweeping harbor corners, pit complex & dual stunt ramps.",
                VehicleClass.ClassC, 2, 1000, 86f, 102f, 122f, NeonCyan);
            EditorUtility.SetDirty(city);

            TrackData coastal = LoadOrCreate<TrackData>($"{TracksDir}/Track_Coastal.asset");
            coastal.Configure("track_coastal", "Azure Coast Highway", SceneNames.RaceCoastal,
                "Fast golden-hour coastal Grand Prix circuit with oceanfront sweepers, runoffs & jump ramps.",
                VehicleClass.ClassB, 2, 1500, 92f, 110f, 132f, ElectricAmber);
            EditorUtility.SetDirty(coastal);

            TrackData mountain = LoadOrCreate<TrackData>($"{TracksDir}/Track_Mountain.asset");
            mountain.Configure("track_mountain", "Apex Ridge Pass", SceneNames.RaceMountain,
                "International alpine Grand Prix circuit with Raidillon-style uphill climbs, gravel runoffs & fast esses.",
                VehicleClass.ClassA, 2, 2200, 90f, 108f, 130f, HyperMagenta);
            EditorUtility.SetDirty(mountain);

            return new[] { city, coastal, mountain };
        }

        private static CareerEventData[] CreateSixCareerEvents(TrackData[] tracks)
        {
            CareerEventData e1 = LoadOrCreate<CareerEventData>($"{CareerDir}/Career_01.asset");
            e1.Configure("career_01", 1, "Harbor Initiation", RaceModeType.QuickRace, tracks[0], VehicleClass.ClassC, "", AIDifficulty.Easy, 2, 3, 3, 1200, 250);
            EditorUtility.SetDirty(e1);

            CareerEventData e2 = LoadOrCreate<CareerEventData>($"{CareerDir}/Career_02.asset");
            e2.Configure("career_02", 1, "Harbor Time Attack", RaceModeType.TimeTrial, tracks[0], VehicleClass.ClassC, "career_01", AIDifficulty.Normal, 2, 0, 1, 1400, 300);
            EditorUtility.SetDirty(e2);

            CareerEventData e3 = LoadOrCreate<CareerEventData>($"{CareerDir}/Career_03.asset");
            e3.Configure("career_03", 2, "Azure Coast Sprint", RaceModeType.QuickRace, tracks[1], VehicleClass.ClassB, "career_02", AIDifficulty.Normal, 2, 3, 2, 1800, 400);
            EditorUtility.SetDirty(e3);

            CareerEventData e4 = LoadOrCreate<CareerEventData>($"{CareerDir}/Career_04.asset");
            e4.Configure("career_04", 2, "Sunset Elimination", RaceModeType.Elimination, tracks[1], VehicleClass.ClassB, "career_03", AIDifficulty.Normal, 3, 4, 1, 2200, 500);
            EditorUtility.SetDirty(e4);

            CareerEventData e5 = LoadOrCreate<CareerEventData>($"{CareerDir}/Career_05.asset");
            e5.Configure("career_05", 3, "Alpine Ridge Duel", RaceModeType.QuickRace, tracks[2], VehicleClass.ClassA, "career_04", AIDifficulty.Hard, 2, 4, 2, 2800, 650);
            EditorUtility.SetDirty(e5);

            CareerEventData e6 = LoadOrCreate<CareerEventData>($"{CareerDir}/Career_06.asset");
            e6.Configure("career_06", 3, "Apex Championship", RaceModeType.QuickRace, tracks[2], VehicleClass.ClassA, "career_05", AIDifficulty.Hard, 3, 5, 1, 4000, 900);
            EditorUtility.SetDirty(e6);

            return new[] { e1, e2, e3, e4, e5, e6 };
        }

        private static GameCatalog CreateOrUpdateCatalog(VehicleData[] cars, TrackData[] tracks, CareerEventData[] events)
        {
            GameCatalog catalog = LoadOrCreate<GameCatalog>(CatalogPath);
            PaintPreset[] paints =
            {
                new PaintPreset { name = "Electric Blue", color = Hex("#1E6BFF", 1f) },
                new PaintPreset { name = "Crimson Pulse", color = Hex("#FF2A55", 1f) },
                new PaintPreset { name = "Solar Amber", color = Hex("#FF9E00", 1f) },
                new PaintPreset { name = "Volt Lime", color = Hex("#39FF14", 1f) },
                new PaintPreset { name = "Hyper Violet", color = Hex("#8E24AA", 1f) },
                new PaintPreset { name = "Obsidian White", color = Hex("#E8EEF5", 1f) }
            };

            catalog.Configure(cars, tracks, events, paints);
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static GameObject[] BuildFourRealCarVisualPrefabs(VehicleData[] cars)
        {
            var urpMatCache = new Dictionary<string, Material>();
            GameObject[] visuals = new GameObject[4];

            // Class C: NS-01 Apex GT -> Free Racing Car Gray Variant tinted Metallic Electric Blue
            visuals[0] = BuildSingleRealCarVisualPrefab(
                "Visual_NS01_ApexGT",
                File.Exists(ArcadeGrayCarPath) ? ArcadeGrayCarPath : ArcadeBlueCarPath,
                Hex("#1E6BFF", 1f),
                Hex("#00E5FF", 1f),
                addGtWing: false,
                urpMatCache);

            // Class B: NS-02 Viper RS -> Free Racing Car Gray Variant tinted Metallic Crimson Pulse
            visuals[1] = BuildSingleRealCarVisualPrefab(
                "Visual_NS02_ViperRS",
                File.Exists(ArcadeGrayCarPath) ? ArcadeGrayCarPath : ArcadeRedCarPath,
                Hex("#FF2A55", 1f),
                Hex("#FF9E00", 1f),
                addGtWing: false,
                urpMatCache);

            // Class A: NS-03 Phantom X -> SportCar_1 (Metallic Solar Amber Supercar)
            visuals[2] = BuildSingleRealCarVisualPrefab(
                "Visual_NS03_PhantomX",
                SportCarPrefabPath,
                Hex("#FF9E00", 1f),
                Hex("#00E5FF", 1f),
                addGtWing: false,
                urpMatCache);

            // Class S: NS-04 Hyperion S -> SportCar_1 Hyper Spec (Hyper Violet + Neon GT Wing)
            visuals[3] = BuildSingleRealCarVisualPrefab(
                "Visual_NS04_HyperionS",
                SportCarPrefabPath,
                Hex("#8E24AA", 1f),
                Hex("#D500F9", 1f),
                addGtWing: true,
                urpMatCache);

            if (cars != null)
            {
                for (int i = 0; i < cars.Length && i < visuals.Length; i++)
                {
                    if (cars[i] != null && visuals[i] != null)
                    {
                        cars[i].SetVisualModelPrefab(visuals[i]);
                        EditorUtility.SetDirty(cars[i]);
                    }
                }
            }

            AssetDatabase.SaveAssets();
            return visuals;
        }

        private static GameObject BuildSingleRealCarVisualPrefab(
            string prefabName,
            string sourcePrefabPath,
            Color paintTint,
            Color accentColor,
            bool addGtWing,
            Dictionary<string, Material> matCache)
        {
            string outPath = $"{CarVisualsDir}/{prefabName}.prefab";
            GameObject srcPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePrefabPath);
            if (srcPrefab == null)
            {
                Debug.LogWarning($"[NEXT SPEED] Missing downloaded car prefab at {sourcePrefabPath}; skipping {prefabName}.");
                return null;
            }

            var wrapper = new GameObject(prefabName);
            var bodyMesh = new GameObject("BodyMesh");
            bodyMesh.transform.SetParent(wrapper.transform, false);

            GameObject instance = PrefabUtility.InstantiatePrefab(srcPrefab) as GameObject;
            if (instance == null)
            {
                instance = Object.Instantiate(srcPrefab);
            }

            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            instance.name = "SourceModel";
            instance.transform.SetParent(bodyMesh.transform, false);

            // Strip any colliders from imported asset so VehiclePhysics remains authoritative
            Collider[] cols = instance.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null) Object.DestroyImmediate(cols[i]);
            }

            // Convert Standard built-in materials to URP Lit cleanly
            ConvertHierarchyMaterialsToUrp(instance, prefabName, paintTint, accentColor, matCache);

            // Auto-normalize scale, center X/Z, and align bottom of tires to Y = 0 using deterministic MeshFilter bounds
            if (ComputeHierarchyMeshBounds(instance, out Bounds bounds))
            {
                float currentLength = Mathf.Max(0.5f, bounds.size.z);
                float uniformScale = 4.45f / currentLength;
                instance.transform.localScale = Vector3.one * uniformScale;

                if (ComputeHierarchyMeshBounds(instance, out Bounds scaledBounds))
                {
                    instance.transform.position -= new Vector3(scaledBounds.center.x, scaledBounds.min.y, scaledBounds.center.z);
                }
            }

            // Optional neon carbon GT wing for Class S Hyperion S
            if (addGtWing)
            {
                Material wingMat = CreateLitMat($"{ConvertedCarsMatDir}/{prefabName}_Wing.mat", "#" + ColorUtility.ToHtmlStringRGB(accentColor), 0.25f, 0.90f, true);
                Material pylonMat = CreateLitMat($"{ConvertedCarsMatDir}/{prefabName}_Carbon.mat", "#111620", 0.35f, 0.72f, false);
                CreateVisualPrimitive("HyperWing_Blade", PrimitiveType.Cube, bodyMesh.transform, new Vector3(0f, 1.16f, -1.92f), new Vector3(1.94f, 0.06f, 0.34f), wingMat);
                CreateVisualPrimitive("HyperWing_PylonL", PrimitiveType.Cube, bodyMesh.transform, new Vector3(-0.52f, 0.95f, -1.88f), new Vector3(0.06f, 0.38f, 0.22f), pylonMat);
                CreateVisualPrimitive("HyperWing_PylonR", PrimitiveType.Cube, bodyMesh.transform, new Vector3(0.52f, 0.95f, -1.88f), new Vector3(0.06f, 0.38f, 0.22f), pylonMat);
            }

            // Extract 4 wheel meshes into clean zero-rotation pivots (Wheel_FL/FR/RL/RR) at wrapper root
            ExtractWheelPivot("FrontLeftWheel", "FL", "Wheel_FL", instance.transform, wrapper.transform);
            ExtractWheelPivot("FrontRightWheel", "FR", "Wheel_FR", instance.transform, wrapper.transform);
            ExtractWheelPivot("RearLeftWheel", "RL", "Wheel_RL", instance.transform, wrapper.transform);
            ExtractWheelPivot("RearRightWheel", "RR", "Wheel_RR", instance.transform, wrapper.transform);

            // Add subtle rear neon brake light strip on BodyMesh for guaranteed brake glow feedback
            Material brakeMat = CreateLitMat($"{ConvertedCarsMatDir}/{prefabName}_BrakeGlow.mat", "#6B0A14", 0.05f, 0.9f, true);
            Renderer rearBar = CreateVisualPrimitive("RearLightBar", PrimitiveType.Cube, bodyMesh.transform, new Vector3(0f, 0.62f, -2.14f), new Vector3(1.36f, 0.06f, 0.05f), brakeMat);
            rearBar.shadowCastingMode = ShadowCastingMode.Off;

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(wrapper, outPath);
            Object.DestroyImmediate(wrapper);
            return saved;
        }

        private static void ExtractWheelPivot(
            string primaryName,
            string altName,
            string pivotName,
            Transform searchRoot,
            Transform wrapperRoot)
        {
            Transform wheelTf = FindChildRecursive(searchRoot, primaryName) ?? FindChildRecursive(searchRoot, altName);
            if (wheelTf == null) return;

            Vector3 pivotWorldPos = ComputeHierarchyMeshBounds(wheelTf.gameObject, out Bounds wheelBounds)
                ? wheelBounds.center
                : wheelTf.position;

            var pivot = new GameObject(pivotName);
            pivot.transform.SetParent(wrapperRoot, false);
            pivot.transform.position = pivotWorldPos;
            pivot.transform.rotation = Quaternion.identity;

            wheelTf.SetParent(pivot.transform, true);
        }

        private static bool ComputeHierarchyMeshBounds(GameObject root, out Bounds worldBounds)
        {
            worldBounds = default;
            if (root == null) return false;

            MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
            bool hasBounds = false;
            for (int i = 0; i < filters.Length; i++)
            {
                MeshFilter mf = filters[i];
                if (mf == null || mf.sharedMesh == null) continue;

                Bounds local = mf.sharedMesh.bounds;
                Vector3 c = local.center;
                Vector3 e = local.extents;
                Matrix4x4 mtx = mf.transform.localToWorldMatrix;

                for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Vector3 pt = mtx.MultiplyPoint3x4(c + new Vector3(e.x * sx, e.y * sy, e.z * sz));
                    if (!hasBounds)
                    {
                        worldBounds = new Bounds(pt, Vector3.zero);
                        hasBounds = true;
                    }
                    else
                    {
                        worldBounds.Encapsulate(pt);
                    }
                }
            }

            return hasBounds;
        }

        private static Transform FindChildRecursive(Transform parent, string targetName)
        {
            if (parent == null) return null;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform c = parent.GetChild(i);
                if (string.Equals(c.name, targetName, StringComparison.OrdinalIgnoreCase)) return c;
                Transform nested = FindChildRecursive(c, targetName);
                if (nested != null) return nested;
            }

            return null;
        }

        private static void ConvertHierarchyMaterialsToUrp(
            GameObject root,
            string prefix,
            Color paintTint,
            Color accentColor,
            Dictionary<string, Material> cache)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;
                Material[] mats = r.sharedMaterials;
                bool changed = false;

                for (int m = 0; m < mats.Length; m++)
                {
                    Material src = mats[m];
                    if (src == null) continue;

                    Material converted = ConvertSingleMaterialToUrp(src, prefix, paintTint, accentColor, cache);
                    if (converted != null && converted != src)
                    {
                        mats[m] = converted;
                        changed = true;
                    }
                }

                if (changed)
                {
                    r.sharedMaterials = mats;
                }
            }
        }

        private static Material ConvertSingleMaterialToUrp(
            Material src,
            string prefix,
            Color paintTint,
            Color accentColor,
            Dictionary<string, Material> cache)
        {
            string lower = src.name.ToLowerInvariant();
            bool isPaint = lower.Contains("body") || lower.Contains("afrc_mat_col");
            bool isGlass = lower.Contains("glass");
            bool isFrontLight = lower.Contains("frontlight");
            bool isRearLight = lower.Contains("rearlight") || lower.Contains("back_light");
            bool isEmission = lower.Contains("emission") || isFrontLight || isRearLight;
            bool isRing = lower.Contains("ring") || lower.Contains("wheel") && !lower.Contains("tire");
            bool isRubber = lower.Contains("rubber") || lower.Contains("tire");

            string cacheKey = isPaint || isRing ? $"{prefix}_{src.name}" : src.name;
            if (cache.TryGetValue(cacheKey, out Material cached) && cached != null)
            {
                return cached;
            }

            string safeName = cacheKey.Replace("&", "_").Replace(" ", "_");
            string assetPath = $"{ConvertedCarsMatDir}/URP_{safeName}.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) return src;

            Material mat = existing != null ? existing : new Material(urpLit);
            mat.shader = urpLit;

            Texture mainTex = src.HasProperty("_MainTex") ? src.GetTexture("_MainTex") : (src.HasProperty("_BaseMap") ? src.GetTexture("_BaseMap") : null);
            Texture bumpTex = src.HasProperty("_BumpMap") ? src.GetTexture("_BumpMap") : null;
            Texture occTex = src.HasProperty("_OcclusionMap") ? src.GetTexture("_OcclusionMap") : null;
            Texture emTex = src.HasProperty("_EmissionMap") ? src.GetTexture("_EmissionMap") : null;

            if (mainTex != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", mainTex);
            if (bumpTex != null && mat.HasProperty("_BumpMap")) { mat.SetTexture("_BumpMap", bumpTex); mat.EnableKeyword("_NORMALMAP"); }
            if (occTex != null && mat.HasProperty("_OcclusionMap")) mat.SetTexture("_OcclusionMap", occTex);

            Color baseCol = src.HasProperty("_Color") ? src.GetColor("_Color") : (src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : Color.white);
            if (isPaint)
            {
                baseCol = paintTint;
                mat.SetFloat("_Metallic", 0.56f);
                mat.SetFloat("_Smoothness", 0.89f);
            }
            else if (isGlass)
            {
                baseCol = new Color(0.06f, 0.10f, 0.16f, 0.72f);
                mat.SetFloat("_Surface", 1f); // Transparent
                mat.SetFloat("_Blend", 0f);
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.renderQueue = 3000;
                mat.SetFloat("_Metallic", 0.2f);
                mat.SetFloat("_Smoothness", 0.96f);
            }
            else if (isRing)
            {
                baseCol = prefix.Contains("Hyperion") ? Color.Lerp(new Color(0.82f, 0.85f, 0.92f, 1f), accentColor, 0.35f) : new Color(0.84f, 0.86f, 0.90f, 1f);
                mat.SetFloat("_Metallic", 0.88f);
                mat.SetFloat("_Smoothness", 0.86f);
            }
            else if (isRubber)
            {
                baseCol = new Color(0.08f, 0.09f, 0.11f, 1f);
                mat.SetFloat("_Metallic", 0.0f);
                mat.SetFloat("_Smoothness", 0.28f);
            }
            else
            {
                mat.SetFloat("_Metallic", 0.25f);
                mat.SetFloat("_Smoothness", 0.65f);
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseCol);
            if (isEmission)
            {
                mat.EnableKeyword("_EMISSION");
                if (emTex != null) mat.SetTexture("_EmissionMap", emTex);
                Color emCol = isRearLight ? new Color(1.0f, 0.08f, 0.12f, 1f) * 3.2f
                    : isFrontLight ? new Color(0.88f, 0.96f, 1.0f, 1f) * 3.0f
                    : new Color(0.95f, 0.85f, 0.75f, 1f) * 2.2f;
                mat.SetColor("_EmissionColor", emCol);
            }

            if (existing == null)
            {
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else
            {
                EditorUtility.SetDirty(mat);
            }

            cache[cacheKey] = mat;
            return mat;
        }

        private static GameObject UpgradePlayerVehiclePrefab(VehicleData starterData, InputActionAsset inputAsset, GameObject defaultVisualPrefab, PhysicsMaterial chassisPhysMat)
        {
            int vehicleLayer = LayerMask.NameToLayer("VehicleBody");
            if (vehicleLayer < 0) vehicleLayer = 0;
            int groundLayer = LayerMask.NameToLayer("TrackGround");
            LayerMask groundMask = groundLayer >= 0 ? (1 << 0) | (1 << groundLayer) : (1 << 0);

            var root = new GameObject("PlayerVehicle");
            root.tag = "Player";
            root.layer = vehicleLayer;

            Rigidbody rb = root.AddComponent<Rigidbody>();
            VehicleInputHandler inputHandler = root.AddComponent<VehicleInputHandler>();
            inputHandler.SetFallbackInputAsset(inputAsset);

            VehiclePhysics vehiclePhysics = root.AddComponent<VehiclePhysics>();
            vehiclePhysics.SetGroundLayerMask(groundMask);

            VehicleVisuals vehicleVisuals = root.AddComponent<VehicleVisuals>();
            root.AddComponent<NitroSystem>();
            root.AddComponent<DriftSystem>();
            root.AddComponent<AirborneSystem>();
            VehicleController controller = root.AddComponent<VehicleController>();

            var physicsRoot = new GameObject("Physics");
            physicsRoot.layer = vehicleLayer;
            physicsRoot.transform.SetParent(root.transform, false);

            var chassisGo = new GameObject("ChassisCollider");
            chassisGo.layer = vehicleLayer;
            chassisGo.transform.SetParent(physicsRoot.transform, false);

            // Compound rounded chassis collider (center box + twin edge Z-capsules) so sharp corners never hook curved barriers
            BoxCollider chassisCore = chassisGo.AddComponent<BoxCollider>();
            chassisCore.center = new Vector3(0f, 0.78f, 0f);
            chassisCore.size = new Vector3(1.16f, 0.60f, 3.60f);
            chassisCore.sharedMaterial = chassisPhysMat;

            CapsuleCollider leftEdgeCol = chassisGo.AddComponent<CapsuleCollider>();
            leftEdgeCol.direction = 2; // Z axis
            leftEdgeCol.center = new Vector3(-0.58f, 0.78f, 0f);
            leftEdgeCol.radius = 0.30f;
            leftEdgeCol.height = 4.10f;
            leftEdgeCol.sharedMaterial = chassisPhysMat;

            CapsuleCollider rightEdgeCol = chassisGo.AddComponent<CapsuleCollider>();
            rightEdgeCol.direction = 2; // Z axis
            rightEdgeCol.center = new Vector3(0.58f, 0.78f, 0f);
            rightEdgeCol.radius = 0.30f;
            rightEdgeCol.height = 4.10f;
            rightEdgeCol.sharedMaterial = chassisPhysMat;

            var anchorsRoot = new GameObject("WheelAnchors");
            anchorsRoot.layer = vehicleLayer;
            anchorsRoot.transform.SetParent(physicsRoot.transform, false);
            Transform anchorFL = CreateChild("WheelAnchor_FL", anchorsRoot.transform, new Vector3(-0.84f, 0.78f, 1.40f), vehicleLayer);
            Transform anchorFR = CreateChild("WheelAnchor_FR", anchorsRoot.transform, new Vector3(0.84f, 0.78f, 1.40f), vehicleLayer);
            Transform anchorRL = CreateChild("WheelAnchor_RL", anchorsRoot.transform, new Vector3(-0.84f, 0.78f, -1.36f), vehicleLayer);
            Transform anchorRR = CreateChild("WheelAnchor_RR", anchorsRoot.transform, new Vector3(0.84f, 0.78f, -1.36f), vehicleLayer);

            var visualsRoot = new GameObject("Visuals");
            visualsRoot.transform.SetParent(root.transform, false);

            Transform bodyMeshTf = null;
            Transform visFL = null;
            Transform visFR = null;
            Transform visRL = null;
            Transform visRR = null;
            Renderer rearLight = null;

            if (defaultVisualPrefab != null)
            {
                GameObject visInst = PrefabUtility.InstantiatePrefab(defaultVisualPrefab) as GameObject;
                if (visInst != null)
                {
                    visInst.name = "DefaultCarVisual";
                    visInst.transform.SetParent(visualsRoot.transform, false);
                    bodyMeshTf = visInst.transform.Find("BodyMesh") ?? visInst.transform;
                    visFL = visInst.transform.Find("Wheel_FL");
                    visFR = visInst.transform.Find("Wheel_FR");
                    visRL = visInst.transform.Find("Wheel_RL");
                    visRR = visInst.transform.Find("Wheel_RR");
                    Transform rearObj = visInst.transform.Find("RearLightBar") ?? bodyMeshTf.Find("RearLightBar");
                    rearLight = rearObj != null ? rearObj.GetComponent<Renderer>() : null;
                }
            }

            if (bodyMeshTf == null)
            {
                Material bodyMat = CreateLitMat(MaterialsDir + "/MAT_Vehicle_Body_Placeholder.mat", "#1E6BFF", 0.40f, 0.78f, false);
                Material accentMat = CreateLitMat(MaterialsDir + "/MAT_Vehicle_Accent_Placeholder.mat", "#00E5FF", 0.10f, 0.85f, true);
                Material rearLightMat = CreateLitMat(MaterialsDir + "/MAT_Vehicle_RearLight_Placeholder.mat", "#6B0A14", 0.05f, 0.85f, true);
                Material wheelMat = CreateLitMat(MaterialsDir + "/MAT_Vehicle_Wheel_Placeholder.mat", "#12161F", 0.05f, 0.35f, false);

                var bodyMeshRoot = new GameObject("BodyMesh");
                bodyMeshRoot.transform.SetParent(visualsRoot.transform, false);
                bodyMeshTf = bodyMeshRoot.transform;

                CreateVisualPrimitive("LowerChassis", PrimitiveType.Cube, bodyMeshTf, new Vector3(0f, 0.56f, 0f), new Vector3(1.92f, 0.44f, 4.42f), bodyMat);
                CreateVisualPrimitive("Cabin", PrimitiveType.Cube, bodyMeshTf, new Vector3(0f, 0.94f, -0.15f), new Vector3(1.42f, 0.38f, 2.02f), bodyMat);
                CreateVisualPrimitive("FrontLightBar", PrimitiveType.Cube, bodyMeshTf, new Vector3(0f, 0.58f, 2.22f), new Vector3(1.58f, 0.08f, 0.06f), accentMat);
                rearLight = CreateVisualPrimitive("RearLightBar", PrimitiveType.Cube, bodyMeshTf, new Vector3(0f, 0.62f, -2.22f), new Vector3(1.62f, 0.10f, 0.06f), rearLightMat);

                var wheelsVisualRoot = new GameObject("Wheels");
                wheelsVisualRoot.transform.SetParent(visualsRoot.transform, false);
                visFL = CreateWheelVisual("WheelVisual_FL", wheelsVisualRoot.transform, new Vector3(-0.88f, 0.36f, 1.42f), wheelMat);
                visFR = CreateWheelVisual("WheelVisual_FR", wheelsVisualRoot.transform, new Vector3(0.88f, 0.36f, 1.42f), wheelMat);
                visRL = CreateWheelVisual("WheelVisual_RL", wheelsVisualRoot.transform, new Vector3(-0.88f, 0.36f, -1.38f), wheelMat);
                visRR = CreateWheelVisual("WheelVisual_RR", wheelsVisualRoot.transform, new Vector3(0.88f, 0.36f, -1.38f), wheelMat);
            }

            vehicleVisuals.ConfigureVisuals(bodyMeshTf, visFL, visFR, visRL, visRR, rearLight);
            controller.ConfigureReferences(starterData, rb, physicsRoot.transform, visualsRoot.transform, anchorFL, anchorFR, anchorRL, anchorRR, inputHandler, vehiclePhysics, vehicleVisuals);
            controller.ApplyRigidbodyConfiguration();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static void BuildBootstrapScene(string scenePath, InputActionAsset inputAsset, GameCatalog catalog)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCam("BootstrapCamera", ObsidianDeep);

            var root = new GameObject("GameBootstrapper");
            root.AddComponent<GameSettings>();
            root.AddComponent<AudioManager>();
            root.AddComponent<GameManager>();
            root.AddComponent<SceneLoader>();
            root.AddComponent<ApplicationManager>();

            InputManager inputMgr = root.AddComponent<InputManager>();
            inputMgr.SetInputActionsAsset(inputAsset);

            root.AddComponent<SaveManager>();
            ProgressionManager prog = root.AddComponent<ProgressionManager>();
            prog.SetCatalog(catalog);

            root.AddComponent<RaceMusicController>();
            root.AddComponent<GameBootstrapper>();

            // Persistent Loading Overlay attached to Bootstrapper root
            Canvas loadCanvas = CreateCanvas("LoadingOverlay_Canvas", root.transform);
            loadCanvas.sortingOrder = 500;
            RectTransform overlay = UIPanel("LoadingRoot", loadCanvas.transform, ObsidianDeep);
            Stretch(overlay);
            TMP_Text lbl = UILabel("LoadingLabel", overlay, "LOADING...", 34, FontStyles.Bold | FontStyles.Italic, NeonCyan, TextAlignmentOptions.Center);
            Rect(lbl.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-360f, 10f), new Vector2(360f, 70f));

            RectTransform barBg = UIPanel("BarBg", overlay, CarbonSlate);
            Rect(barBg, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-280f, -30f), new Vector2(280f, -12f));
            RectTransform barFill = UIPanel("BarFill", barBg, NeonCyan);
            Stretch(barFill);
            Image fillImg = barFill.GetComponent<Image>();
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;

            LoadingOverlayController loadCtrl = loadCanvas.gameObject.AddComponent<LoadingOverlayController>();
            loadCtrl.Configure(overlay.gameObject, fillImg, lbl);

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void BuildMainMenuScene(string scenePath, InputActionAsset inputAsset, GameObject showcaseVisualOrVehicle)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Material skyMat = AssetDatabase.LoadAssetAtPath<Material>(NightSkyboxPath);
            Camera cam = CreateCam("MainCamera", ObsidianDeep, skyMat);
            cam.transform.position = new Vector3(-3.6f, 1.55f, -5.0f);
            cam.transform.LookAt(new Vector3(1.1f, 0.65f, 0f));
            SetupShowroomEnvironment("Showroom_MainMenu", new Vector3(1.5f, 0f, 0f), NeonCyan, ElectricAmber);
            CreateInputEventSystem(inputAsset);

            if (showcaseVisualOrVehicle != null)
            {
                GameObject preview = PrefabUtility.InstantiatePrefab(showcaseVisualOrVehicle) as GameObject;
                if (preview != null)
                {
                    preview.name = "MainMenu_CarPreview";
                    preview.transform.position = new Vector3(1.5f, 0.0f, 0f);
                    preview.transform.rotation = Quaternion.Euler(0f, 148f, 0f);
                    Rigidbody rb = preview.GetComponent<Rigidbody>();
                    if (rb != null) { rb.isKinematic = true; rb.useGravity = false; }
                    if (preview.GetComponent<VehiclePhysics>() != null) preview.GetComponent<VehiclePhysics>().enabled = false;
                    if (preview.GetComponent<VehicleInputHandler>() != null) preview.GetComponent<VehicleInputHandler>().enabled = false;
                    preview.AddComponent<ShowroomTurntableSpinner>();
                }
            }

            Canvas canvas = CreateCanvas("MainMenu_Canvas", null);
            RectTransform bg = UIPanel("Root", canvas.transform, Color.clear);
            Stretch(bg);

            // Top right player economy bar
            RectTransform topBar = UIPanel("TopStatusBar", bg, ObsidianNavy);
            Rect(topBar, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-560f, -92f), new Vector2(-32f, -24f));
            BorderLeft(topBar, NeonCyan, 4f);
            TMP_Text levelTxt = UILabel("LevelText", topBar, "LVL 1", 22, FontStyles.Bold, NeonCyan, TextAlignmentOptions.Left);
            Rect(levelTxt.rectTransform, new Vector2(0f, 0f), new Vector2(0.45f, 1f), new Vector2(20f, 0f), Vector2.zero);
            TMP_Text creditsTxt = UILabel("CreditsText", topBar, "CR 1,200", 24, FontStyles.Bold, ElectricAmber, TextAlignmentOptions.Right);
            Rect(creditsTxt.rectTransform, new Vector2(0.45f, 0f), new Vector2(1f, 1f), Vector2.zero, new Vector2(-20f, 0f));

            // Left Navigation Column
            RectTransform navCol = UIPanel("NavigationPanel", bg, ObsidianNavy);
            Rect(navCol, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(36f, 36f), new Vector2(490f, -36f));
            BorderLeft(navCol, NeonCyan, 6f);

            TMP_Text logo = UILabel("Logo", navCol, "NEXT SPEED", 54, FontStyles.Bold | FontStyles.Italic, PureFrost, TextAlignmentOptions.Left);
            Rect(logo.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(32f, -112f), new Vector2(-20f, -28f));
            TMP_Text sub = UILabel("SubLogo", navCol, "ARCADE RACING // FULL EDITION", 18, FontStyles.Bold, NeonCyan, TextAlignmentOptions.Left);
            Rect(sub.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(34f, -144f), new Vector2(-20f, -112f));

            Button playBtn = UIButton("Btn_Play", navCol, "PLAY RACE", CarbonSlate, NeonCyan, PureFrost, 25);
            Rect(playBtn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(32f, -252f), new Vector2(-32f, -184f));
            Button garageBtn = UIButton("Btn_Garage", navCol, "GARAGE", CarbonSlate, CoolSteel, PureFrost, 23);
            Rect(garageBtn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(32f, -334f), new Vector2(-32f, -270f));
            Button careerBtn = UIButton("Btn_Career", navCol, "CAREER", CarbonSlate, ElectricAmber, PureFrost, 23);
            Rect(careerBtn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(32f, -416f), new Vector2(-32f, -352f));
            Button settingsBtn = UIButton("Btn_Settings", navCol, "SETTINGS", CarbonSlate, CoolSteel, PureFrost, 23);
            Rect(settingsBtn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(32f, -498f), new Vector2(-32f, -434f));
            Button exitBtn = UIButton("Btn_Exit", navCol, "EXIT", CarbonSlate, CrimsonPulse, PureFrost, 23);
            Rect(exitBtn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(32f, 32f), new Vector2(-32f, 96f));

            // Bottom-Right Selected Car Summary
            RectTransform carCard = UIPanel("SelectedCarCard", bg, ObsidianNavy);
            Rect(carCard, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-560f, 36f), new Vector2(-32f, 190f));
            BorderLeft(carCard, ElectricAmber, 5f);
            TMP_Text carTitle = UILabel("SelectedCarTitle", carCard, "NS-01 Apex GT [ClassC]", 26, FontStyles.Bold | FontStyles.Italic, PureFrost, TextAlignmentOptions.Left);
            Rect(carTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -56f), new Vector2(-20f, -14f));
            TMP_Text carStats = UILabel("SelectedCarStats", carCard, "Top Speed: 240 km/h", 17, FontStyles.Normal, CoolSteel, TextAlignmentOptions.TopLeft);
            Rect(carStats.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(24f, 16f), new Vector2(-20f, -60f));

            // Quick Race / Mode Setup Panel
            RectTransform qrPanel = UIPanel("QuickRacePanel", bg, ObsidianNavy);
            Rect(qrPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-360f, -300f), new Vector2(460f, 300f));
            BorderLeft(qrPanel, NeonCyan, 6f);
            TMP_Text qrTitle = UILabel("QRTitle", qrPanel, "EVENT SETUP", 32, FontStyles.Bold | FontStyles.Italic, NeonCyan, TextAlignmentOptions.Left);
            Rect(qrTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -68f), new Vector2(-28f, -18f));
            TMP_Dropdown modeDd = UIDropdownRow(qrPanel, "Mode", "GAME MODE", -105f);
            TMP_Dropdown trackDd = UIDropdownRow(qrPanel, "Track", "TRACK", -175f);
            TMP_Dropdown diffDd = UIDropdownRow(qrPanel, "Difficulty", "AI DIFFICULTY", -245f);
            TMP_Dropdown lapsDd = UIDropdownRow(qrPanel, "Laps", "LAPS", -315f);
            TMP_Text trackDesc = UILabel("TrackDesc", qrPanel, "", 17, FontStyles.Normal, CoolSteel, TextAlignmentOptions.TopLeft);
            Rect(trackDesc.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(28f, 110f), new Vector2(-28f, -385f));
            Button startQrBtn = UIButton("Btn_StartRace", qrPanel, "START RACE", CarbonSlate, VoltLime, PureFrost, 24);
            Rect(startQrBtn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(28f, 28f), new Vector2(360f, 92f));
            Button backQrBtn = UIButton("Btn_QRBack", qrPanel, "BACK", CarbonSlate, CoolSteel, PureFrost, 22);
            Rect(backQrBtn.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-240f, 28f), new Vector2(-28f, 92f));
            qrPanel.gameObject.SetActive(false);

            // Career Event List Panel
            RectTransform careerPanel = UIPanel("CareerPanel", bg, ObsidianNavy);
            Rect(careerPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-420f, -340f), new Vector2(520f, 340f));
            BorderLeft(careerPanel, ElectricAmber, 6f);
            TMP_Text carPanelTitle = UILabel("CareerTitle", careerPanel, "CAREER CHAMPIONSHIP", 32, FontStyles.Bold | FontStyles.Italic, ElectricAmber, TextAlignmentOptions.Left);
            Rect(carPanelTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -68f), new Vector2(-28f, -18f));
            RectTransform listRoot = UIPanel("CareerListContainer", careerPanel, Color.clear);
            Rect(listRoot, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(28f, 96f), new Vector2(-28f, -84f));
            VerticalLayoutGroup vlg = listRoot.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 10f;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = false;
            vlg.childControlWidth = true;
            vlg.childForceExpandWidth = true;
            Button careerBackBtn = UIButton("Btn_CareerBack", careerPanel, "BACK", CarbonSlate, CoolSteel, PureFrost, 22);
            Rect(careerBackBtn.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-240f, 24f), new Vector2(-28f, 80f));
            careerPanel.gameObject.SetActive(false);

            // Full 9-Control Settings Panel
            SettingsPanelController settingsCtrl = BuildFullSettingsPanel(bg);
            settingsCtrl.gameObject.SetActive(false);

            MainMenuController ctrl = canvas.gameObject.AddComponent<MainMenuController>();
            var so = new SerializedObject(ctrl);
            so.FindProperty("playButton").objectReferenceValue = playBtn;
            so.FindProperty("garageButton").objectReferenceValue = garageBtn;
            so.FindProperty("careerButton").objectReferenceValue = careerBtn;
            so.FindProperty("settingsButton").objectReferenceValue = settingsBtn;
            so.FindProperty("exitButton").objectReferenceValue = exitBtn;
            so.FindProperty("creditsText").objectReferenceValue = creditsTxt;
            so.FindProperty("levelText").objectReferenceValue = levelTxt;
            so.FindProperty("selectedCarTitleText").objectReferenceValue = carTitle;
            so.FindProperty("selectedCarStatsText").objectReferenceValue = carStats;
            so.FindProperty("quickRacePanel").objectReferenceValue = qrPanel.gameObject;
            so.FindProperty("modeDropdown").objectReferenceValue = modeDd;
            so.FindProperty("trackDropdown").objectReferenceValue = trackDd;
            so.FindProperty("difficultyDropdown").objectReferenceValue = diffDd;
            so.FindProperty("lapsDropdown").objectReferenceValue = lapsDd;
            so.FindProperty("trackDescriptionText").objectReferenceValue = trackDesc;
            so.FindProperty("startQuickRaceButton").objectReferenceValue = startQrBtn;
            so.FindProperty("quickRaceBackButton").objectReferenceValue = backQrBtn;
            so.FindProperty("careerPlaceholderPanel").objectReferenceValue = careerPanel.gameObject;
            so.FindProperty("careerListContainer").objectReferenceValue = listRoot;
            so.FindProperty("careerBackButton").objectReferenceValue = careerBackBtn;
            so.FindProperty("settingsPanelController").objectReferenceValue = settingsCtrl;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void BuildGarageScene(string scenePath, InputActionAsset inputAsset, GameObject vehiclePrefab)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Material skyMat = AssetDatabase.LoadAssetAtPath<Material>(NightSkyboxPath);
            Camera cam = CreateCam("GarageCamera", ObsidianDeep, skyMat);
            GarageOrbitCamera orbitCam = cam.gameObject.AddComponent<GarageOrbitCamera>();
            SetupShowroomEnvironment("Showroom_Garage", Vector3.zero, NeonCyan, HyperMagenta);
            CreateInputEventSystem(inputAsset);

            var turntable = new GameObject("Garage_Turntable");
            orbitCam.SetTarget(turntable.transform);

            var gmGo = new GameObject("GarageManager");
            GarageManager gm = gmGo.AddComponent<GarageManager>();
            gm.Configure(turntable.transform, vehiclePrefab);

            Canvas canvas = CreateCanvas("Garage_Canvas", null);

            // Top bar
            RectTransform topBar = UIPanel("TopBar", canvas.transform, ObsidianNavy);
            Rect(topBar, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -92f), new Vector2(-28f, -24f));
            BorderLeft(topBar, NeonCyan, 5f);
            TMP_Text titleTxt = UILabel("Title", topBar, "GARAGE SHOWROOM  <size=18><color=#8E9BB0>// DRAG TO ORBIT</color></size>", 30, FontStyles.Bold | FontStyles.Italic, PureFrost, TextAlignmentOptions.Left);
            Rect(titleTxt.rectTransform, new Vector2(0f, 0f), new Vector2(0.65f, 1f), new Vector2(24f, 0f), Vector2.zero);
            TMP_Text creditsTxt = UILabel("CreditsText", topBar, "CR 1,200", 26, FontStyles.Bold, ElectricAmber, TextAlignmentOptions.Right);
            Rect(creditsTxt.rectTransform, new Vector2(0.65f, 0f), new Vector2(1f, 1f), Vector2.zero, new Vector2(-24f, 0f));

            // Right Upgrade & Stats Panel
            RectTransform rightPanel = UIPanel("StatsUpgradePanel", canvas.transform, ObsidianNavy);
            Rect(rightPanel, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-560f, 28f), new Vector2(-28f, -110f));
            BorderLeft(rightPanel, NeonCyan, 5f);

            TMP_Text carNameTxt = UILabel("CarName", rightPanel, "NS-01 APEX GT", 30, FontStyles.Bold | FontStyles.Italic, PureFrost, TextAlignmentOptions.Left);
            Rect(carNameTxt.rectTransform, new Vector2(0f, 1f), new Vector2(0.75f, 1f), new Vector2(24f, -64f), new Vector2(0f, -16f));
            TMP_Text carClassTxt = UILabel("CarClass", rightPanel, "ClassC", 22, FontStyles.Bold, NeonCyan, TextAlignmentOptions.Right);
            Rect(carClassTxt.rectTransform, new Vector2(0.75f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(-24f, -16f));
            TMP_Text ownershipTxt = UILabel("Ownership", rightPanel, "SELECTED", 18, FontStyles.Bold, VoltLime, TextAlignmentOptions.Left);
            Rect(ownershipTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -94f), new Vector2(-24f, -66f));

            UIStatBar(rightPanel, "Speed", "TOP SPEED", -125f, NeonCyan, out Image spdFill, out TMP_Text spdVal);
            UIStatBar(rightPanel, "Accel", "ACCELERATION", -175f, NeonCyan, out Image accFill, out TMP_Text accVal);
            UIStatBar(rightPanel, "Handling", "HANDLING", -225f, NeonCyan, out Image hndFill, out TMP_Text hndVal);
            UIStatBar(rightPanel, "Drift", "DRIFT", -275f, ElectricAmber, out Image drfFill, out TMP_Text drfVal);
            UIStatBar(rightPanel, "Nitro", "NITRO", -325f, HyperMagenta, out Image nitFill, out TMP_Text nitVal);

            // Paint Swatches
            TMP_Text paintHeader = UILabel("PaintHeader", rightPanel, "PAINT COLOR", 17, FontStyles.Bold, CoolSteel, TextAlignmentOptions.Left);
            Rect(paintHeader.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -380f), new Vector2(-24f, -352f));
            Color[] swatchColors =
            {
                Hex("#1E6BFF", 1f), Hex("#FF2A55", 1f), Hex("#FF9E00", 1f),
                Hex("#39FF14", 1f), Hex("#8E24AA", 1f), Hex("#E8EEF5", 1f)
            };
            Button[] paintButtons = new Button[swatchColors.Length];
            for (int i = 0; i < swatchColors.Length; i++)
            {
                RectTransform swRect = UIPanel($"Paint_{i}", rightPanel, swatchColors[i]);
                float x = 24f + i * 76f;
                Rect(swRect, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -432f), new Vector2(x + 62f, -388f));
                paintButtons[i] = swRect.gameObject.AddComponent<Button>();
            }

            // 4 Upgrade Buttons
            Button upgSpd = UIButton("Btn_UpgSpeed", rightPanel, "TOP SPEED [0/5]", CarbonSlate, NeonCyan, PureFrost, 17, out TMP_Text upgSpdLbl);
            Rect(upgSpd.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -502f), new Vector2(-24f, -454f));
            Button upgAcc = UIButton("Btn_UpgAccel", rightPanel, "ACCEL [0/5]", CarbonSlate, NeonCyan, PureFrost, 17, out TMP_Text upgAccLbl);
            Rect(upgAcc.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -560f), new Vector2(-24f, -512f));
            Button upgHnd = UIButton("Btn_UpgHandling", rightPanel, "HANDLING [0/5]", CarbonSlate, NeonCyan, PureFrost, 17, out TMP_Text upgHndLbl);
            Rect(upgHnd.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -618f), new Vector2(-24f, -570f));
            Button upgNit = UIButton("Btn_UpgNitro", rightPanel, "NITRO [0/5]", CarbonSlate, HyperMagenta, PureFrost, 17, out TMP_Text upgNitLbl);
            Rect(upgNit.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -676f), new Vector2(-24f, -628f));

            Button primaryBtn = UIButton("Btn_PrimaryAction", rightPanel, "SELECT CAR", CarbonSlate, VoltLime, PureFrost, 23, out TMP_Text primaryLbl);
            Rect(primaryBtn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(24f, 24f), new Vector2(-24f, 88f));

            // Bottom Left Navigation (Prev / Next / Back)
            Button prevBtn = UIButton("Btn_PrevCar", canvas.transform, "< PREV CAR", CarbonSlate, NeonCyan, PureFrost, 20);
            Rect(prevBtn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(28f, 28f), new Vector2(240f, 92f));
            Button nextBtn = UIButton("Btn_NextCar", canvas.transform, "NEXT CAR >", CarbonSlate, NeonCyan, PureFrost, 20);
            Rect(nextBtn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(256f, 28f), new Vector2(468f, 92f));
            Button backBtn = UIButton("Btn_BackMenu", canvas.transform, "BACK TO MENU", CarbonSlate, CrimsonPulse, PureFrost, 20);
            Rect(backBtn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(484f, 28f), new Vector2(730f, 92f));

            // Purchase Confirm Popup
            RectTransform confirmPopup = UIPanel("ConfirmPurchasePopup", canvas.transform, ObsidianNavy);
            Rect(confirmPopup, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-280f, -150f), new Vector2(280f, 150f));
            BorderLeft(confirmPopup, ElectricAmber, 6f);
            TMP_Text confirmTxt = UILabel("ConfirmText", confirmPopup, "Purchase vehicle?", 22, FontStyles.Normal, PureFrost, TextAlignmentOptions.Center);
            Rect(confirmTxt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(24f, 96f), new Vector2(-24f, -24f));
            Button confirmBuyBtn = UIButton("Btn_ConfirmBuy", confirmPopup, "CONFIRM BUY", CarbonSlate, VoltLime, PureFrost, 20);
            Rect(confirmBuyBtn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0.48f, 0f), new Vector2(24f, 24f), new Vector2(0f, 80f));
            Button cancelBuyBtn = UIButton("Btn_CancelBuy", confirmPopup, "CANCEL", CarbonSlate, CrimsonPulse, PureFrost, 20);
            Rect(cancelBuyBtn.GetComponent<RectTransform>(), new Vector2(0.52f, 0f), new Vector2(1f, 0f), new Vector2(0f, 24f), new Vector2(-24f, 80f));
            confirmPopup.gameObject.SetActive(false);

            GarageUIController uiCtrl = canvas.gameObject.AddComponent<GarageUIController>();
            var so = new SerializedObject(uiCtrl);
            so.FindProperty("garageManager").objectReferenceValue = gm;
            so.FindProperty("creditsText").objectReferenceValue = creditsTxt;
            so.FindProperty("carNameText").objectReferenceValue = carNameTxt;
            so.FindProperty("carClassText").objectReferenceValue = carClassTxt;
            so.FindProperty("ownershipStatusText").objectReferenceValue = ownershipTxt;
            so.FindProperty("speedBarFill").objectReferenceValue = spdFill;
            so.FindProperty("speedValueText").objectReferenceValue = spdVal;
            so.FindProperty("accelBarFill").objectReferenceValue = accFill;
            so.FindProperty("accelValueText").objectReferenceValue = accVal;
            so.FindProperty("handlingBarFill").objectReferenceValue = hndFill;
            so.FindProperty("handlingValueText").objectReferenceValue = hndVal;
            so.FindProperty("driftBarFill").objectReferenceValue = drfFill;
            so.FindProperty("driftValueText").objectReferenceValue = drfVal;
            so.FindProperty("nitroBarFill").objectReferenceValue = nitFill;
            so.FindProperty("nitroValueText").objectReferenceValue = nitVal;
            so.FindProperty("prevCarButton").objectReferenceValue = prevBtn;
            so.FindProperty("nextCarButton").objectReferenceValue = nextBtn;
            so.FindProperty("primaryActionButton").objectReferenceValue = primaryBtn;
            so.FindProperty("primaryActionLabel").objectReferenceValue = primaryLbl;
            so.FindProperty("backToMenuButton").objectReferenceValue = backBtn;
            so.FindProperty("upgradeSpeedButton").objectReferenceValue = upgSpd;
            so.FindProperty("upgradeSpeedLabel").objectReferenceValue = upgSpdLbl;
            so.FindProperty("upgradeAccelButton").objectReferenceValue = upgAcc;
            so.FindProperty("upgradeAccelLabel").objectReferenceValue = upgAccLbl;
            so.FindProperty("upgradeHandlingButton").objectReferenceValue = upgHnd;
            so.FindProperty("upgradeHandlingLabel").objectReferenceValue = upgHndLbl;
            so.FindProperty("upgradeNitroButton").objectReferenceValue = upgNit;
            so.FindProperty("upgradeNitroLabel").objectReferenceValue = upgNitLbl;
            SerializedProperty paintArr = so.FindProperty("paintButtons");
            paintArr.arraySize = paintButtons.Length;
            for (int i = 0; i < paintButtons.Length; i++) paintArr.GetArrayElementAtIndex(i).objectReferenceValue = paintButtons[i];
            so.FindProperty("confirmPopupPanel").objectReferenceValue = confirmPopup.gameObject;
            so.FindProperty("confirmPopupText").objectReferenceValue = confirmTxt;
            so.FindProperty("confirmBuyButton").objectReferenceValue = confirmBuyBtn;
            so.FindProperty("cancelBuyButton").objectReferenceValue = cancelBuyBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        // ==================== 3 DISTINCT RACE TRACK SCENES ====================

        private static void BuildCityRaceScene(
            string scenePath,
            TrackData trackData,
            GameObject vehiclePrefab,
            AIDifficultyConfig[] aiConfigs,
            InputActionAsset inputAsset,
            PhysicsMaterial wallPhysMat)
        {
            // ~2.47 km Grand Prix Urban Night Circuit with collinear North & Pit straights
            var waypoints = new List<Vector3>
            {
                new Vector3(0f, 0f, 0f),
                new Vector3(0f, 0f, 145f),
                new Vector3(0f, 0f, 285f),
                new Vector3(115f, 0f, 410f),
                new Vector3(245f, 0f, 410f),
                new Vector3(375f, 0f, 410f),
                new Vector3(505f, 0f, 410f),
                new Vector3(610f, 0f, 275f),
                new Vector3(540f, 0f, 110f),
                new Vector3(410f, 0f, 45f),
                new Vector3(385f, 0f, -105f),
                new Vector3(465f, 0f, -240f),
                new Vector3(340f, 0f, -355f),
                new Vector3(155f, 0f, -345f),
                new Vector3(15f, 0f, -255f),
                new Vector3(0f, 0f, -135f)
            };

            BuildCompleteTrackScene(
                scenePath, trackData, "track_city", waypoints, 28f,
                Hex("#070B14", 1f), "#1B2230", "#101622", NeonCyan,
                vehiclePrefab, aiConfigs, inputAsset, wallPhysMat,
                hasOcean: false, hasElevationProps: false,
                rampSpecs: new[]
                {
                    (0, RampType.Flat, 1),
                    (4, RampType.BarrelRoll, 1)
                });
        }

        private static void BuildCoastalRaceScene(
            string scenePath,
            TrackData trackData,
            GameObject vehiclePrefab,
            AIDifficultyConfig[] aiConfigs,
            InputActionAsset inputAsset,
            PhysicsMaterial wallPhysMat)
        {
            // ~2.63 km high-speed oceanfront international Grand Prix circuit with collinear North & Pit straights
            var waypoints = new List<Vector3>
            {
                new Vector3(0f, 0f, 0f),
                new Vector3(0f, 0f, 150f),
                new Vector3(0f, 0f, 295f),
                new Vector3(120f, 0f, 465f),
                new Vector3(260f, 0f, 465f),
                new Vector3(400f, 0f, 465f),
                new Vector3(540f, 0f, 465f),
                new Vector3(650f, 0f, 340f),
                new Vector3(655f, 0f, 175f),
                new Vector3(585f, 0f, 20f),
                new Vector3(465f, 0f, -95f),
                new Vector3(520f, 0f, -250f),
                new Vector3(395f, 0f, -370f),
                new Vector3(210f, 0f, -375f),
                new Vector3(45f, 0f, -280f),
                new Vector3(0f, 0f, -145f)
            };

            BuildCompleteTrackScene(
                scenePath, trackData, "track_coastal", waypoints, 30f,
                Hex("#1A2E4C", 1f), "#323A46", "#8B7D6B", ElectricAmber,
                vehiclePrefab, aiConfigs, inputAsset, wallPhysMat,
                hasOcean: true, hasElevationProps: false,
                rampSpecs: new[]
                {
                    (0, RampType.Flat, 1),
                    (4, RampType.BarrelRoll, 1)
                });
        }

        private static void BuildMountainRaceScene(
            string scenePath,
            TrackData trackData,
            GameObject vehiclePrefab,
            AIDifficultyConfig[] aiConfigs,
            InputActionAsset inputAsset,
            PhysicsMaterial wallPhysMat)
        {
            // ~2.42 km Alpine Grand Prix circuit with flat Pit Straight, uphill climb & collinear Summit Back Straight
            var waypoints = new List<Vector3>
            {
                new Vector3(0f, 0f, 0f),
                new Vector3(0f, 0f, 145f),
                new Vector3(0f, 0f, 280f),
                new Vector3(125f, 16f, 430f),
                new Vector3(265f, 20f, 430f),
                new Vector3(405f, 20f, 430f),
                new Vector3(545f, 20f, 430f),
                new Vector3(645f, 15f, 280f),
                new Vector3(580f, 11f, 105f),
                new Vector3(445f, 8f, 25f),
                new Vector3(470f, 5f, -135f),
                new Vector3(360f, 2f, -285f),
                new Vector3(185f, 0f, -330f),
                new Vector3(30f, 0f, -255f),
                new Vector3(0f, 0f, -140f)
            };

            BuildCompleteTrackScene(
                scenePath, trackData, "track_mountain", waypoints, 28f,
                Hex("#1B1429", 1f), "#2A2B36", "#453F52", HyperMagenta,
                vehiclePrefab, aiConfigs, inputAsset, wallPhysMat,
                hasOcean: false, hasElevationProps: true,
                rampSpecs: new[]
                {
                    (0, RampType.Flat, 1),
                    (4, RampType.BarrelRoll, 1)
                });
        }

        private static void BuildCompleteTrackScene(
            string scenePath,
            TrackData trackData,
            string trackSlug,
            List<Vector3> waypoints,
            float roadWidth,
            Color skyColor,
            string roadHex,
            string propHex,
            Color accentColor,
            GameObject vehiclePrefab,
            AIDifficultyConfig[] aiConfigs,
            InputActionAsset inputAsset,
            PhysicsMaterial wallPhysMat,
            bool hasOcean,
            bool hasElevationProps,
            (int segIndex, RampType type, int rollDir)[] rampSpecs)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            int groundLayer = LayerMask.NameToLayer("TrackGround");
            if (groundLayer < 0) groundLayer = 0;
            int wallLayer = LayerMask.NameToLayer("TrackWall");
            if (wallLayer < 0) wallLayer = 0;
            int triggerLayer = LayerMask.NameToLayer("TriggerZone");
            if (triggerLayer < 0) triggerLayer = 2;

            string skyPath = hasOcean ? DaySkyboxPath : (hasElevationProps ? MountainSkyboxPath : NightSkyboxPath);
            Material skyMat = AssetDatabase.LoadAssetAtPath<Material>(skyPath);

            Camera mainCam = CreateCam("MainCamera", skyColor, skyMat);
            mainCam.farClipPlane = 2400f;
            mainCam.gameObject.AddComponent<CinemachineBrain>();

            float sunPitch = hasOcean ? 26f : (hasElevationProps ? 36f : 32f);
            float sunIntensity = hasOcean ? 1.75f : (hasElevationProps ? 1.50f : 1.15f);
            Color sunColor = hasOcean ? new Color(1.0f, 0.90f, 0.74f) : (hasElevationProps ? new Color(0.95f, 0.92f, 1.0f) : new Color(0.75f, 0.86f, 1.0f));
            CreateLight(sunPitch, -34f, sunIntensity, sunColor);
            CreateInputEventSystem(inputAsset);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(skyColor, Color.white, 0.30f) * 0.90f;
            RenderSettings.ambientEquatorColor = Color.Lerp(skyColor, accentColor, 0.12f) * 0.68f;
            RenderSettings.ambientGroundColor = new Color(0.14f, 0.16f, 0.20f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = skyColor;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 420f;
            RenderSettings.fogEndDistance = 1650f;

            string trackId = !string.IsNullOrWhiteSpace(trackSlug)
                ? trackSlug
                : (trackData != null && !string.IsNullOrWhiteSpace(trackData.TrackId) ? trackData.TrackId : "track");
            CreateGlobalVolume($"{VolumesDir}/VOL_{trackId}.asset", isShowroom: false, attachRacePostController: true);

            EnsureProceduralTrackTextures(
                out Texture2D roadTex,
                out Texture2D curbTex,
                out Texture2D wallTex,
                out Texture2D cityTex,
                out Texture2D rampTex,
                out Texture2D grassRunoffTex,
                out Texture2D streetRunoffTex,
                out Texture2D grassFieldTex,
                out Texture2D checkeredTex);

            Color roadTint = hasOcean ? new Color(0.96f, 0.97f, 1.0f) : (hasElevationProps ? new Color(0.92f, 0.93f, 0.98f) : new Color(0.84f, 0.88f, 0.94f));
            Material roadMat = CreateOrUpdateTexturedLitMat($"{MaterialsDir}/MAT_{trackId}_Road.mat", roadTint, roadTex, 0.04f, 0.42f, false, 0f, Vector2.one);
            Material wallMat = CreateOrUpdateTexturedLitMat($"{MaterialsDir}/MAT_{trackId}_Wall.mat", Color.white, wallTex, 0.25f, 0.56f, false, 0f, Vector2.one);
            Material curbMat = CreateOrUpdateTexturedLitMat($"{MaterialsDir}/MAT_{trackId}_Curb.mat", Color.white, curbTex, 0.05f, 0.58f, true, 0.22f, Vector2.one);
            Material runoffMat = (hasElevationProps || hasOcean)
                ? CreateOrUpdateTexturedLitMat($"{MaterialsDir}/MAT_{trackId}_Runoff.mat", Color.white, grassRunoffTex, 0.02f, 0.24f, false, 0f, Vector2.one)
                : CreateOrUpdateTexturedLitMat($"{MaterialsDir}/MAT_{trackId}_Runoff.mat", Color.white, streetRunoffTex, 0.06f, 0.45f, false, 0f, Vector2.one);
            Material rampMat = CreateOrUpdateTexturedLitMat($"{MaterialsDir}/MAT_{trackId}_Ramp.mat", Color.white, rampTex, 0.15f, 0.78f, true, 0.85f, new Vector2(1f, 2f));
            Material accentMat = CreateLitMat($"{MaterialsDir}/MAT_{trackId}_Accent.mat", "#" + ColorUtility.ToHtmlStringRGB(accentColor), 0.15f, 0.88f, true);
            Material whiteLaneMat = CreateLitMat($"{MaterialsDir}/MAT_{trackId}_LaneWhite.mat", "#F2F5FA", 0.0f, 0.65f, false);
            Material checkeredMat = CreateOrUpdateTexturedLitMat($"{MaterialsDir}/MAT_{trackId}_Checkered.mat", Color.white, checkeredTex, 0.02f, 0.55f, false, 0f, new Vector2(6f, 1f));
            Material propMat = (!hasOcean && !hasElevationProps)
                ? CreateOrUpdateTexturedLitMat($"{MaterialsDir}/MAT_{trackId}_Prop.mat", Color.white, cityTex, 0.15f, 0.58f, true, 0.45f, new Vector2(2f, 4f))
                : CreateLitMat($"{MaterialsDir}/MAT_{trackId}_Prop.mat", propHex, 0.18f, 0.48f, false);
            Material blueBottleMat = CreateLitMat($"{MaterialsDir}/MAT_NitroBottle_Blue.mat", "#00E5FF", 0.2f, 0.92f, true);
            Material goldBottleMat = CreateLitMat($"{MaterialsDir}/MAT_NitroBottle_Gold.mat", "#FFB300", 0.35f, 0.95f, true);

            // 1. Sample ultra-smooth closed-loop Catmull-Rom spline (252-270 pts across 2.27-2.54 km GP circuits)
            const int subSteps = 18;
            List<Vector3> smoothPts = SampleClosedCatmullRom(waypoints, subSteps);
            int smoothCount = smoothPts.Count;

            var trackRoot = new GameObject("TrackRoot");
            TrackWaypointPath pathComp = trackRoot.AddComponent<TrackWaypointPath>();
            pathComp.SetWaypoints(smoothPts, roadWidth * 0.5f + 2.5f);

            // Vast surrounding stadium landscape / ocean below all track embankments
            GameObject baseFloor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            baseFloor.name = hasOcean ? "Ocean_Water" : "Terrain_Base";
            baseFloor.layer = groundLayer;
            baseFloor.transform.SetParent(trackRoot.transform, false);
            baseFloor.transform.position = new Vector3(280f, -3.5f, 60f);
            baseFloor.transform.localScale = new Vector3(2800f, 1f, 2800f);
            baseFloor.GetComponent<Renderer>().sharedMaterial = hasOcean
                ? CreateLitMat($"{MaterialsDir}/MAT_CoastalOcean.mat", "#0E4D7A", 0.22f, 0.90f, false)
                : (hasElevationProps
                    ? CreateOrUpdateTexturedLitMat($"{MaterialsDir}/MAT_{trackId}_Ground.mat", new Color(0.90f, 0.94f, 0.88f), grassFieldTex, 0.02f, 0.22f, false, 0f, new Vector2(90f, 90f))
                    : CreateLitMat($"{MaterialsDir}/MAT_{trackId}_Ground.mat", "#121722", 0.05f, 0.30f, false));

            // 2. Build continuous Grand Prix Road, Gravel/Grass Runoff, FIA Rumble Curbs & Low-Profile Guardrails
            BuildTrackRibbonMeshes(
                trackRoot.transform,
                trackId,
                smoothPts,
                roadWidth,
                groundLayer,
                wallLayer,
                roadMat,
                runoffMat,
                wallMat,
                curbMat,
                wallPhysMat);

            // 3. Decorate with BEDRILL overhead Finish Gantry, Pit Complex, Grandstands, Sector Arches & Braking Markers
            bool hasBedrillArches = DecorateTrackWithBedrillAssets(trackRoot.transform, smoothPts, waypoints, subSteps, pathComp, roadWidth, accentMat, whiteLaneMat);

            // 4. Place distant landmarks, Nitro pickups, ramps & checkpoints along the GP spline
            var checkpoints = new CheckpointTrigger[waypoints.Count];
            var rampsBuilt = new HashSet<int>();
            if (rampSpecs != null)
            {
                for (int r = 0; r < rampSpecs.Length; r++) rampsBuilt.Add(rampSpecs[r].segIndex);
            }

            for (int i = 0; i < waypoints.Count; i++)
            {
                int baseSmoothIdx = (i * subSteps) % smoothCount;
                int midSmoothIdx = (baseSmoothIdx + subSteps / 2) % smoothCount;

                Vector3 mid = smoothPts[midSmoothIdx];
                Vector3 midTan = pathComp.GetTangent(midSmoothIdx);
                Quaternion rot = Quaternion.LookRotation(midTan, Vector3.up);
                Vector3 right = Vector3.Cross(Vector3.up, midTan).normalized;

                // Distant scenic landmarks pushed far outside runoff & barriers (clearance-checked against whole loop)
                SpawnTrackProps(trackRoot.transform, i, smoothPts, mid, right, rot, roadWidth, propMat, accentMat, whiteLaneMat, hasOcean, hasElevationProps);
                if (!hasBedrillArches && i > 0 && i % 4 == 0)
                {
                    CreateArch(trackRoot.transform, mid, rot, roadWidth, accentMat);
                }

                // Collectible Asphalt 9-style Nitro Bottles
                if (i >= 1)
                {
                    bool spawnGold = rampsBuilt.Contains(i) || i % 4 == 0;
                    float laneShift = spawnGold ? (i % 2 == 0 ? 5.0f : -5.0f) : (i % 2 == 0 ? -3.8f : 3.8f);
                    Vector3 pickupPos = mid + right * laneShift + Vector3.up * 1.15f;
                    SpawnNitroPickupBottle(
                        trackRoot.transform,
                        $"NitroPickup_{i:00}",
                        pickupPos,
                        spawnGold,
                        triggerLayer,
                        spawnGold ? goldBottleMat : blueBottleMat);
                }

                // Stunt Ramps seated strictly on verified dead-straightaways (never on corners!)
                if (rampsBuilt.Contains(i) && IsSafeStraightForRamp(smoothPts, midSmoothIdx))
                {
                    foreach (var spec in rampSpecs)
                    {
                        if (spec.segIndex == i)
                        {
                            BuildStuntRamp(trackRoot.transform, mid + right * (spec.type == RampType.BarrelRoll ? 1.8f : -1.8f), rot, spec.type, spec.rollDir, groundLayer, triggerLayer, rampMat);
                        }
                    }
                }

                // Sequential Checkpoints covering full asphalt + runoff width
                int cpOrder = (i == 0) ? (waypoints.Count - 1) : (i - 1);
                Vector3 cpForward = pathComp.GetTangent(baseSmoothIdx);
                Quaternion cpRot = Quaternion.LookRotation(new Vector3(cpForward.x, 0f, cpForward.z).normalized, Vector3.up);
                var cpGo = new GameObject($"Checkpoint_{cpOrder:00}");
                cpGo.layer = triggerLayer;
                cpGo.transform.SetParent(trackRoot.transform, false);
                cpGo.transform.position = smoothPts[baseSmoothIdx] + Vector3.up * 4.5f;
                cpGo.transform.rotation = cpRot;
                BoxCollider cpCol = cpGo.AddComponent<BoxCollider>();
                cpCol.isTrigger = true;
                cpCol.size = new Vector3(roadWidth + 16f, 11f, 6f);
                CheckpointTrigger cpTrigger = cpGo.AddComponent<CheckpointTrigger>();
                cpTrigger.Configure(cpOrder);
                checkpoints[cpOrder] = cpTrigger;

                if (i == 0)
                {
                    CreateVisualBox("StartFinishLine", trackRoot.transform, smoothPts[0] + Vector3.up * 0.035f, cpRot, new Vector3(roadWidth, 0.04f, 3.2f), checkeredMat);
                    if (!hasBedrillArches)
                    {
                        CreateArch(trackRoot.transform, smoothPts[0], cpRot, roadWidth, accentMat);
                    }
                }
            }

            // 5. 6 Staggered F1 Starting Grid Slots with >=5.2m spacing (zero bumper collision!) + painted grid boxes
            Transform[] gridSlots = new Transform[6];
            for (int s = 0; s < 6; s++)
            {
                var slotGo = new GameObject($"StartGrid_{s}");
                slotGo.transform.SetParent(trackRoot.transform, false);

                float distBack = 10.0f + s * 5.2f;
                SamplePointAtDistanceBehindStart(smoothPts, distBack, out Vector3 pt, out Vector3 tan);
                Quaternion slotRot = Quaternion.LookRotation(tan, Vector3.up);
                Vector3 right = Vector3.Cross(Vector3.up, tan).normalized;

                float lat = (s % 2 == 0) ? -4.2f : 4.2f;
                Vector3 slotPos = pt + right * lat;
                slotGo.transform.position = slotPos + Vector3.up * 0.14f;
                slotGo.transform.rotation = slotRot;
                gridSlots[s] = slotGo.transform;

                // Crisp painted white F1 grid bracket flush on the tarmac
                Vector3 fwd = slotRot * Vector3.forward;
                CreateVisualBox($"GridBox_{s}_Front", trackRoot.transform, slotPos + fwd * 2.35f + Vector3.up * 0.028f, slotRot, new Vector3(2.8f, 0.02f, 0.22f), whiteLaneMat);
                CreateVisualBox($"GridBox_{s}_SideL", trackRoot.transform, slotPos - right * 1.3f + fwd * 1.35f + Vector3.up * 0.028f, slotRot, new Vector3(0.20f, 0.02f, 2.1f), whiteLaneMat);
                CreateVisualBox($"GridBox_{s}_SideR", trackRoot.transform, slotPos + right * 1.3f + fwd * 1.35f + Vector3.up * 0.028f, slotRot, new Vector3(0.20f, 0.02f, 2.1f), whiteLaneMat);
            }

            TrackManager trackMgr = trackRoot.AddComponent<TrackManager>();
            trackMgr.Configure(trackData, pathComp, checkpoints, gridSlots);

            // Cinemachine Chase Camera Rig
            var camRigGo = new GameObject("ChaseCameraRig");
            ChaseCameraController chaseCam = camRigGo.AddComponent<ChaseCameraController>();

            // Race Manager
            var raceMgrGo = new GameObject("RaceManager");
            RaceManager raceMgr = raceMgrGo.AddComponent<RaceManager>();
            raceMgr.Configure(trackMgr, chaseCam, vehiclePrefab, aiConfigs);

            // Race UI Canvas (HUD + Pause + Settings + Results)
            BuildRaceUICanvas(raceMgr, accentColor);

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void SamplePointAtDistanceBehindStart(
            List<Vector3> pts,
            float metersBack,
            out Vector3 pos,
            out Vector3 tangent)
        {
            int n = pts.Count;
            pos = pts[0];
            tangent = (pts[1] - pts[0]).normalized;
            float remaining = Mathf.Max(0f, metersBack);

            int curr = 0;
            for (int safety = 0; safety < n; safety++)
            {
                int prev = (curr - 1 + n) % n;
                Vector3 a = pts[curr];
                Vector3 b = pts[prev];
                float segLen = Vector3.Distance(a, b);
                if (segLen >= remaining && segLen > 0.001f)
                {
                    float frac = remaining / segLen;
                    pos = Vector3.Lerp(a, b, frac);
                    tangent = (a - b).normalized;
                    return;
                }

                remaining -= segLen;
                curr = prev;
            }
        }

        private static bool IsSafeStraightForRamp(List<Vector3> pts, int midIdx, float lookAheadMeters = 85f, float maxTurnDeg = 9f)
        {
            if (pts == null || pts.Count < 6) return false;
            int n = pts.Count;
            Vector3 d0 = pts[(midIdx + 1) % n] - pts[midIdx];
            d0.y = 0f;
            if (d0.sqrMagnitude < 0.001f) return false;
            d0.Normalize();

            // Check backwards ~25m and forwards ~lookAheadMeters so takeoff & landing stay dead straight
            float accum = 0f;
            for (int k = 1; k < n && accum < lookAheadMeters; k++)
            {
                int i0 = (midIdx + k) % n;
                int i1 = (midIdx + k + 1) % n;
                Vector3 dk = pts[i1] - pts[i0];
                float stepLen = dk.magnitude;
                dk.y = 0f;
                if (dk.sqrMagnitude > 0.001f && Vector3.Angle(d0, dk.normalized) > maxTurnDeg)
                {
                    return false;
                }

                accum += stepLen;
            }

            float backAccum = 0f;
            for (int k = 1; k < n && backAccum < 25f; k++)
            {
                int i0 = (midIdx - k + n) % n;
                int i1 = (midIdx - k + 1 + n) % n;
                Vector3 dk = pts[i1] - pts[i0];
                float stepLen = dk.magnitude;
                dk.y = 0f;
                if (dk.sqrMagnitude > 0.001f && Vector3.Angle(d0, dk.normalized) > maxTurnDeg)
                {
                    return false;
                }

                backAccum += stepLen;
            }

            return true;
        }

        private static bool IsClearOfTrack(List<Vector3> pts, Vector3 pos, float minClearanceMeters)
        {
            if (pts == null) return true;
            float minSq = minClearanceMeters * minClearanceMeters;
            for (int i = 0; i < pts.Count; i++)
            {
                float dx = pos.x - pts[i].x;
                float dz = pos.z - pts[i].z;
                if (dx * dx + dz * dz < minSq)
                {
                    return false;
                }
            }

            return true;
        }

        private static void SpawnTrackProps(
            Transform parent,
            int segIdx,
            List<Vector3> smoothPts,
            Vector3 mid,
            Vector3 right,
            Quaternion rot,
            float roadWidth,
            Material propMat,
            Material accentMat,
            Material whiteGlowMat,
            bool hasOcean,
            bool hasElevationProps)
        {
            float halfW = roadWidth * 0.5f;
            if (!hasOcean && !hasElevationProps)
            {
                // Distant illuminated skyline towers pushed far back outside the circuit perimeter
                float hL = 55f + (segIdx % 3) * 26f;
                float hR = 48f + (segIdx % 2) * 32f;
                float distL = halfW + 66f + (segIdx % 3) * 14f;
                float distR = halfW + 72f + (segIdx % 2) * 16f;
                Vector3 posL = mid - right * distL + Vector3.up * (hL * 0.5f);
                Vector3 posR = mid + right * distR + Vector3.up * (hR * 0.5f);
                if (IsClearOfTrack(smoothPts, posL, 58f))
                {
                    CreateVisualBox($"CityTower_L_{segIdx}", parent, posL, rot, new Vector3(24f, hL, 28f), propMat);
                    CreateVisualBox($"CityTowerTrim_L_{segIdx}", parent, posL + right * 12.2f + Vector3.up * (hL * 0.5f - 5f), rot, new Vector3(0.5f, 1.5f, 24f), whiteGlowMat);
                }

                if (IsClearOfTrack(smoothPts, posR, 58f))
                {
                    CreateVisualBox($"CityTower_R_{segIdx}", parent, posR, rot, new Vector3(24f, hR, 28f), propMat);
                }

                Vector3 beaconPos = mid - right * (halfW + 11f) + Vector3.up * 8f;
                if (IsClearOfTrack(smoothPts, beaconPos, halfW + 9f))
                {
                    CreateVisualBox($"CityBeacon_L_{segIdx}", parent, beaconPos, rot, new Vector3(0.45f, 16f, 0.45f), accentMat);
                }
            }
            else if (hasOcean)
            {
                // Distant sunlit coastal cliffs on inland left, open ocean beacons on right
                float cliffDist = halfW + 68f + (segIdx % 3) * 14f;
                float cliffH = 28f + (segIdx % 3) * 12f;
                Vector3 cliffPos = mid - right * cliffDist + Vector3.up * (cliffH * 0.45f);
                if (IsClearOfTrack(smoothPts, cliffPos, 58f))
                {
                    CreateVisualBox($"CoastCliff_{segIdx}", parent, cliffPos, rot * Quaternion.Euler(0f, 14f, 0f), new Vector3(34f, cliffH, 48f), propMat);
                }

                Vector3 beaconPos = mid + right * (halfW + 22f);
                if (IsClearOfTrack(smoothPts, beaconPos, halfW + 18f))
                {
                    CreateVisualBox($"CoastBeacon_{segIdx}", parent, beaconPos + Vector3.up * 5.5f, rot, new Vector3(0.75f, 11f, 0.75f), accentMat);
                    CreateVisualBox($"CoastBeaconTop_{segIdx}", parent, beaconPos + Vector3.up * 11.2f, rot, new Vector3(2.2f, 0.6f, 2.2f), whiteGlowMat);
                }
            }
            else
            {
                // Distant snow-capped Alpine peaks (tapered pyramids, >=64m clear of entire track loop) + cone evergreen trees
                Material pineTrunkMat = CreateLitMat($"{MaterialsDir}/MAT_Alpine_Trunk.mat", "#4E342E", 0.05f, 0.25f, false);
                Material pineLeafMat = CreateLitMat($"{MaterialsDir}/MAT_Alpine_Pine.mat", "#1E5631", 0.02f, 0.25f, false);
                Material mountainRockMat = CreateLitMat($"{MaterialsDir}/MAT_Alpine_Rock.mat", "#6E7A8E", 0.05f, 0.30f, false);
                if (mountainRockMat != null && mountainRockMat.HasProperty("_BaseColor"))
                {
                    mountainRockMat.SetColor("_BaseColor", Hex("#6E7A8E", 1f));
                    EditorUtility.SetDirty(mountainRockMat);
                }

                Material snowCapMat = CreateLitMat($"{MaterialsDir}/MAT_Alpine_Snow.mat", "#EDF3FA", 0.02f, 0.48f, false);
                Mesh peakMesh = GetOrCreatePyramidMesh();
                Mesh coneMesh = GetOrCreateConeMesh();

                float peakDistL = halfW + 84f + (segIdx % 3) * 18f;
                float peakDistR = halfW + 90f + (segIdx % 2) * 20f;
                if (segIdx % 2 == 0)
                {
                    float hL = 38f + (segIdx % 3) * 14f;
                    Vector3 basePos = mid - right * peakDistL;
                    basePos.y = -4.5f;
                    if (IsClearOfTrack(smoothPts, basePos, 66f))
                    {
                        CreateVisualMeshObject($"AlpinePeakBase_L_{segIdx}", parent, peakMesh, basePos, rot * Quaternion.Euler(0f, 18f, 0f), new Vector3(44f, hL, 48f), mountainRockMat);
                        CreateVisualMeshObject($"AlpineSnow_L_{segIdx}", parent, peakMesh, basePos + Vector3.up * (hL * 0.56f), rot * Quaternion.Euler(0f, 18f, 0f), new Vector3(20f, hL * 0.46f, 22f), snowCapMat);
                    }
                }
                else
                {
                    float hR = 36f + (segIdx % 2) * 16f;
                    Vector3 basePos = mid + right * peakDistR;
                    basePos.y = -4.5f;
                    if (IsClearOfTrack(smoothPts, basePos, 66f))
                    {
                        CreateVisualMeshObject($"AlpinePeakBase_R_{segIdx}", parent, peakMesh, basePos, rot * Quaternion.Euler(0f, -15f, 0f), new Vector3(44f, hR, 48f), mountainRockMat);
                        CreateVisualMeshObject($"AlpineSnow_R_{segIdx}", parent, peakMesh, basePos + Vector3.up * (hR * 0.56f), rot * Quaternion.Euler(0f, -15f, 0f), new Vector3(20f, hR * 0.46f, 22f), snowCapMat);
                    }
                }

                // Stylized evergreen cone trees placed cleanly outside guardrails & away from Start/Finish pit straight
                for (int t = -1; t <= 1; t += 2)
                {
                    float treeLat = t * (halfW + 15f + (segIdx % 3) * 6f);
                    Vector3 treePos = mid + right * treeLat + Vector3.up * (-1.2f);
                    if (segIdx == 0 || (Mathf.Abs(treePos.x) < 55f && treePos.z > -120f && treePos.z < 120f))
                    {
                        continue;
                    }

                    if (IsClearOfTrack(smoothPts, treePos, halfW + 11f))
                    {
                        SpawnStylizedPineTree($"AlpinePine_{segIdx}_{t}", parent, treePos, trunkMat: pineTrunkMat, leafMat: pineLeafMat, coneMesh: coneMesh, scale: 1.0f + (segIdx % 3) * 0.22f);
                    }
                }
            }
        }

        private static void SpawnStylizedPineTree(string name, Transform parent, Vector3 basePos, Material trunkMat, Material leafMat, Mesh coneMesh, float scale)
        {
            var tree = new GameObject(name);
            tree.transform.SetParent(parent, false);
            tree.transform.position = basePos;
            tree.transform.localScale = Vector3.one * scale;

            CreateVisualPrimitive("Trunk", PrimitiveType.Cylinder, tree.transform, new Vector3(0f, 1.4f, 0f), new Vector3(0.48f, 1.4f, 0.48f), trunkMat);
            CreateVisualMeshObject("Tier1", tree.transform, coneMesh, new Vector3(0f, 2.0f, 0f), Quaternion.identity, new Vector3(3.6f, 3.0f, 3.6f), leafMat, useLocalSpace: true);
            CreateVisualMeshObject("Tier2", tree.transform, coneMesh, new Vector3(0f, 3.8f, 0f), Quaternion.identity, new Vector3(2.7f, 2.7f, 2.7f), leafMat, useLocalSpace: true);
            CreateVisualMeshObject("Tier3", tree.transform, coneMesh, new Vector3(0f, 5.4f, 0f), Quaternion.identity, new Vector3(1.8f, 2.4f, 1.8f), leafMat, useLocalSpace: true);
        }

        private static GameObject CreateVisualMeshObject(string name, Transform parent, Mesh mesh, Vector3 pos, Quaternion rot, Vector3 scale, Material mat, bool useLocalSpace = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            if (useLocalSpace)
            {
                go.transform.localPosition = pos;
                go.transform.localRotation = rot;
            }
            else
            {
                go.transform.SetPositionAndRotation(pos, rot);
            }
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            Renderer r = go.AddComponent<MeshRenderer>();
            if (mat != null) r.sharedMaterial = mat;
            return go;
        }

        private static Mesh GetOrCreatePyramidMesh()
        {
            return GetOrCreateRadialPeakMesh($"{TrackMeshesDir}/MESH_Prop_AlpinePeak.asset", "MESH_Prop_AlpinePeak", 6, 1.0f);
        }

        private static Mesh GetOrCreateConeMesh()
        {
            return GetOrCreateRadialPeakMesh($"{TrackMeshesDir}/MESH_Prop_PineCone.asset", "MESH_Prop_PineCone", 8, 0.5f);
        }

        private static Mesh GetOrCreateRadialPeakMesh(string assetPath, string meshName, int sides, float radius)
        {
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing != null) return existing;

            var verts = new List<Vector3>(sides * 6);
            var norms = new List<Vector3>(sides * 6);
            var uvs = new List<Vector2>(sides * 6);
            var tris = new List<int>(sides * 6);

            Vector3 apex = new Vector3(0f, 1f, 0f);
            Vector3 centerBot = Vector3.zero;

            for (int i = 0; i < sides; i++)
            {
                float a0 = (i / (float)sides) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)sides) * Mathf.PI * 2f;
                Vector3 v0 = new Vector3(Mathf.Cos(a0) * radius, 0f, Mathf.Sin(a0) * radius);
                Vector3 v1 = new Vector3(Mathf.Cos(a1) * radius, 0f, Mathf.Sin(a1) * radius);

                Vector3 sideNorm = Vector3.Cross(apex - v0, v1 - v0).normalized;
                int sIdx = verts.Count;
                verts.Add(v0); verts.Add(apex); verts.Add(v1);
                norms.Add(sideNorm); norms.Add(sideNorm); norms.Add(sideNorm);
                uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(0.5f, 1f)); uvs.Add(new Vector2(1f, 0f));
                tris.Add(sIdx); tris.Add(sIdx + 1); tris.Add(sIdx + 2);

                int bIdx = verts.Count;
                verts.Add(centerBot); verts.Add(v0); verts.Add(v1);
                norms.Add(Vector3.down); norms.Add(Vector3.down); norms.Add(Vector3.down);
                uvs.Add(new Vector2(0.5f, 0.5f)); uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(1f, 0f));
                tris.Add(bIdx); tris.Add(bIdx + 1); tris.Add(bIdx + 2);
            }

            return CreateAndSaveMesh(assetPath, meshName, verts, norms, uvs, tris);
        }

        private static void BuildStuntRamp(
            Transform parent,
            Vector3 pos,
            Quaternion rot,
            RampType rampType,
            int rollDir,
            int groundLayer,
            int triggerLayer,
            Material rampMat)
        {
            var rampRoot = new GameObject($"Ramp_{rampType}");
            rampRoot.transform.SetParent(parent, false);
            rampRoot.transform.position = pos;
            rampRoot.transform.rotation = rot;

            float tiltZ = rampType == RampType.BarrelRoll ? (rollDir >= 0 ? -4.5f : 4.5f) : 0f;
            GameObject deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
            deck.name = "RampMesh";
            deck.layer = groundLayer;
            deck.transform.SetParent(rampRoot.transform, false);
            deck.transform.localPosition = new Vector3(0f, 0.36f, 0f);
            deck.transform.localRotation = Quaternion.Euler(-6.5f, 0f, tiltZ);
            deck.transform.localScale = new Vector3(5.6f, 0.35f, 12.5f);
            deck.GetComponent<Renderer>().sharedMaterial = rampMat;

            var trigGo = new GameObject("RampTrigger");
            trigGo.layer = triggerLayer;
            trigGo.transform.SetParent(rampRoot.transform, false);
            trigGo.transform.localPosition = new Vector3(0f, 1.5f, 4.4f);
            BoxCollider bc = trigGo.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = new Vector3(5.8f, 2.6f, 3.6f);
            RampTrigger rt = trigGo.AddComponent<RampTrigger>();
            float fwdBoost = rampType == RampType.BarrelRoll ? 6.0f : 5.5f;
            float upSpeed = rampType == RampType.BarrelRoll ? 6.2f : 4.6f;
            rt.Configure(rampType, fwdBoost, upSpeed, rollDir);
        }

        private static void BuildRaceUICanvas(RaceManager raceMgr, Color accentColor)
        {
            Canvas canvas = CreateCanvas("RaceUI_Canvas", null);

            // 1. Speed Lines Overlay
            RectTransform linesRect = UIPanel("SpeedLinesOverlay", canvas.transform, new Color(accentColor.r, accentColor.g, accentColor.b, 0f));
            Stretch(linesRect);
            Image linesImg = linesRect.GetComponent<Image>();
            linesImg.raycastTarget = false;

            // 2. HUD Root
            RectTransform hudRoot = UIPanel("RaceHUDRoot", canvas.transform, Color.clear);
            Stretch(hudRoot);

            // Top-Left: Position & Lap
            RectTransform posCard = UIPanel("PosLapCard", hudRoot, ObsidianNavy);
            Rect(posCard, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -124f), new Vector2(310f, -24f));
            BorderLeft(posCard, accentColor, 5f);
            TMP_Text posTxt = UILabel("PosText", posCard, "POS 1 / 4", 30, FontStyles.Bold | FontStyles.Italic, PureFrost, TextAlignmentOptions.Left);
            Rect(posTxt.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 1f), new Vector2(18f, 0f), new Vector2(-12f, -6f));
            TMP_Text lapTxt = UILabel("LapText", posCard, "LAP 1 / 2", 20, FontStyles.Bold, NeonCyan, TextAlignmentOptions.Left);
            Rect(lapTxt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.5f), new Vector2(18f, 6f), new Vector2(-12f, 0f));

            // Top-Right: Timer & Elimination
            RectTransform timerCard = UIPanel("TimerCard", hudRoot, ObsidianNavy);
            Rect(timerCard, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-330f, -124f), new Vector2(-24f, -24f));
            BorderLeft(timerCard, ElectricAmber, 5f);
            TMP_Text timerTxt = UILabel("TimerText", timerCard, "00:00.00", 30, FontStyles.Bold, PureFrost, TextAlignmentOptions.Right);
            Rect(timerTxt.rectTransform, new Vector2(0f, 0.45f), new Vector2(1f, 1f), new Vector2(12f, 0f), new Vector2(-18f, -6f));
            TMP_Text elimTxt = UILabel("ElimTimerText", timerCard, "ELIM IN 25.0s", 19, FontStyles.Bold, CrimsonPulse, TextAlignmentOptions.Right);
            Rect(elimTxt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.45f), new Vector2(12f, 6f), new Vector2(-18f, 0f));
            elimTxt.gameObject.SetActive(false);

            // Center Countdown & Callouts
            TMP_Text countdownTxt = UILabel("CountdownText", hudRoot, "", 96, FontStyles.Bold | FontStyles.Italic, NeonCyan, TextAlignmentOptions.Center);
            Rect(countdownTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-260f, 20f), new Vector2(260f, 160f));
            TMP_Text calloutTxt = UILabel("CalloutText", hudRoot, "", 34, FontStyles.Bold | FontStyles.Italic, NeonCyan, TextAlignmentOptions.Center);
            Rect(calloutTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-420f, -160f), new Vector2(420f, -90f));
            TMP_Text driftTxt = UILabel("DriftFeedbackText", hudRoot, "DRIFTING", 24, FontStyles.Bold | FontStyles.Italic, ElectricAmber, TextAlignmentOptions.Center);
            Rect(driftTxt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-280f, 128f), new Vector2(280f, 174f));

            RectTransform wrongBanner = UIPanel("WrongWayBanner", hudRoot, new Color(1f, 0.16f, 0.33f, 0.88f));
            Rect(wrongBanner, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-220f, 120f), new Vector2(220f, 185f));
            TMP_Text wwTxt = UILabel("WWText", wrongBanner, "WRONG WAY!", 32, FontStyles.Bold, PureFrost, TextAlignmentOptions.Center);
            Stretch(wwTxt.rectTransform);
            wrongBanner.gameObject.SetActive(false);

            // Bottom-Left: Nitro Meter + Blue Perfect Window
            RectTransform nitroCard = UIPanel("NitroMeterCard", hudRoot, ObsidianNavy);
            Rect(nitroCard, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 24f), new Vector2(460f, 108f));
            BorderLeft(nitroCard, HyperMagenta, 5f);
            TMP_Text nitroTitle = UILabel("NitroTitle", nitroCard, "NITRO  (L-SHIFT)", 16, FontStyles.Bold, CoolSteel, TextAlignmentOptions.Left);
            Rect(nitroTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0.65f, 1f), new Vector2(18f, -34f), new Vector2(0f, -8f));
            TMP_Text nitroPct = UILabel("NitroPct", nitroCard, "40%", 20, FontStyles.Bold, PureFrost, TextAlignmentOptions.Right);
            Rect(nitroPct.rectTransform, new Vector2(0.65f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(-18f, -8f));

            RectTransform nitroTrack = UIPanel("NitroTrack", nitroCard, CarbonSlate);
            Rect(nitroTrack, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(18f, 16f), new Vector2(-18f, 44f));
            RectTransform nitroFillRect = UIPanel("NitroFill", nitroTrack, ElectricAmber);
            Stretch(nitroFillRect);
            Image nitroFillImg = nitroFillRect.GetComponent<Image>();
            nitroFillImg.type = Image.Type.Filled;
            nitroFillImg.fillMethod = Image.FillMethod.Horizontal;

            RectTransform perfectWindow = UIPanel("PerfectWindow", nitroTrack, new Color(0f, 0.90f, 1f, 0.65f));
            perfectWindow.gameObject.SetActive(false);

            // Bottom-Right: Speedometer
            RectTransform speedCard = UIPanel("SpeedometerCard", hudRoot, ObsidianNavy);
            Rect(speedCard, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-310f, 24f), new Vector2(-24f, 128f));
            BorderLeft(speedCard, NeonCyan, 5f);
            TMP_Text speedTxt = UILabel("SpeedText", speedCard, "0", 58, FontStyles.Bold | FontStyles.Italic, PureFrost, TextAlignmentOptions.Right);
            Rect(speedTxt.rectTransform, new Vector2(0f, 0.2f), new Vector2(1f, 1f), new Vector2(12f, 0f), new Vector2(-24f, -8f));
            TMP_Text kmhUnit = UILabel("UnitText", speedCard, "KM/H  |  SPACE: DRIFT", 15, FontStyles.Bold, CoolSteel, TextAlignmentOptions.Right);
            Rect(kmhUnit.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.28f), new Vector2(12f, 6f), new Vector2(-24f, 0f));

            RaceHUDController hudCtrl = hudRoot.gameObject.AddComponent<RaceHUDController>();
            var hudSo = new SerializedObject(hudCtrl);
            hudSo.FindProperty("raceManager").objectReferenceValue = raceMgr;
            hudSo.FindProperty("speedText").objectReferenceValue = speedTxt;
            hudSo.FindProperty("positionText").objectReferenceValue = posTxt;
            hudSo.FindProperty("lapText").objectReferenceValue = lapTxt;
            hudSo.FindProperty("timerText").objectReferenceValue = timerTxt;
            hudSo.FindProperty("countdownText").objectReferenceValue = countdownTxt;
            hudSo.FindProperty("calloutText").objectReferenceValue = calloutTxt;
            hudSo.FindProperty("driftFeedbackText").objectReferenceValue = driftTxt;
            hudSo.FindProperty("eliminationTimerText").objectReferenceValue = elimTxt;
            hudSo.FindProperty("wrongWayBanner").objectReferenceValue = wrongBanner.gameObject;
            hudSo.FindProperty("nitroFillImage").objectReferenceValue = nitroFillImg;
            hudSo.FindProperty("perfectWindowRect").objectReferenceValue = perfectWindow;
            hudSo.FindProperty("nitroPercentText").objectReferenceValue = nitroPct;
            hudSo.FindProperty("speedLinesOverlay").objectReferenceValue = linesImg;
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            // 3. Pause Menu + Settings
            SettingsPanelController pauseSettings = BuildFullSettingsPanel(canvas.transform);
            pauseSettings.gameObject.SetActive(false);

            RectTransform pausePanel = UIPanel("PauseMenuPanel", canvas.transform, ObsidianNavy);
            Rect(pausePanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-250f, -210f), new Vector2(250f, 210f));
            BorderLeft(pausePanel, NeonCyan, 6f);
            TMP_Text pauseTitle = UILabel("PauseTitle", pausePanel, "PAUSED", 38, FontStyles.Bold | FontStyles.Italic, NeonCyan, TextAlignmentOptions.Center);
            Rect(pauseTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -76f), new Vector2(-20f, -18f));
            Button resumeBtn = UIButton("Btn_Resume", pausePanel, "RESUME", CarbonSlate, VoltLime, PureFrost, 22);
            Rect(resumeBtn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(36f, -152f), new Vector2(-36f, -96f));
            Button restartBtn = UIButton("Btn_Restart", pausePanel, "RESTART RACE", CarbonSlate, NeonCyan, PureFrost, 22);
            Rect(restartBtn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(36f, -220f), new Vector2(-36f, -164f));
            Button pSetBtn = UIButton("Btn_PauseSettings", pausePanel, "SETTINGS", CarbonSlate, CoolSteel, PureFrost, 22);
            Rect(pSetBtn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(36f, -288f), new Vector2(-36f, -232f));
            Button pMenuBtn = UIButton("Btn_PauseMenu", pausePanel, "MAIN MENU", CarbonSlate, CrimsonPulse, PureFrost, 22);
            Rect(pMenuBtn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(36f, -356f), new Vector2(-36f, -300f));
            pausePanel.gameObject.SetActive(false);

            RacePauseController pauseCtrl = canvas.gameObject.AddComponent<RacePauseController>();
            var pauseSo = new SerializedObject(pauseCtrl);
            pauseSo.FindProperty("pausePanelRoot").objectReferenceValue = pausePanel.gameObject;
            pauseSo.FindProperty("resumeButton").objectReferenceValue = resumeBtn;
            pauseSo.FindProperty("restartButton").objectReferenceValue = restartBtn;
            pauseSo.FindProperty("settingsButton").objectReferenceValue = pSetBtn;
            pauseSo.FindProperty("mainMenuButton").objectReferenceValue = pMenuBtn;
            pauseSo.FindProperty("settingsPanel").objectReferenceValue = pauseSettings;
            pauseSo.ApplyModifiedPropertiesWithoutUndo();

            // 4. Race Results Panel
            RectTransform resultsPanel = UIPanel("ResultsPanel", canvas.transform, ObsidianNavy);
            Rect(resultsPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-460f, -300f), new Vector2(460f, 300f));
            BorderLeft(resultsPanel, VoltLime, 6f);
            TMP_Text resHeader = UILabel("ResultsHeader", resultsPanel, "RACE COMPLETE — 1ST PLACE", 36, FontStyles.Bold | FontStyles.Italic, VoltLime, TextAlignmentOptions.Center);
            Rect(resHeader.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -80f), new Vector2(-24f, -20f));
            TMP_Text resStandings = UILabel("StandingsList", resultsPanel, "1. YOU", 21, FontStyles.Normal, PureFrost, TextAlignmentOptions.TopLeft);
            Rect(resStandings.rectTransform, new Vector2(0f, 0f), new Vector2(0.50f, 1f), new Vector2(32f, 108f), new Vector2(-12f, -100f));
            TMP_Text resRewards = UILabel("RewardSummary", resultsPanel, "+1,000 CR", 21, FontStyles.Normal, PureFrost, TextAlignmentOptions.TopLeft);
            Rect(resRewards.rectTransform, new Vector2(0.52f, 0f), new Vector2(1f, 1f), new Vector2(12f, 108f), new Vector2(-32f, -100f));

            Button contBtn = UIButton("Btn_ContinueGarage", resultsPanel, "CONTINUE TO GARAGE", CarbonSlate, VoltLime, PureFrost, 20);
            Rect(contBtn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(32f, 28f), new Vector2(340f, 88f));
            Button retryBtn = UIButton("Btn_Retry", resultsPanel, "RETRY", CarbonSlate, NeonCyan, PureFrost, 20);
            Rect(retryBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-110f, 28f), new Vector2(110f, 88f));
            Button resMenuBtn = UIButton("Btn_ResultsMenu", resultsPanel, "MAIN MENU", CarbonSlate, CoolSteel, PureFrost, 20);
            Rect(resMenuBtn.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-280f, 28f), new Vector2(-32f, 88f));
            resultsPanel.gameObject.SetActive(false);

            RaceResultsController resCtrl = canvas.gameObject.AddComponent<RaceResultsController>();
            var resSo = new SerializedObject(resCtrl);
            resSo.FindProperty("raceManager").objectReferenceValue = raceMgr;
            resSo.FindProperty("resultsPanelRoot").objectReferenceValue = resultsPanel.gameObject;
            resSo.FindProperty("headerRankText").objectReferenceValue = resHeader;
            resSo.FindProperty("standingsListText").objectReferenceValue = resStandings;
            resSo.FindProperty("rewardSummaryText").objectReferenceValue = resRewards;
            resSo.FindProperty("continueGarageButton").objectReferenceValue = contBtn;
            resSo.FindProperty("retryButton").objectReferenceValue = retryBtn;
            resSo.FindProperty("mainMenuButton").objectReferenceValue = resMenuBtn;
            resSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static SettingsPanelController BuildFullSettingsPanel(Transform parent)
        {
            RectTransform panel = UIPanel("SettingsPanel", parent, ObsidianNavy);
            Rect(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-430f, -365f), new Vector2(430f, 365f));
            BorderLeft(panel, NeonCyan, 6f);

            TMP_Text header = UILabel("SettingsTitle", panel, "SETTINGS", 34, FontStyles.Bold | FontStyles.Italic, NeonCyan, TextAlignmentOptions.Left);
            Rect(header.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(32f, -68f), new Vector2(-32f, -18f));

            UISliderRow(panel, "Master", "MASTER VOLUME", -100f, 0f, 1f, out Slider mSlider, out TMP_Text mVal);
            UISliderRow(panel, "Music", "MUSIC VOLUME", -155f, 0f, 1f, out Slider muSlider, out TMP_Text muVal);
            UISliderRow(panel, "SFX", "SFX VOLUME", -210f, 0f, 1f, out Slider sSlider, out TMP_Text sVal);

            TMP_Dropdown qualDd = UIDropdownRow(panel, "Quality", "GRAPHICS QUALITY", -270f);
            TMP_Dropdown resDd = UIDropdownRow(panel, "Resolution", "RESOLUTION", -332f);
            Toggle fsToggle = UIToggleRow(panel, "Fullscreen", "FULLSCREEN", -394f);
            Toggle vsToggle = UIToggleRow(panel, "VSync", "VSYNC", -446f);

            UISliderRow(panel, "CamSens", "CAMERA SENSITIVITY", -502f, 0.5f, 2f, out Slider cSlider, out TMP_Text cVal);
            UISliderRow(panel, "SteerSens", "STEERING SENSITIVITY", -557f, 0.5f, 2f, out Slider stSlider, out TMP_Text stVal);

            TMP_Text ctrlLegend = UILabel("ControlsHint", panel, "Controls: W/S/A/D or Arrows | Space: Drift / 2x Spin | L-Shift: Nitro / 2x Shockwave | Esc: Pause", 14, FontStyles.Normal, CoolSteel, TextAlignmentOptions.Left);
            Rect(ctrlLegend.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(32f, 92f), new Vector2(-32f, 122f));

            Button applyBtn = UIButton("Btn_ApplySave", panel, "APPLY & SAVE", CarbonSlate, NeonCyan, PureFrost, 20);
            Rect(applyBtn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(32f, 24f), new Vector2(272f, 80f));
            Button resetBtn = UIButton("Btn_Reset", panel, "RESET DEFAULTS", CarbonSlate, ElectricAmber, PureFrost, 20);
            Rect(resetBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-120f, 24f), new Vector2(120f, 80f));
            Button closeBtn = UIButton("Btn_Close", panel, "CLOSE", CarbonSlate, CoolSteel, PureFrost, 20);
            Rect(closeBtn.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-232f, 24f), new Vector2(-32f, 80f));

            SettingsPanelController ctrl = panel.gameObject.AddComponent<SettingsPanelController>();
            var so = new SerializedObject(ctrl);
            so.FindProperty("masterVolumeSlider").objectReferenceValue = mSlider;
            so.FindProperty("masterVolumeValueText").objectReferenceValue = mVal;
            so.FindProperty("musicVolumeSlider").objectReferenceValue = muSlider;
            so.FindProperty("musicVolumeValueText").objectReferenceValue = muVal;
            so.FindProperty("sfxVolumeSlider").objectReferenceValue = sSlider;
            so.FindProperty("sfxVolumeValueText").objectReferenceValue = sVal;
            so.FindProperty("qualityDropdown").objectReferenceValue = qualDd;
            so.FindProperty("resolutionDropdown").objectReferenceValue = resDd;
            so.FindProperty("fullscreenToggle").objectReferenceValue = fsToggle;
            so.FindProperty("vSyncToggle").objectReferenceValue = vsToggle;
            so.FindProperty("cameraSensitivitySlider").objectReferenceValue = cSlider;
            so.FindProperty("cameraSensitivityValueText").objectReferenceValue = cVal;
            so.FindProperty("steeringSensitivitySlider").objectReferenceValue = stSlider;
            so.FindProperty("steeringSensitivityValueText").objectReferenceValue = stVal;
            so.FindProperty("applySaveButton").objectReferenceValue = applyBtn;
            so.FindProperty("resetButton").objectReferenceValue = resetBtn;
            so.FindProperty("closeButton").objectReferenceValue = closeBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            return ctrl;
        }

        // ==================== HELPERS ====================

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            T existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            T created = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(created, path);
            return created;
        }

        private static PhysicsMaterial EnsureWallPhysMaterial()
        {
            PhysicsMaterial mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(WallPhysMatPath);
            if (mat == null)
            {
                mat = new PhysicsMaterial("PMAT_Wall_Frictionless");
                AssetDatabase.CreateAsset(mat, WallPhysMatPath);
            }

            mat.dynamicFriction = 0f;
            mat.staticFriction = 0f;
            mat.bounciness = 0.05f;
            mat.frictionCombine = PhysicsMaterialCombine.Minimum;
            mat.bounceCombine = PhysicsMaterialCombine.Minimum;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateLitMat(string path, string hex, float metallic, float smooth, bool emissive)
        {
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader);
            ColorUtility.TryParseHtmlString(hex, out Color col);
            col.a = 1f;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smooth);
            if (emissive && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", col * 1.4f);
            }

            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static Camera CreateCam(string name, Color bg, Material skyboxMat = null)
        {
            var go = new GameObject(name);
            go.tag = "MainCamera";
            Camera cam = go.AddComponent<Camera>();
            cam.allowHDR = true;
            if (skyboxMat != null)
            {
                RenderSettings.skybox = skyboxMat;
                cam.clearFlags = CameraClearFlags.Skybox;
            }
            else
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = bg;
            }

            UniversalAdditionalCameraData urpCam = go.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            urpCam.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            go.AddComponent<AudioListener>();
            return cam;
        }

        private static void CreateLight(float rx, float ry, float intensity, Color color)
        {
            var go = new GameObject("Directional Light");
            Light l = go.AddComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = intensity;
            l.color = color;
            l.shadows = LightShadows.Soft;
            l.shadowStrength = 0.45f;
            go.transform.rotation = Quaternion.Euler(rx, ry, 0f);
        }

        private static Material CreateOrUpdateTexturedLitMat(
            string path,
            Color tint,
            Texture2D baseMap,
            float metallic,
            float smooth,
            bool emissive,
            float emissionIntensity,
            Vector2 tiling)
        {
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = existing != null ? existing : new Material(shader);
            mat.shader = shader;

            if (baseMap != null && mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", baseMap);
                mat.SetTextureScale("_BaseMap", tiling);
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smooth);

            if (emissive && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                if (baseMap != null && mat.HasProperty("_EmissionMap"))
                {
                    mat.SetTexture("_EmissionMap", baseMap);
                    mat.SetTextureScale("_EmissionMap", tiling);
                }
                mat.SetColor("_EmissionColor", tint * emissionIntensity);
            }
            else if (mat.HasProperty("_EmissionColor"))
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
            }

            if (existing == null) AssetDatabase.CreateAsset(mat, path);
            else EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureProceduralTrackTextures(
            out Texture2D roadTex,
            out Texture2D curbTex,
            out Texture2D wallTex,
            out Texture2D cityTex,
            out Texture2D rampTex,
            out Texture2D grassRunoffTex,
            out Texture2D streetRunoffTex,
            out Texture2D grassFieldTex,
            out Texture2D checkeredTex)
        {
            roadTex = BuildPngTextureAsset(TrackTexturesDir + "/TEX_AsphaltRoad.png", 512, 512, (x, y, w, h) =>
            {
                float u = x / (float)w;
                float v = y / (float)h;
                int hash = ((x * 73856093) ^ (y * 19349663)) & 255;
                float grain = (hash / 255f - 0.5f) * 0.04f;

                // Crisp motorsport racing asphalt with rubberized racing groove wear
                float laneCenterL = Mathf.Exp(-Mathf.Pow((u - 0.32f) / 0.12f, 2f)) * 0.038f;
                float laneCenterR = Mathf.Exp(-Mathf.Pow((u - 0.68f) / 0.12f, 2f)) * 0.038f;
                float b = 0.25f - laneCenterL - laneCenterR + grain;
                Color c = new Color(b, b * 1.02f, b * 1.06f, 1f);

                // Crisp white FIA track-limit edge lines
                if ((u > 0.025f && u < 0.042f) || (u > 0.958f && u < 0.975f))
                {
                    return new Color(0.92f, 0.94f, 0.97f, 1f);
                }

                // Subtle center lane guide dashes
                if (u > 0.494f && u < 0.506f && v >= 0.15f && v <= 0.55f)
                {
                    return new Color(0.78f, 0.82f, 0.88f, 1f);
                }

                return c;
            }, overwriteExisting: true);

            curbTex = BuildPngTextureAsset(TrackTexturesDir + "/TEX_RacingCurb.png", 64, 256, (x, y, w, h) =>
            {
                float u = x / (float)w;
                if (u < 0.08f || u > 0.94f) return new Color(0.28f, 0.30f, 0.34f, 1f);
                bool isRed = y < h / 2;
                return isRed ? new Color(0.88f, 0.12f, 0.17f, 1f) : new Color(0.95f, 0.96f, 0.98f, 1f);
            }, overwriteExisting: true);

            wallTex = BuildPngTextureAsset(TrackTexturesDir + "/TEX_GuardrailWall.png", 256, 256, (x, y, w, h) =>
            {
                float u = x / (float)w; // height ratio along wall U
                float v = y / (float)h;
                int hash = ((x * 374761393) ^ (y * 668265263)) & 255;
                float grain = (hash / 255f - 0.5f) * 0.025f;

                // Bright FIA concrete barrier base + crisp red/white racing stripe + twin silver Armco steel rail
                if (u > 0.92f) return new Color(0.84f, 0.87f, 0.92f, 1f);
                if (u > 0.62f)
                {
                    bool rib = u > 0.78f && u < 0.84f;
                    return rib ? new Color(0.48f, 0.53f, 0.60f, 1f) : new Color(0.72f + grain, 0.76f + grain, 0.82f + grain, 1f);
                }
                if (u > 0.46f && u <= 0.62f)
                {
                    bool redStripe = ((int)(v * 4f)) % 2 == 0;
                    return redStripe ? new Color(0.86f, 0.13f, 0.18f, 1f) : new Color(0.94f, 0.95f, 0.97f, 1f);
                }
                return new Color(0.78f + grain, 0.80f + grain, 0.84f + grain, 1f);
            }, overwriteExisting: true);

            cityTex = BuildPngTextureAsset(TrackTexturesDir + "/TEX_CitySkyscraper.png", 256, 256, (x, y, w, h) =>
            {
                int gx = x % 32;
                int gy = y % 32;
                if (gx >= 6 && gx <= 24 && gy >= 8 && gy <= 24)
                {
                    int cellHash = (((x / 32) * 19349663) ^ ((y / 32) * 83492791)) & 15;
                    if (cellHash < 6) return new Color(0.22f, 0.78f, 0.98f, 1f);
                    if (cellHash < 9) return new Color(0.98f, 0.76f, 0.32f, 1f);
                    return new Color(0.10f, 0.14f, 0.22f, 1f);
                }
                return new Color(0.07f, 0.09f, 0.14f, 1f);
            });

            rampTex = BuildPngTextureAsset(TrackTexturesDir + "/TEX_RampChevron.png", 256, 256, (x, y, w, h) =>
            {
                float u = Mathf.Abs(x / (float)w - 0.5f) * 2f;
                float v = y / (float)h;
                float diag = Mathf.Repeat(v * 3f - u * 1.4f, 1f);
                if (diag < 0.42f) return new Color(0.0f, 0.92f, 1.0f, 1f);
                return new Color(0.08f, 0.14f, 0.24f, 1f);
            });

            grassRunoffTex = BuildPngTextureAsset(TrackTexturesDir + "/TEX_CircuitRunoff_Grass.png", 256, 256, (x, y, w, h) =>
            {
                float u = x / (float)w; // 0 = curb edge (gravel/astro-turf), 1 = outer grass
                int hash = ((x * 73856093) ^ (y * 19349663)) & 255;
                float grain = (hash / 255f - 0.5f) * 0.06f;

                if (u < 0.26f)
                {
                    // Sandy FIA gravel trap shoulder next to curbs
                    float t = Mathf.Clamp01((u - 0.22f) / 0.04f);
                    Color gravel = new Color(0.68f + grain, 0.62f + grain, 0.50f + grain, 1f);
                    Color grass = new Color(0.18f + grain * 0.6f, 0.42f + grain * 0.6f, 0.16f + grain * 0.4f, 1f);
                    return Color.Lerp(gravel, grass, t);
                }

                // Mowed circuit grass with alternating bright/deep turf stripes along v
                bool stripe = (y / 64) % 2 == 0;
                float gBoost = stripe ? 0.05f : -0.02f;
                return new Color(0.17f + grain * 0.5f, 0.44f + gBoost + grain * 0.5f, 0.16f + grain * 0.3f, 1f);
            }, overwriteExisting: true);

            streetRunoffTex = BuildPngTextureAsset(TrackTexturesDir + "/TEX_CircuitRunoff_Street.png", 256, 256, (x, y, w, h) =>
            {
                float u = x / (float)w;
                float v = y / (float)h;
                int hash = ((x * 73856093) ^ (y * 19349663)) & 255;
                float grain = (hash / 255f - 0.5f) * 0.03f;
                float diag = Mathf.Repeat(u * 2.2f + v * 2.0f, 1f);
                if (u > 0.06f && u < 0.88f && diag < 0.16f)
                {
                    return new Color(0.10f, 0.42f, 0.62f, 1f);
                }
                return new Color(0.14f + grain, 0.16f + grain, 0.21f + grain, 1f);
            }, overwriteExisting: true);

            grassFieldTex = BuildPngTextureAsset(TrackTexturesDir + "/TEX_CircuitGrassField.png", 256, 256, (x, y, w, h) =>
            {
                int hash = ((x * 73856093) ^ (y * 19349663)) & 255;
                float grain = (hash / 255f - 0.5f) * 0.04f;
                bool stripe = ((x / 64 + y / 64) % 2) == 0;
                float boost = stripe ? 0.035f : 0f;
                return new Color(0.16f + grain, 0.40f + boost + grain, 0.15f + grain * 0.6f, 1f);
            }, overwriteExisting: true);

            checkeredTex = BuildPngTextureAsset(TrackTexturesDir + "/TEX_StartFinishCheckered.png", 256, 64, (x, y, w, h) =>
            {
                int cx = x / 16;
                int cy = y / 16;
                bool isWhite = ((cx + cy) % 2) == 0;
                return isWhite ? new Color(0.95f, 0.96f, 0.98f, 1f) : new Color(0.08f, 0.09f, 0.12f, 1f);
            }, overwriteExisting: true);
        }

        private static Texture2D BuildPngTextureAsset(
            string assetPath,
            int width,
            int height,
            Func<int, int, int, int, Color> pixelFunc,
            bool overwriteExisting = false)
        {
            if (overwriteExisting || !File.Exists(assetPath))
            {
                var tex = new Texture2D(width, height, TextureFormat.RGBA32, true);
                var pixels = new Color[width * height];
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        pixels[y * width + x] = pixelFunc(x, y, width, height);
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                byte[] png = tex.EncodeToPNG();
                Object.DestroyImmediate(tex);
                File.WriteAllBytes(assetPath, png);
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            }

            if (AssetImporter.GetAtPath(assetPath) is TextureImporter ti)
            {
                bool changed = false;
                if (ti.wrapMode != TextureWrapMode.Repeat) { ti.wrapMode = TextureWrapMode.Repeat; changed = true; }
                if (ti.filterMode != FilterMode.Trilinear) { ti.filterMode = FilterMode.Trilinear; changed = true; }
                if (ti.anisoLevel < 8) { ti.anisoLevel = 8; changed = true; }
                if (!ti.mipmapEnabled) { ti.mipmapEnabled = true; changed = true; }
                if (changed) ti.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static void SetupShowroomEnvironment(string prefix, Vector3 centerPos, Color rimLeft, Color rimRight)
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.14f, 0.22f, 0.36f);
            RenderSettings.ambientEquatorColor = new Color(0.08f, 0.11f, 0.18f);
            RenderSettings.ambientGroundColor = new Color(0.04f, 0.05f, 0.08f);

            CreateLight(38f, -32f, 1.55f, new Color(0.96f, 0.98f, 1.0f));
            CreateGlobalVolume($"{VolumesDir}/VOL_{prefix}.asset", isShowroom: true, attachRacePostController: false);

            // Convert SportCar Floor.mat to URP or fallback to glossy dark floor
            Material srcFloor = AssetDatabase.LoadAssetAtPath<Material>(SportShowroomFloorMatPath);
            Material floorMat;
            if (srcFloor != null)
            {
                var cache = new Dictionary<string, Material>();
                floorMat = ConvertSingleMaterialToUrp(srcFloor, prefix + "_Floor", Hex("#0F1522", 1f), rimLeft, cache);
                if (floorMat.HasProperty("_Smoothness")) floorMat.SetFloat("_Smoothness", 0.85f);
            }
            else
            {
                floorMat = CreateLitMat(MaterialsDir + "/MAT_ShowroomFloor.mat", "#0F1522", 0.35f, 0.85f, false);
            }

            GameObject stage = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stage.name = "Showroom_Turntable";
            stage.transform.position = centerPos + new Vector3(0f, -0.15f, 0f);
            stage.transform.localScale = new Vector3(7.2f, 0.15f, 7.2f);
            stage.GetComponent<Renderer>().sharedMaterial = floorMat;

            Material ringMat = CreateLitMat($"{MaterialsDir}/MAT_ShowroomNeonRing.mat", "#" + ColorUtility.ToHtmlStringRGB(rimLeft), 0.2f, 0.9f, true);
            GameObject neonRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            neonRing.name = "Showroom_NeonRing";
            Collider ringCol = neonRing.GetComponent<Collider>();
            if (ringCol != null) Object.DestroyImmediate(ringCol);
            neonRing.transform.position = centerPos + new Vector3(0f, -0.17f, 0f);
            neonRing.transform.localScale = new Vector3(7.55f, 0.12f, 7.55f);
            neonRing.GetComponent<Renderer>().sharedMaterial = ringMat;

            // Dual rim studio spotlights + Reflection Probe for Asphalt 9 metallic car highlights
            CreatePointLight("StudioRim_L", centerPos + new Vector3(-3.8f, 2.2f, 2.6f), rimLeft, 7.5f, 12f);
            CreatePointLight("StudioRim_R", centerPos + new Vector3(3.8f, 2.2f, -2.6f), rimRight, 7.5f, 12f);

            var probeGo = new GameObject("Showroom_ReflectionProbe");
            probeGo.transform.position = centerPos + new Vector3(0f, 1.5f, 0f);
            ReflectionProbe probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.size = new Vector3(24f, 12f, 24f);
            probe.intensity = 1.15f;
        }

        private static void CreatePointLight(string name, Vector3 pos, Color col, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = col;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
        }

        private static Volume CreateGlobalVolume(string profilePath, bool isShowroom, bool attachRacePostController)
        {
            var volGo = new GameObject("GlobalPostProcessVolume");
            Volume vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1f;

            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
            }

            if (!profile.TryGet(out Tonemapping tone)) tone = profile.Add<Tonemapping>(true);
            tone.mode.overrideState = true;
            tone.mode.value = TonemappingMode.ACES;

            if (!profile.TryGet(out Bloom bloom)) bloom = profile.Add<Bloom>(true);
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 0.88f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = isShowroom ? 1.15f : 0.95f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.72f;

            if (!profile.TryGet(out Vignette vignette)) vignette = profile.Add<Vignette>(true);
            vignette.intensity.overrideState = true;
            vignette.intensity.value = isShowroom ? 0.24f : 0.20f;
            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = 0.42f;
            vignette.color.overrideState = true;
            vignette.color.value = new Color(0.02f, 0.03f, 0.08f, 1f);

            if (!profile.TryGet(out ChromaticAberration chrom)) chrom = profile.Add<ChromaticAberration>(true);
            chrom.intensity.overrideState = true;
            chrom.intensity.value = isShowroom ? 0.03f : 0.04f;

            if (!profile.TryGet(out MotionBlur blur)) blur = profile.Add<MotionBlur>(true);
            blur.quality.overrideState = true;
            blur.quality.value = MotionBlurQuality.Low;
            blur.intensity.overrideState = true;
            blur.intensity.value = 0f;

            if (!profile.TryGet(out ColorAdjustments adj)) adj = profile.Add<ColorAdjustments>(true);
            adj.contrast.overrideState = true;
            adj.contrast.value = 12f;
            adj.saturation.overrideState = true;
            adj.saturation.value = 16f;

            EditorUtility.SetDirty(profile);
            vol.sharedProfile = profile;

            if (attachRacePostController)
            {
                AsphaltPostProcessController ctrl = volGo.AddComponent<AsphaltPostProcessController>();
                ctrl.Configure(vol);
            }

            return vol;
        }

        private static void SpawnNitroPickupBottle(
            Transform parent,
            string name,
            Vector3 worldPos,
            bool isGold,
            int triggerLayer,
            Material bottleMat)
        {
            var go = new GameObject(name);
            go.layer = triggerLayer;
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;

            BoxCollider col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(2.8f, 2.2f, 2.8f);

            var vis = new GameObject("BottleVisual");
            vis.transform.SetParent(go.transform, false);
            vis.transform.localRotation = Quaternion.Euler(14f, 0f, 18f);

            Renderer body = CreateVisualPrimitive("Body", PrimitiveType.Capsule, vis.transform, Vector3.zero, new Vector3(0.55f, 0.72f, 0.55f), bottleMat);
            body.shadowCastingMode = ShadowCastingMode.Off;
            Renderer ring = CreateVisualPrimitive("Ring", PrimitiveType.Cube, vis.transform, Vector3.zero, new Vector3(0.82f, 0.14f, 0.82f), bottleMat);
            ring.shadowCastingMode = ShadowCastingMode.Off;

            NitroPickup pickup = go.AddComponent<NitroPickup>();
            pickup.Configure(isGold, vis);
        }

        private static List<Vector3> SampleClosedCatmullRom(List<Vector3> controlPts, int subSteps)
        {
            var result = new List<Vector3>(controlPts.Count * subSteps);
            int n = controlPts.Count;
            if (n < 3)
            {
                result.AddRange(controlPts);
                return result;
            }

            for (int i = 0; i < n; i++)
            {
                Vector3 p0 = controlPts[(i - 1 + n) % n];
                Vector3 p1 = controlPts[i];
                Vector3 p2 = controlPts[(i + 1) % n];
                Vector3 p3 = controlPts[(i + 2) % n];

                for (int s = 0; s < subSteps; s++)
                {
                    float t = s / (float)subSteps;
                    float t2 = t * t;
                    float t3 = t2 * t;
                    Vector3 pos = 0.5f * (
                        (2f * p1) +
                        (-p0 + p2) * t +
                        (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                        (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
                    result.Add(pos);
                }
            }

            return result;
        }

        private static void BuildTrackRibbonMeshes(
            Transform parent,
            string trackId,
            List<Vector3> pts,
            float roadWidth,
            int groundLayer,
            int wallLayer,
            Material roadMat,
            Material runoffMat,
            Material wallMat,
            Material accentMat,
            PhysicsMaterial wallPhysMat)
        {
            int n = pts.Count;
            if (n < 3) return;

            float halfW = roadWidth * 0.5f;
            float runoffOuter = halfW + 7.2f;
            float wallThickness = 0.75f;
            float wallHeight = 1.35f;

            // Compute cumulative arc length & orthogonal frame (right & up) at every smooth waypoint
            var rights = new Vector3[n];
            var ups = new Vector3[n];
            var cumDist = new float[n + 1];
            cumDist[0] = 0f;

            for (int i = 0; i < n; i++)
            {
                Vector3 prev = pts[(i - 1 + n) % n];
                Vector3 next = pts[(i + 1) % n];
                Vector3 fwd = (next - prev).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, fwd);
                if (right.sqrMagnitude < 0.001f) right = Vector3.right;
                right.Normalize();
                Vector3 up = Vector3.Cross(fwd, right).normalized;
                rights[i] = right;
                ups[i] = up;
                cumDist[i + 1] = cumDist[i] + Vector3.Distance(pts[i], pts[(i + 1) % n]);
            }

            // 1. Road Ribbon Mesh (Drivable asphalt top with crisp +Y normals)
            var roadVerts = new List<Vector3>(n * 12);
            var roadNorms = new List<Vector3>(n * 12);
            var roadUvs = new List<Vector2>(n * 12);
            var roadTris = new List<int>(n * 18);

            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                Vector3 c0 = pts[i];
                Vector3 c1 = pts[next];
                Vector3 r0 = rights[i];
                Vector3 r1 = rights[next];
                Vector3 u0 = ups[i];
                Vector3 u1 = ups[next];

                float v0 = cumDist[i] / 14f;
                float v1 = cumDist[i + 1] / 14f;

                Vector3 tl0 = c0 - r0 * (halfW + 0.4f);
                Vector3 tr0 = c0 + r0 * (halfW + 0.4f);
                Vector3 tl1 = c1 - r1 * (halfW + 0.4f);
                Vector3 tr1 = c1 + r1 * (halfW + 0.4f);

                Vector3 bl0 = tl0 - u0 * 0.45f;
                Vector3 br0 = tr0 - u0 * 0.45f;
                Vector3 bl1 = tl1 - u1 * 0.45f;
                Vector3 br1 = tr1 - u1 * 0.45f;

                AddSplitQuad(roadVerts, roadNorms, roadUvs, roadTris,
                    tl0, tl1, tr1, tr0,
                    u0, u1, u1, u0,
                    new Vector2(0f, v0), new Vector2(0f, v1), new Vector2(1f, v1), new Vector2(1f, v0));

                AddSplitQuad(roadVerts, roadNorms, roadUvs, roadTris,
                    bl0, bl1, tl1, tl0,
                    -r0, -r1, -r1, -r0,
                    new Vector2(0f, v0), new Vector2(0f, v1), new Vector2(0.04f, v1), new Vector2(0.04f, v0));

                AddSplitQuad(roadVerts, roadNorms, roadUvs, roadTris,
                    tr0, tr1, br1, br0,
                    r0, r1, r1, r0,
                    new Vector2(0.96f, v0), new Vector2(0.96f, v1), new Vector2(1f, v1), new Vector2(1f, v0));
            }

            Mesh roadMesh = CreateAndSaveMesh(
                $"{TrackMeshesDir}/MESH_{trackId}_Road.asset",
                $"MESH_{trackId}_Road",
                roadVerts, roadNorms, roadUvs, roadTris);

            var roadGo = new GameObject("TrackRoad_Ribbon");
            roadGo.layer = groundLayer;
            roadGo.transform.SetParent(parent, false);
            roadGo.AddComponent<MeshFilter>().sharedMesh = roadMesh;
            roadGo.AddComponent<MeshRenderer>().sharedMaterial = roadMat;
            MeshCollider roadCol = roadGo.AddComponent<MeshCollider>();
            roadCol.sharedMesh = roadMesh;

            // 1B. Grand Prix Gravel/Grass Runoff Aprons + Solid Embankment Skirts (Drivable TrackGround!)
            var runVerts = new List<Vector3>(n * 16);
            var runNorms = new List<Vector3>(n * 16);
            var runUvs = new List<Vector2>(n * 16);
            var runTris = new List<int>(n * 24);

            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                Vector3 c0 = pts[i];
                Vector3 c1 = pts[next];
                Vector3 r0 = rights[i];
                Vector3 r1 = rights[next];
                Vector3 u0 = ups[i];
                Vector3 u1 = ups[next];
                float v0 = cumDist[i] / 10f;
                float v1 = cumDist[i + 1] / 10f;

                Vector3 lrIn0 = c0 - r0 * (halfW - 0.05f) - u0 * 0.015f;
                Vector3 lrOut0 = c0 - r0 * runoffOuter - u0 * 0.08f;
                Vector3 lrIn1 = c1 - r1 * (halfW - 0.05f) - u1 * 0.015f;
                Vector3 lrOut1 = c1 - r1 * runoffOuter - u1 * 0.08f;
                Vector3 leBot0 = lrOut0 - u0 * 4.2f;
                Vector3 leBot1 = lrOut1 - u1 * 4.2f;

                Vector3 rrIn0 = c0 + r0 * (halfW - 0.05f) - u0 * 0.015f;
                Vector3 rrOut0 = c0 + r0 * runoffOuter - u0 * 0.08f;
                Vector3 rrIn1 = c1 + r1 * (halfW - 0.05f) - u1 * 0.015f;
                Vector3 rrOut1 = c1 + r1 * runoffOuter - u1 * 0.08f;
                Vector3 reBot0 = rrOut0 - u0 * 4.2f;
                Vector3 reBot1 = rrOut1 - u1 * 4.2f;

                // Left runoff top (UV u=0 inside gravel -> u=1 outside turf)
                AddSplitQuad(runVerts, runNorms, runUvs, runTris,
                    lrOut0, lrOut1, lrIn1, lrIn0,
                    u0, u1, u1, u0,
                    new Vector2(1f, v0), new Vector2(1f, v1), new Vector2(0f, v1), new Vector2(0f, v0));

                // Left embankment skirt
                AddSplitQuad(runVerts, runNorms, runUvs, runTris,
                    leBot0, leBot1, lrOut1, lrOut0,
                    -r0, -r1, -r1, -r0,
                    new Vector2(0.8f, v0), new Vector2(0.8f, v1), new Vector2(1f, v1), new Vector2(1f, v0));

                // Right runoff top
                AddSplitQuad(runVerts, runNorms, runUvs, runTris,
                    rrIn0, rrIn1, rrOut1, rrOut0,
                    u0, u1, u1, u0,
                    new Vector2(0f, v0), new Vector2(0f, v1), new Vector2(1f, v1), new Vector2(1f, v0));

                // Right embankment skirt
                AddSplitQuad(runVerts, runNorms, runUvs, runTris,
                    rrOut0, rrOut1, reBot1, reBot0,
                    r0, r1, r1, r0,
                    new Vector2(1f, v0), new Vector2(1f, v1), new Vector2(0.8f, v1), new Vector2(0.8f, v0));
            }

            Mesh runoffMesh = CreateAndSaveMesh(
                $"{TrackMeshesDir}/MESH_{trackId}_Runoff.asset",
                $"MESH_{trackId}_Runoff",
                runVerts, runNorms, runUvs, runTris);

            var runoffGo = new GameObject("TrackRunoff_Ribbon");
            runoffGo.layer = groundLayer;
            runoffGo.transform.SetParent(parent, false);
            runoffGo.AddComponent<MeshFilter>().sharedMesh = runoffMesh;
            runoffGo.AddComponent<MeshRenderer>().sharedMaterial = runoffMat;
            MeshCollider runoffCol = runoffGo.AddComponent<MeshCollider>();
            runoffCol.sharedMesh = runoffMesh;

            // 2. Outer Low-Profile White/Red FIA Guardrail Walls (pushed outside runoff apron -> open sightlines!)
            var wallVerts = new List<Vector3>(n * 24);
            var wallNorms = new List<Vector3>(n * 24);
            var wallUvs = new List<Vector2>(n * 24);
            var wallTris = new List<int>(n * 36);

            float innerOffset = halfW + 5.8f;
            float outerOffset = innerOffset + wallThickness;

            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                Vector3 c0 = pts[i];
                Vector3 c1 = pts[next];
                Vector3 r0 = rights[i];
                Vector3 r1 = rights[next];
                Vector3 u0 = ups[i];
                Vector3 u1 = ups[next];

                float v0 = cumDist[i] / 6f;
                float v1 = cumDist[i + 1] / 6f;

                // Left Wall Ring
                Vector3 lIB0 = c0 - r0 * innerOffset - u0 * 0.5f;
                Vector3 lIT0 = c0 - r0 * innerOffset + u0 * wallHeight;
                Vector3 lOT0 = c0 - r0 * outerOffset + u0 * wallHeight;
                Vector3 lOB0 = c0 - r0 * outerOffset - u0 * 0.5f;

                Vector3 lIB1 = c1 - r1 * innerOffset - u1 * 0.5f;
                Vector3 lIT1 = c1 - r1 * innerOffset + u1 * wallHeight;
                Vector3 lOT1 = c1 - r1 * outerOffset + u1 * wallHeight;
                Vector3 lOB1 = c1 - r1 * outerOffset - u1 * 0.5f;

                AddSplitQuad(wallVerts, wallNorms, wallUvs, wallTris, lIB0, lIT0, lIT1, lIB1, r0, r0, r1, r1,
                    new Vector2(0f, v0), new Vector2(1f, v0), new Vector2(1f, v1), new Vector2(0f, v1));
                AddSplitQuad(wallVerts, wallNorms, wallUvs, wallTris, lOT0, lOT1, lIT1, lIT0, u0, u1, u1, u0,
                    new Vector2(1f, v0), new Vector2(1f, v1), new Vector2(0.92f, v1), new Vector2(0.92f, v0));
                AddSplitQuad(wallVerts, wallNorms, wallUvs, wallTris, lOB0, lOB1, lOT1, lOT0, -r0, -r1, -r1, -r0,
                    new Vector2(0f, v0), new Vector2(0f, v1), new Vector2(1f, v1), new Vector2(1f, v0));

                // Right Wall Ring
                Vector3 rIB0 = c0 + r0 * innerOffset - u0 * 0.5f;
                Vector3 rIT0 = c0 + r0 * innerOffset + u0 * wallHeight;
                Vector3 rOT0 = c0 + r0 * outerOffset + u0 * wallHeight;
                Vector3 rOB0 = c0 + r0 * outerOffset - u0 * 0.5f;

                Vector3 rIB1 = c1 + r1 * innerOffset - u1 * 0.5f;
                Vector3 rIT1 = c1 + r1 * innerOffset + u1 * wallHeight;
                Vector3 rOT1 = c1 + r1 * outerOffset + u1 * wallHeight;
                Vector3 rOB1 = c1 + r1 * outerOffset - u1 * 0.5f;

                AddSplitQuad(wallVerts, wallNorms, wallUvs, wallTris, rIB0, rIB1, rIT1, rIT0, -r0, -r1, -r1, -r0,
                    new Vector2(0f, v0), new Vector2(0f, v1), new Vector2(1f, v1), new Vector2(1f, v0));
                AddSplitQuad(wallVerts, wallNorms, wallUvs, wallTris, rIT0, rIT1, rOT1, rOT0, u0, u1, u1, u0,
                    new Vector2(0.92f, v0), new Vector2(0.92f, v1), new Vector2(1f, v1), new Vector2(1f, v0));
                AddSplitQuad(wallVerts, wallNorms, wallUvs, wallTris, rOT0, rOT1, rOB1, rOB0, r0, r1, r1, r0,
                    new Vector2(1f, v0), new Vector2(1f, v1), new Vector2(0f, v1), new Vector2(0f, v0));
            }

            Mesh wallMesh = CreateAndSaveMesh(
                $"{TrackMeshesDir}/MESH_{trackId}_Walls.asset",
                $"MESH_{trackId}_Walls",
                wallVerts, wallNorms, wallUvs, wallTris);

            var wallGo = new GameObject("TrackWalls_Ribbon");
            wallGo.layer = wallLayer;
            wallGo.transform.SetParent(parent, false);
            wallGo.AddComponent<MeshFilter>().sharedMesh = wallMesh;
            wallGo.AddComponent<MeshRenderer>().sharedMaterial = wallMat;
            MeshCollider wallCol = wallGo.AddComponent<MeshCollider>();
            wallCol.sharedMesh = wallMesh;
            wallCol.sharedMaterial = wallPhysMat;

            // 2B. Invisible High Airborne Containment Fence (1.20m -> 16m): stops high jumps from flying out while preserving wide open sightlines
            var airVerts = new List<Vector3>(n * 8);
            var airNorms = new List<Vector3>(n * 8);
            var airUvs = new List<Vector2>(n * 8);
            var airTris = new List<int>(n * 12);
            const float airWallTop = 16.0f;

            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                Vector3 c0 = pts[i];
                Vector3 c1 = pts[next];
                Vector3 r0 = rights[i];
                Vector3 r1 = rights[next];
                Vector3 u0 = ups[i];
                Vector3 u1 = ups[next];

                Vector3 lB0 = c0 - r0 * innerOffset + u0 * (wallHeight - 0.15f);
                Vector3 lT0 = c0 - r0 * innerOffset + u0 * airWallTop;
                Vector3 lB1 = c1 - r1 * innerOffset + u1 * (wallHeight - 0.15f);
                Vector3 lT1 = c1 - r1 * innerOffset + u1 * airWallTop;

                AddSplitQuad(airVerts, airNorms, airUvs, airTris, lB0, lT0, lT1, lB1, r0, r0, r1, r1,
                    Vector2.zero, Vector2.up, Vector2.one, Vector2.right);

                Vector3 rB0 = c0 + r0 * innerOffset + u0 * (wallHeight - 0.15f);
                Vector3 rT0 = c0 + r0 * innerOffset + u0 * airWallTop;
                Vector3 rB1 = c1 + r1 * innerOffset + u1 * (wallHeight - 0.15f);
                Vector3 rT1 = c1 + r1 * innerOffset + u1 * airWallTop;

                AddSplitQuad(airVerts, airNorms, airUvs, airTris, rB0, rB1, rT1, rT0, -r0, -r1, -r1, -r0,
                    Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
            }

            Mesh airWallMesh = CreateAndSaveMesh(
                $"{TrackMeshesDir}/MESH_{trackId}_AirWall.asset",
                $"MESH_{trackId}_AirWall",
                airVerts, airNorms, airUvs, airTris);

            var airWallGo = new GameObject("TrackWalls_AirContainment");
            airWallGo.layer = wallLayer;
            airWallGo.transform.SetParent(parent, false);
            MeshCollider airWallCol = airWallGo.AddComponent<MeshCollider>();
            airWallCol.sharedMesh = airWallMesh;
            airWallCol.sharedMaterial = wallPhysMat;

            // 3. Wide 1.45m Red/White FIA Apex Racing Rumble Curbs (Visual Only)
            var curbVerts = new List<Vector3>(n * 8);
            var curbNorms = new List<Vector3>(n * 8);
            var curbUvs = new List<Vector2>(n * 8);
            var curbTris = new List<int>(n * 12);

            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                Vector3 c0 = pts[i] + ups[i] * 0.035f;
                Vector3 c1 = pts[next] + ups[next] * 0.035f;
                Vector3 r0 = rights[i];
                Vector3 r1 = rights[next];
                Vector3 u0 = ups[i];
                Vector3 u1 = ups[next];
                float v0 = cumDist[i] / 3.5f;
                float v1 = cumDist[i + 1] / 3.5f;

                AddSplitQuad(curbVerts, curbNorms, curbUvs, curbTris,
                    c0 - r0 * (halfW + 1.10f), c1 - r1 * (halfW + 1.10f), c1 - r1 * (halfW - 0.35f), c0 - r0 * (halfW - 0.35f),
                    u0, u1, u1, u0,
                    new Vector2(0f, v0), new Vector2(0f, v1), new Vector2(1f, v1), new Vector2(1f, v0));

                AddSplitQuad(curbVerts, curbNorms, curbUvs, curbTris,
                    c0 + r0 * (halfW - 0.35f), c1 + r1 * (halfW - 0.35f), c1 + r1 * (halfW + 1.10f), c0 + r0 * (halfW + 1.10f),
                    u0, u1, u1, u0,
                    new Vector2(0f, v0), new Vector2(0f, v1), new Vector2(1f, v1), new Vector2(1f, v0));
            }

            Mesh curbMesh = CreateAndSaveMesh(
                $"{TrackMeshesDir}/MESH_{trackId}_Curbs.asset",
                $"MESH_{trackId}_Curbs",
                curbVerts, curbNorms, curbUvs, curbTris);

            var curbGo = new GameObject("TrackCurbs_FIA");
            curbGo.transform.SetParent(parent, false);
            curbGo.AddComponent<MeshFilter>().sharedMesh = curbMesh;
            curbGo.AddComponent<MeshRenderer>().sharedMaterial = accentMat;
        }

        private static void AddSplitQuad(
            List<Vector3> verts,
            List<Vector3> norms,
            List<Vector2> uvs,
            List<int> tris,
            Vector3 pA, Vector3 pB, Vector3 pC, Vector3 pD,
            Vector3 nA, Vector3 nB, Vector3 nC, Vector3 nD,
            Vector2 uvA, Vector2 uvB, Vector2 uvC, Vector2 uvD)
        {
            int idx = verts.Count;
            verts.Add(pA); verts.Add(pB); verts.Add(pC); verts.Add(pD);
            norms.Add(nA); norms.Add(nB); norms.Add(nC); norms.Add(nD);
            uvs.Add(uvA); uvs.Add(uvB); uvs.Add(uvC); uvs.Add(uvD);
            tris.Add(idx + 0); tris.Add(idx + 1); tris.Add(idx + 2);
            tris.Add(idx + 0); tris.Add(idx + 2); tris.Add(idx + 3);
        }

        private static Mesh CreateAndSaveMesh(
            string assetPath,
            string meshName,
            List<Vector3> verts,
            List<Vector3> norms,
            List<Vector2> uvs,
            List<int> tris)
        {
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            Mesh mesh = existing != null ? existing : new Mesh();
            mesh.Clear();
            mesh.name = meshName;
            mesh.indexFormat = verts.Count > 60000
                ? UnityEngine.Rendering.IndexFormat.UInt32
                : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();

            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, assetPath);
            }
            else
            {
                EditorUtility.SetDirty(mesh);
            }

            return mesh;
        }

        private static Material EnsureBedrillUrpMaterial()
        {
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(BedrillUrpMatOutPath);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) return AssetDatabase.LoadAssetAtPath<Material>(BedrillMatPath);

            Material src = AssetDatabase.LoadAssetAtPath<Material>(BedrillMatPath);
            Material mat = existing != null ? existing : new Material(urpLit);
            mat.shader = urpLit;

            if (src != null && src.HasProperty("_MainTex"))
            {
                Texture tex = src.GetTexture("_MainTex");
                if (tex != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.15f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.58f);

            if (existing == null) AssetDatabase.CreateAsset(mat, BedrillUrpMatOutPath);
            else EditorUtility.SetDirty(mat);

            return mat;
        }

        private static bool DecorateTrackWithBedrillAssets(
            Transform trackRoot,
            List<Vector3> smoothPts,
            List<Vector3> controlPts,
            int subSteps,
            TrackWaypointPath pathComp,
            float roadWidth,
            Material accentMat,
            Material whiteTrimMat)
        {
            GameObject finishArchPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{BedrillDir}/Arch_banner_finish_free_obs.prefab");
            GameObject sectorArchPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{BedrillDir}/Arch_01_free_obs.prefab");
            GameObject bannerArchPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{BedrillDir}/Arch_for_banner_free_obs.prefab");
            GameObject trafficLightPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{BedrillDir}/Traffic_light_free_obs.prefab");
            GameObject tribunePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{BedrillDir}/Tribune_free_obs.prefab");
            GameObject poleLightPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{BedrillDir}/Pole_light_free_obs.prefab");
            GameObject flagPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{BedrillDir}/Flag_free_obs.prefab");
            GameObject arrow1Prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{BedrillDir}/Arrow_01_free_obs.prefab");
            GameObject arrow2Prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{BedrillDir}/Arrow_02_free_obs.prefab");
            GameObject tirePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{BedrillDir}/Tire_free_obs.prefab");
            GameObject barrierPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{BedrillDir}/Barrier_free_obs.prefab");
            GameObject fencePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{BedrillDir}/Fence_concrete_free_obs.prefab");
            GameObject conePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{BedrillDir}/Cone_free_obs.prefab");
            GameObject signPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{BedrillDir}/Sign_free_obs.prefab");

            if (finishArchPrefab == null && sectorArchPrefab == null && tribunePrefab == null)
            {
                return false;
            }

            Material bedrillMat = EnsureBedrillUrpMaterial();
            var propsGroup = new GameObject("BEDRILL_TrackDecorations").transform;
            propsGroup.SetParent(trackRoot, false);

            int smoothCount = smoothPts.Count;
            float halfW = roadWidth * 0.5f;
            float outerSide = halfW + 7.6f; // Safely outside the halfW + 6.55f outer guardrail!

            // 1. Unified Overhead Start/Finish Gantry + F1 Pit Building Complex + Grandstand Row
            Vector3 startFwd = pathComp.GetTangent(0);
            Quaternion startRot = Quaternion.LookRotation(new Vector3(startFwd.x, 0f, startFwd.z).normalized, Vector3.up);
            Vector3 startRight = Vector3.Cross(Vector3.up, startRot * Vector3.forward).normalized;

            SpawnBedrillStartFinishGantry(
                propsGroup,
                bannerArchPrefab != null ? bannerArchPrefab : sectorArchPrefab,
                finishArchPrefab,
                trafficLightPrefab,
                smoothPts[0],
                startRot,
                roadWidth + 10.0f,
                bedrillMat);

            // 4 Aligned Stadium Grandstands along Left of Main Straight
            float[] standZ = { -70f, -22f, 26f, 74f };
            for (int g = 0; g < standZ.Length; g++)
            {
                Vector3 standPos = smoothPts[0] + (startRot * Vector3.forward) * standZ[g] - startRight * (halfW + 14.5f);
                SpawnBedrillProp(propsGroup, tribunePrefab, $"Bedrill_MainGrandstand_L_{g}", standPos, startRot * Quaternion.Euler(0f, 90f, 0f), 32f, true, false, bedrillMat);
            }

            // Modern Pit Lane Building & Race Control Tower along Right of Main Straight (visual only)
            BuildPitLaneComplex(propsGroup, smoothPts[0], startRot, startRight, halfW, accentMat, whiteTrimMat);

            // 2. Overhead Sector Arches + Curvature-Aware Corner Braking Markers
            for (int i = 0; i < controlPts.Count; i++)
            {
                int idx = (i * subSteps) % smoothCount;
                int midIdx = (idx + subSteps / 2) % smoothCount;
                Vector3 fwd = pathComp.GetTangent(midIdx);
                Quaternion rot = Quaternion.LookRotation(fwd, Vector3.up);

                // 3 Sector Arches spaced evenly around the circuit (~25%, ~50%, ~75%) spanning outside curbs!
                if (i == controlPts.Count / 4 || i == controlPts.Count / 2 || i == (controlPts.Count * 3) / 4)
                {
                    SpawnBedrillProp(propsGroup, sectorArchPrefab, $"Bedrill_SectorArch_{i}", smoothPts[midIdx], rot, roadWidth + 10.5f, true, true, bedrillMat);
                }

                // Measure corner sharpness to place Arrow_01/02 & Tire stacks outside turns
                Vector3 pPrev = controlPts[(i - 1 + controlPts.Count) % controlPts.Count];
                Vector3 pCurr = controlPts[i];
                Vector3 pNext = controlPts[(i + 1) % controlPts.Count];
                Vector3 dIn = new Vector3(pCurr.x - pPrev.x, 0f, pCurr.z - pPrev.z).normalized;
                Vector3 dOut = new Vector3(pNext.x - pCurr.x, 0f, pNext.z - pCurr.z).normalized;
                float turnAngle = Vector3.SignedAngle(dIn, dOut, Vector3.up);

                if (Mathf.Abs(turnAngle) > 14f)
                {
                    float outSign = turnAngle > 0f ? -1f : 1f;
                    for (int a = -1; a <= 1; a++)
                    {
                        int aIdx = (idx + a * 3 + smoothCount) % smoothCount;
                        Vector3 aFwd = pathComp.GetTangent(aIdx);
                        Quaternion aRot = Quaternion.LookRotation(aFwd, Vector3.up);
                        Vector3 aRight = Vector3.Cross(Vector3.up, aFwd).normalized;
                        GameObject arrowP = (Mathf.Abs(a) % 2 == 0 && arrow2Prefab != null) ? arrow2Prefab : arrow1Prefab;
                        Quaternion faceRot = aRot * Quaternion.Euler(0f, outSign < 0f ? 25f : -25f, 0f);
                        SpawnBedrillProp(propsGroup, arrowP, $"Bedrill_TurnArrow_{i}_{a}", smoothPts[aIdx] + aRight * (outSign * (outerSide + 1.0f)) + Vector3.up * 0.04f, faceRot, 3.6f, true, false, bedrillMat);
                        SpawnBedrillProp(propsGroup, tirePrefab, $"Bedrill_TurnTires_{i}_{a}", smoothPts[aIdx] + aRight * (outSign * (outerSide - 0.3f)), aRot, 1.35f, false, false, bedrillMat);
                    }

                    if (i % 3 == 0 && tribunePrefab != null)
                    {
                        Quaternion tribRot = rot * Quaternion.Euler(0f, outSign < 0f ? 90f : -90f, 0f);
                        SpawnBedrillProp(propsGroup, tribunePrefab, $"Bedrill_CornerTribune_{i}", smoothPts[idx] + Vector3.Cross(Vector3.up, pathComp.GetTangent(idx)).normalized * (outSign * (outerSide + 7.5f)), tribRot, 26f, true, false, bedrillMat);
                    }
                }
            }

            // 3. Continuous Trackside Stadium Floodlights, Flags, Barriers, Concrete Fences, Signs & Cones
            for (int si = 4; si < smoothCount; si += 7)
            {
                Vector3 pt = smoothPts[si];
                Vector3 fwd = pathComp.GetTangent(si);
                Quaternion rot = Quaternion.LookRotation(fwd, Vector3.up);
                Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;

                bool leftSide = (si / 7) % 2 == 0;
                Vector3 polePos = pt + (leftSide ? -right : right) * (outerSide + 0.6f);
                Quaternion poleRot = rot * Quaternion.Euler(0f, leftSide ? 90f : -90f, 0f);
                SpawnBedrillProp(propsGroup, poleLightPrefab, $"Bedrill_PoleLight_{si}", polePos, poleRot, 10.5f, false, false, bedrillMat);

                Vector3 oppPos = pt + (leftSide ? right : -right) * (outerSide + 0.7f);
                Quaternion oppRot = rot * Quaternion.Euler(0f, leftSide ? -90f : 90f, 0f);
                int pattern = (si / 7) % 5;
                switch (pattern)
                {
                    case 0:
                        SpawnBedrillProp(propsGroup, barrierPrefab, $"Bedrill_Barrier_{si}", oppPos, rot, 1.45f, false, false, bedrillMat);
                        break;
                    case 1:
                        SpawnBedrillProp(propsGroup, flagPrefab, $"Bedrill_Flag_{si}", oppPos, rot, 5.2f, false, false, bedrillMat);
                        break;
                    case 2:
                        SpawnBedrillProp(propsGroup, fencePrefab, $"Bedrill_Fence_{si}", oppPos, rot, 1.85f, false, false, bedrillMat);
                        break;
                    case 3:
                        SpawnBedrillProp(propsGroup, signPrefab, $"Bedrill_Sign_{si}", oppPos, oppRot, 3.2f, false, false, bedrillMat);
                        break;
                    case 4:
                        SpawnBedrillProp(propsGroup, conePrefab, $"Bedrill_Cone_{si}", oppPos, rot, 1.0f, false, false, bedrillMat);
                        break;
                }
            }

            return finishArchPrefab != null || sectorArchPrefab != null;
        }

        private static void SpawnBedrillStartFinishGantry(
            Transform parent,
            GameObject archPrefab,
            GameObject bannerPrefab,
            GameObject trafficLightPrefab,
            Vector3 startPos,
            Quaternion startRot,
            float targetSpanMeters,
            Material urpMat)
        {
            if (archPrefab == null) return;

            GameObject gantry = PrefabUtility.InstantiatePrefab(archPrefab) as GameObject;
            if (gantry == null) gantry = Object.Instantiate(archPrefab);
            PrefabUtility.UnpackPrefabInstance(gantry, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            gantry.name = "Bedrill_StartFinishGantry";
            gantry.transform.SetParent(parent, false);
            gantry.transform.position = startPos;
            gantry.transform.rotation = startRot;
            gantry.transform.localScale = Vector3.one;

            // Attach Finish Banner & Starting Lights at exact BEDRILL Example.unity overhead local heights BEFORE scaling!
            if (bannerPrefab != null)
            {
                GameObject banner = PrefabUtility.InstantiatePrefab(bannerPrefab) as GameObject;
                if (banner == null) banner = Object.Instantiate(bannerPrefab);
                PrefabUtility.UnpackPrefabInstance(banner, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                banner.name = "Gantry_FinishBanner";
                banner.transform.SetParent(gantry.transform, false);
                banner.transform.localPosition = new Vector3(0f, 3.36f, 0f);
                banner.transform.localRotation = Quaternion.identity;
                banner.transform.localScale = Vector3.one;
            }

            if (trafficLightPrefab != null)
            {
                GameObject lights = PrefabUtility.InstantiatePrefab(trafficLightPrefab) as GameObject;
                if (lights == null) lights = Object.Instantiate(trafficLightPrefab);
                PrefabUtility.UnpackPrefabInstance(lights, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                lights.name = "Gantry_StartLights";
                lights.transform.SetParent(gantry.transform, false);
                lights.transform.localPosition = new Vector3(0f, 3.25f, -0.20f);
                lights.transform.localRotation = Quaternion.identity;
                lights.transform.localScale = Vector3.one;
            }

            Collider[] cols = gantry.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null) Object.DestroyImmediate(cols[i]);
            }

            if (urpMat != null)
            {
                Renderer[] renderers = gantry.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] == null) continue;
                    Material[] mats = new Material[renderers[i].sharedMaterials.Length];
                    for (int m = 0; m < mats.Length; m++) mats[m] = urpMat;
                    renderers[i].sharedMaterials = mats;
                }
            }

            // Measure local-space bounds at identity rotation so E-W & diagonal road headings never flip or shrink the gantry!
            gantry.transform.rotation = Quaternion.identity;
            gantry.transform.localScale = Vector3.one;

            if (ComputeHierarchyMeshBounds(gantry, out Bounds localB))
            {
                Quaternion localOrient = localB.size.z > localB.size.x * 1.15f
                    ? Quaternion.Euler(0f, 90f, 0f)
                    : Quaternion.identity;
                float refWidth = Mathf.Max(0.1f, Mathf.Max(localB.size.x, localB.size.z));
                float scale = Mathf.Clamp(targetSpanMeters / refWidth, 0.05f, 6.0f);

                gantry.transform.rotation = startRot * localOrient;
                gantry.transform.localScale = Vector3.one * scale;

                if (ComputeHierarchyMeshBounds(gantry, out Bounds finalB))
                {
                    Vector3 shift = new Vector3(
                        startPos.x - finalB.center.x,
                        startPos.y - finalB.min.y,
                        startPos.z - finalB.center.z);
                    gantry.transform.position += shift;
                }
            }
            else
            {
                gantry.transform.rotation = startRot;
            }
        }

        private static void BuildPitLaneComplex(
            Transform parent,
            Vector3 startPos,
            Quaternion startRot,
            Vector3 startRight,
            float halfW,
            Material accentMat,
            Material whiteMat)
        {
            var pitRoot = new GameObject("GP_PitComplex");
            pitRoot.transform.SetParent(parent, false);
            pitRoot.transform.position = startPos + startRight * (halfW + 15.5f) - (startRot * Vector3.forward) * 15f;
            pitRoot.transform.rotation = startRot;

            Material bodyMat = CreateLitMat($"{MaterialsDir}/MAT_PitBuilding_Wall.mat", "#D5DCE6", 0.08f, 0.35f, false);
            Material darkGlassMat = CreateLitMat($"{MaterialsDir}/MAT_PitBuilding_Glass.mat", "#162133", 0.35f, 0.85f, false);
            Material roofMat = CreateLitMat($"{MaterialsDir}/MAT_PitBuilding_Roof.mat", "#222A38", 0.25f, 0.55f, false);

            // Main Pit Garage Structure (110m long, 7m tall)
            CreateVisualPrimitive("PitMainBlock", PrimitiveType.Cube, pitRoot.transform, new Vector3(4.5f, 3.5f, 0f), new Vector3(12f, 7f, 110f), bodyMat);
            CreateVisualPrimitive("PitOverhangRoof", PrimitiveType.Cube, pitRoot.transform, new Vector3(-2.5f, 4.6f, 0f), new Vector3(6.5f, 0.45f, 112f), roofMat);
            CreateVisualPrimitive("PitRoofAccent", PrimitiveType.Cube, pitRoot.transform, new Vector3(-5.8f, 4.6f, 0f), new Vector3(0.25f, 0.35f, 112f), accentMat);

            // 8 Pit Garage Bays along the Pit Straight
            for (int bay = 0; bay < 8; bay++)
            {
                float zOff = -42f + bay * 12f;
                CreateVisualPrimitive($"PitBay_{bay}", PrimitiveType.Cube, pitRoot.transform, new Vector3(-1.4f, 1.6f, zOff), new Vector3(0.4f, 3.2f, 8.2f), roofMat);
                CreateVisualPrimitive($"PitWindow_{bay}", PrimitiveType.Cube, pitRoot.transform, new Vector3(-1.55f, 5.7f, zOff), new Vector3(0.3f, 1.6f, 9.5f), darkGlassMat);
            }

            // 3-Story Race Control Tower overlooking the Start/Finish Line
            CreateVisualPrimitive("RaceControlTower_Core", PrimitiveType.Cube, pitRoot.transform, new Vector3(5.0f, 11.5f, 16f), new Vector3(10f, 9f, 14f), bodyMat);
            CreateVisualPrimitive("RaceControlTower_Glass", PrimitiveType.Cube, pitRoot.transform, new Vector3(-0.1f, 13.0f, 16f), new Vector3(0.5f, 3.6f, 12.5f), darkGlassMat);
            CreateVisualPrimitive("RaceControlTower_Roof", PrimitiveType.Cube, pitRoot.transform, new Vector3(4.2f, 16.3f, 16f), new Vector3(11.5f, 0.6f, 15.5f), whiteMat);
            CreateVisualPrimitive("RaceControlTower_Neon", PrimitiveType.Cube, pitRoot.transform, new Vector3(-1.6f, 16.3f, 16f), new Vector3(0.3f, 0.4f, 15.5f), accentMat);
        }

        private static GameObject SpawnBedrillProp(
            Transform parent,
            GameObject prefab,
            string instanceName,
            Vector3 baseWorldPos,
            Quaternion baseRot,
            float targetSizeMeters,
            bool normalizeByWidth,
            bool spanAcrossRoad,
            Material urpMat)
        {
            if (prefab == null) return null;

            GameObject go = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (go == null) go = Object.Instantiate(prefab);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            go.name = instanceName;
            go.transform.SetParent(parent, false);
            go.transform.position = baseWorldPos;
            go.transform.rotation = baseRot;
            go.transform.localScale = Vector3.one;

            // Visual circuit props must never interfere with TrackWalls/VehiclePhysics colliders
            Collider[] cols = go.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null) Object.DestroyImmediate(cols[i]);
            }

            if (urpMat != null)
            {
                Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] == null) continue;
                    Material[] mats = new Material[renderers[i].sharedMaterials.Length];
                    for (int m = 0; m < mats.Length; m++) mats[m] = urpMat;
                    renderers[i].sharedMaterials = mats;
                }
            }

            // Measure local-space bounds at identity rotation so E-W / diagonal roads NEVER flip spanAcrossRoad props!
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            if (ComputeHierarchyMeshBounds(go, out Bounds localB))
            {
                Quaternion localOrient = (spanAcrossRoad && localB.size.z > localB.size.x * 1.15f)
                    ? Quaternion.Euler(0f, 90f, 0f)
                    : Quaternion.identity;

                float refDim = (spanAcrossRoad || normalizeByWidth || localB.size.y < 0.35f)
                    ? Mathf.Max(0.1f, Mathf.Max(localB.size.x, localB.size.z))
                    : Mathf.Max(0.1f, localB.size.y);
                float scale = Mathf.Clamp(targetSizeMeters / refDim, 0.05f, 6.0f);

                go.transform.rotation = baseRot * localOrient;
                go.transform.localScale = Vector3.one * scale;

                if (ComputeHierarchyMeshBounds(go, out Bounds finalB))
                {
                    Vector3 shift = new Vector3(0f, baseWorldPos.y - finalB.min.y, 0f);
                    if (spanAcrossRoad)
                    {
                        shift.x = baseWorldPos.x - finalB.center.x;
                        shift.z = baseWorldPos.z - finalB.center.z;
                    }

                    go.transform.position += shift;
                }
            }
            else
            {
                go.transform.rotation = baseRot;
            }

            return go;
        }

        private static void CreateInputEventSystem(InputActionAsset inputAsset)
        {
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            InputSystemUIInputModule uiModule = go.AddComponent<InputSystemUIInputModule>();
            if (inputAsset == null) return;

            uiModule.actionsAsset = inputAsset;
            var refs = new Dictionary<string, InputActionReference>(StringComparer.OrdinalIgnoreCase);
            Object[] subs = AssetDatabase.LoadAllAssetsAtPath(InputActionsPath);
            if (subs != null)
            {
                for (int i = 0; i < subs.Length; i++)
                {
                    if (subs[i] is InputActionReference ar && ar.action?.actionMap != null)
                    {
                        refs[$"{ar.action.actionMap.name}/{ar.action.name}"] = ar;
                    }
                }
            }

            if (refs.TryGetValue("UI/Point", out var p)) uiModule.point = p;
            if (refs.TryGetValue("UI/Click", out var c)) uiModule.leftClick = c;
            if (refs.TryGetValue("UI/Navigate", out var n)) uiModule.move = n;
            if (refs.TryGetValue("UI/Submit", out var s)) uiModule.submit = s;
            if (refs.TryGetValue("UI/Cancel", out var ca)) uiModule.cancel = ca;
        }

        private static Transform CreateChild(string name, Transform parent, Vector3 localPos, int layer)
        {
            var go = new GameObject(name);
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        private static Renderer CreateVisualPrimitive(string name, PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            Collider col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            Renderer r = go.GetComponent<Renderer>();
            if (mat != null && r != null) r.sharedMaterial = mat;
            return r;
        }

        private static Transform CreateWheelVisual(string name, Transform parent, Vector3 pos, Material wheelMat)
        {
            var pivot = new GameObject(name);
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = pos;
            GameObject mesh = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            mesh.name = "Mesh";
            mesh.transform.SetParent(pivot.transform, false);
            mesh.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            mesh.transform.localScale = new Vector3(0.72f, 0.13f, 0.72f);
            Collider col = mesh.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            if (wheelMat != null) mesh.GetComponent<Renderer>().sharedMaterial = wheelMat;
            return pivot.transform;
        }

        private static void CreateWallSegment(string name, Transform parent, Vector3 pos, Quaternion rot, Vector3 scale, int layer, Material mat, PhysicsMaterial pmat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Collider c = go.GetComponent<Collider>();
            if (c != null) c.sharedMaterial = pmat;
        }

        private static void CreateVisualBox(string name, Transform parent, Vector3 pos, Quaternion rot, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = scale;
            Collider col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void CreateArch(Transform parent, Vector3 pos, Quaternion rot, float width, Material mat)
        {
            var g = new GameObject("StartFinishArch");
            g.transform.SetParent(parent, false);
            g.transform.SetPositionAndRotation(pos, rot);
            float hw = width * 0.5f + 0.5f;
            CreateVisualPrimitive("Pillar_L", PrimitiveType.Cube, g.transform, new Vector3(-hw, 3.5f, 0f), new Vector3(0.8f, 7f, 0.8f), mat);
            CreateVisualPrimitive("Pillar_R", PrimitiveType.Cube, g.transform, new Vector3(hw, 3.5f, 0f), new Vector3(0.8f, 7f, 0.8f), mat);
            CreateVisualPrimitive("Banner", PrimitiveType.Cube, g.transform, new Vector3(0f, 6.8f, 0f), new Vector3(width + 2f, 0.9f, 0.9f), mat);
        }

        private static Canvas CreateCanvas(string name, Transform parent)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            Canvas c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler cs = go.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920f, 1080f);
            cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            cs.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return c;
        }

        private static RectTransform UIPanel(string name, Transform parent, Color col)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = col;
            return go.GetComponent<RectTransform>();
        }

        private static void BorderLeft(RectTransform parent, Color col, float w)
        {
            RectTransform b = UIPanel("AccentBorder", parent, col);
            b.anchorMin = Vector2.zero;
            b.anchorMax = new Vector2(0f, 1f);
            b.offsetMin = Vector2.zero;
            b.offsetMax = new Vector2(w, 0f);
        }

        private static TMP_Text UILabel(string name, Transform parent, string text, float size, FontStyles style, Color col, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI t = go.GetComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = col;
            t.alignment = align;
            t.textWrappingMode = TextWrappingModes.Normal;
            return t;
        }

        private static Button UIButton(string name, Transform parent, string label, Color bg, Color accent, Color txtCol, float size)
            => UIButton(name, parent, label, bg, accent, txtCol, size, out _);

        private static Button UIButton(string name, Transform parent, string label, Color bg, Color accent, Color txtCol, float size, out TMP_Text outLbl)
        {
            RectTransform r = UIPanel(name, parent, bg);
            Button btn = r.gameObject.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = bg;
            cb.highlightedColor = Color.Lerp(bg, accent, 0.35f);
            cb.pressedColor = accent;
            cb.selectedColor = Color.Lerp(bg, accent, 0.25f);
            btn.colors = cb;
            BorderLeft(r, accent, 5f);
            outLbl = UILabel("Label", r, label, size, FontStyles.Bold | FontStyles.Italic, txtCol, TextAlignmentOptions.Center);
            Stretch(outLbl.rectTransform);
            return btn;
        }

        private static void UIStatBar(Transform parent, string name, string label, float topY, Color barCol, out Image fillImg, out TMP_Text valTxt)
        {
            RectTransform row = UIPanel($"Stat_{name}", parent, Color.clear);
            Rect(row, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, topY - 40f), new Vector2(-24f, topY));
            TMP_Text lbl = UILabel("Label", row, label, 16, FontStyles.Bold, CoolSteel, TextAlignmentOptions.Left);
            Rect(lbl.rectTransform, new Vector2(0f, 0f), new Vector2(0.36f, 1f), Vector2.zero, Vector2.zero);
            RectTransform track = UIPanel("Track", row, CarbonSlate);
            Rect(track, new Vector2(0.38f, 0.25f), new Vector2(0.78f, 0.75f), Vector2.zero, Vector2.zero);
            RectTransform fill = UIPanel("Fill", track, barCol);
            Stretch(fill);
            fillImg = fill.GetComponent<Image>();
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            valTxt = UILabel("Value", row, "0", 16, FontStyles.Bold, PureFrost, TextAlignmentOptions.Right);
            Rect(valTxt.rectTransform, new Vector2(0.80f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
        }

        private static void UISliderRow(Transform parent, string name, string label, float topY, float min, float max, out Slider slider, out TMP_Text valTxt)
        {
            RectTransform row = UIPanel($"Row_{name}", parent, Color.clear);
            Rect(row, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(32f, topY - 42f), new Vector2(-32f, topY));
            TMP_Text lbl = UILabel("Label", row, label, 18, FontStyles.Bold, PureFrost, TextAlignmentOptions.Left);
            Rect(lbl.rectTransform, new Vector2(0f, 0f), new Vector2(0.42f, 1f), Vector2.zero, Vector2.zero);

            RectTransform sRect = UIPanel($"Slider_{name}", row, Color.clear);
            Rect(sRect, new Vector2(0.44f, 0.2f), new Vector2(0.86f, 0.8f), Vector2.zero, Vector2.zero);
            slider = sRect.gameObject.AddComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;

            RectTransform bg = UIPanel("Background", sRect, CarbonSlate);
            Rect(bg, new Vector2(0f, 0.3f), new Vector2(1f, 0.7f), Vector2.zero, Vector2.zero);
            RectTransform fillArea = UIPanel("Fill Area", sRect, Color.clear);
            Stretch(fillArea);
            RectTransform fill = UIPanel("Fill", fillArea, NeonCyan);
            Stretch(fill);
            slider.fillRect = fill;

            RectTransform handleArea = UIPanel("Handle Slide Area", sRect, Color.clear);
            Stretch(handleArea);
            RectTransform handle = UIPanel("Handle", handleArea, PureFrost);
            handle.sizeDelta = new Vector2(16f, 24f);
            slider.handleRect = handle;
            slider.targetGraphic = handle.GetComponent<Image>();

            valTxt = UILabel("Val", row, "100%", 18, FontStyles.Bold, NeonCyan, TextAlignmentOptions.Right);
            Rect(valTxt.rectTransform, new Vector2(0.88f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
        }

        private static TMP_Dropdown UIDropdownRow(Transform parent, string name, string label, float topY)
        {
            RectTransform row = UIPanel($"Row_{name}", parent, Color.clear);
            Rect(row, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(32f, topY - 46f), new Vector2(-32f, topY));
            TMP_Text lbl = UILabel("Label", row, label, 18, FontStyles.Bold, PureFrost, TextAlignmentOptions.Left);
            Rect(lbl.rectTransform, new Vector2(0f, 0f), new Vector2(0.42f, 1f), Vector2.zero, Vector2.zero);

            RectTransform ddRect = UIPanel($"Dropdown_{name}", row, CarbonSlate);
            Rect(ddRect, new Vector2(0.44f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            TMP_Dropdown dd = ddRect.gameObject.AddComponent<TMP_Dropdown>();

            TMP_Text cap = UILabel("Label", ddRect, "Option", 18, FontStyles.Normal, PureFrost, TextAlignmentOptions.Left);
            Rect(cap.rectTransform, Vector2.zero, Vector2.one, new Vector2(14f, 4f), new Vector2(-32f, -4f));
            dd.captionText = cap;

            TMP_Text arrow = UILabel("Arrow", ddRect, "v", 16, FontStyles.Bold, NeonCyan, TextAlignmentOptions.Center);
            Rect(arrow.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-28f, 0f), new Vector2(-6f, 0f));

            RectTransform template = UIPanel("Template", ddRect, ObsidianDeep);
            Rect(template, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, -160f), new Vector2(0f, -2f));
            ScrollRect sr = template.gameObject.AddComponent<ScrollRect>();
            RectTransform vp = UIPanel("Viewport", template, Color.white);
            Stretch(vp);
            Mask mask = vp.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            RectTransform content = UIPanel("Content", vp, Color.clear);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = new Vector2(0f, 34f);

            RectTransform item = UIPanel("Item", content, CarbonSlate);
            Rect(item, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, -17f), new Vector2(0f, 17f));
            Toggle it = item.gameObject.AddComponent<Toggle>();
            RectTransform iBg = UIPanel("Item Background", item, CarbonSlate);
            Stretch(iBg);
            RectTransform iChk = UIPanel("Item Checkmark", item, new Color(NeonCyan.r, NeonCyan.g, NeonCyan.b, 0.28f));
            Stretch(iChk);
            TMP_Text iLbl = UILabel("Item Label", item, "Option", 17, FontStyles.Normal, PureFrost, TextAlignmentOptions.Left);
            Rect(iLbl.rectTransform, Vector2.zero, Vector2.one, new Vector2(14f, 0f), new Vector2(-10f, 0f));
            it.targetGraphic = iBg.GetComponent<Image>();
            it.graphic = iChk.GetComponent<Image>();

            sr.content = content;
            sr.viewport = vp;
            sr.horizontal = false;
            dd.template = template;
            dd.itemText = iLbl;
            template.gameObject.SetActive(false);
            return dd;
        }

        private static Toggle UIToggleRow(Transform parent, string name, string label, float topY)
        {
            RectTransform row = UIPanel($"Row_{name}", parent, Color.clear);
            Rect(row, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(32f, topY - 40f), new Vector2(-32f, topY));
            TMP_Text lbl = UILabel("Label", row, label, 18, FontStyles.Bold, PureFrost, TextAlignmentOptions.Left);
            Rect(lbl.rectTransform, new Vector2(0f, 0f), new Vector2(0.42f, 1f), Vector2.zero, Vector2.zero);

            RectTransform tGo = UIPanel($"Toggle_{name}", row, Color.clear);
            Rect(tGo, new Vector2(0.44f, 0.5f), new Vector2(0.44f, 0.5f), new Vector2(0f, -15f), new Vector2(30f, 15f));
            Toggle t = tGo.gameObject.AddComponent<Toggle>();
            RectTransform bg = UIPanel("Background", tGo, CarbonSlate);
            Stretch(bg);
            RectTransform chk = UIPanel("Checkmark", bg, NeonCyan);
            Rect(chk, new Vector2(0.2f, 0.2f), new Vector2(0.8f, 0.8f), Vector2.zero, Vector2.zero);
            t.targetGraphic = bg.GetComponent<Image>();
            t.graphic = chk.GetComponent<Image>();
            return t;
        }

        private static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
        }

        private static void Rect(RectTransform r, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            r.anchorMin = aMin;
            r.anchorMax = aMax;
            r.offsetMin = oMin;
            r.offsetMax = oMax;
        }

        private static Color Hex(string hex, float a)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            c.a = a;
            return c;
        }
    }
}
