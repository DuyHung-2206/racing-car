using System;
using System.Collections.Generic;
using System.IO;
using NextSpeed.Core;
using NextSpeed.Input;
using NextSpeed.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NextSpeed.Editor
{
    /// <summary>
    /// Automates PLAN 02 project configuration, TMP resource import, 5-scene creation,
    /// Build Settings registration, diagnostics, and Windows 64-bit standalone builds.
    /// </summary>
    public static class Plan02SetupTool
    {
        private const string ScenesFolder = "Assets/_Project/Scenes";
        private const string InputActionsPath = "Assets/_Project/Settings/Input/NextSpeed_InputActions.inputactions";
        private const string TmpSettingsCheckPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        private const string WindowsBuildOutputPath = "Builds/Windows64/NEXT SPEED.exe";

        private static readonly string[] SceneOrderPaths =
        {
            $"{ScenesFolder}/{SceneNames.Bootstrap}.unity",
            $"{ScenesFolder}/{SceneNames.MainMenu}.unity",
            $"{ScenesFolder}/{SceneNames.Garage}.unity",
            $"{ScenesFolder}/{SceneNames.RaceCity}.unity",
            $"{ScenesFolder}/{SceneNames.TestVehicle}.unity"
        };

        // Futuristic Racing Palette (matches PLAN_01_UI_UX_Specification)
        private static readonly Color ObsidianNavy = HexColor("#0A0E17", 0.94f);
        private static readonly Color ObsidianDeep = HexColor("#070A12", 1.00f);
        private static readonly Color CarbonSlate = HexColor("#161E2E", 0.96f);
        private static readonly Color NeonCyan = HexColor("#00E5FF", 1.00f);
        private static readonly Color ElectricAmber = HexColor("#FF9E00", 1.00f);
        private static readonly Color CrimsonPulse = HexColor("#FF2A55", 1.00f);
        private static readonly Color PureFrost = HexColor("#F4F7FA", 1.00f);
        private static readonly Color CoolSteel = HexColor("#8E9BB0", 1.00f);

        [MenuItem("NEXT SPEED/PLAN 02/1. Run Full Setup (Settings + TMP + 5 Scenes)")]
        public static void RunFullPlan02Setup()
        {
            Debug.Log("[NEXT SPEED][PLAN 02] Starting full PLAN 02 setup...");
            EnsureFolderStructure();
            ConfigureProjectAndBuildSettings();
            ConfigureTimeAndTagManagers();
            EnsureTmpEssentialResources();
            AssetDatabase.Refresh();

            CreateAllScenes();
            RegisterBuildScenes();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            VerifySetupDiagnostics();
            Debug.Log("[NEXT SPEED][PLAN 02] Full PLAN 02 setup completed.");
        }

        [MenuItem("NEXT SPEED/PLAN 02/2. Build Windows 64-bit")]
        public static void BuildWindows64()
        {
            for (int i = 0; i < SceneOrderPaths.Length; i++)
            {
                if (!File.Exists(SceneOrderPaths[i]))
                {
                    Debug.LogWarning($"[NEXT SPEED][PLAN 02] Missing scene '{SceneOrderPaths[i]}'. Running full setup first.");
                    RunFullPlan02Setup();
                    break;
                }
            }

            RegisterBuildScenes();
            EnsureWindows64Target();

            string buildDir = Path.GetDirectoryName(WindowsBuildOutputPath);
            if (!string.IsNullOrEmpty(buildDir) && !Directory.Exists(buildDir))
            {
                Directory.CreateDirectory(buildDir);
            }

            var options = new BuildPlayerOptions
            {
                scenes = SceneOrderPaths,
                locationPathName = WindowsBuildOutputPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            Debug.Log($"[NEXT SPEED][PLAN 02] Windows Build Result={summary.result}, Errors={summary.totalErrors}, Warnings={summary.totalWarnings}, Size={summary.totalSize} bytes, Output={summary.outputPath}");

            if (summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException($"Windows 64-bit build failed with result '{summary.result}' (Errors: {summary.totalErrors}).");
            }
        }

        [MenuItem("NEXT SPEED/PLAN 02/3. Verify Setup Diagnostics")]
        public static void VerifySetupDiagnostics()
        {
            bool hasInputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath) != null;
            bool hasTmpSettings = File.Exists(TmpSettingsCheckPath);
            Type cinemachineType = Type.GetType("Unity.Cinemachine.CinemachineCamera, Unity.Cinemachine");
            bool hasCinemachine = cinemachineType != null;
            bool hasUrp = UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline != null;

            int registeredCount = EditorBuildSettings.scenes != null ? EditorBuildSettings.scenes.Length : 0;
            Debug.Log(
                $"[NEXT SPEED][PLAN 02] Diagnostics -> " +
                $"Product='{PlayerSettings.productName}', Company='{PlayerSettings.companyName}', " +
                $"FixedDelta={Time.fixedDeltaTime:F3}s, URP={(hasUrp ? "Active" : "Default/Check Quality")}, " +
                $"InputActions={hasInputAsset}, TMP={hasTmpSettings}, Cinemachine={hasCinemachine}, " +
                $"BuildScenes={registeredCount}");
        }

        private static void EnsureFolderStructure()
        {
            if (!AssetDatabase.IsValidFolder(ScenesFolder))
            {
                Directory.CreateDirectory(ScenesFolder);
            }
        }

        private static void ConfigureProjectAndBuildSettings()
        {
            PlayerSettings.productName = "NEXT SPEED";
            PlayerSettings.companyName = "NextSpeed Studio";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = false;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.allowFullscreenSwitch = true;
            PlayerSettings.runInBackground = false;
            PlayerSettings.SetArchitecture(NamedBuildTarget.Standalone, 1); // 1 = x86_64

            EditorSettings.serializationMode = SerializationMode.ForceText;
            EnsureWindows64Target();

            UnityEngine.Object[] vcsAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/VersionControlSettings.asset");
            if (vcsAssets != null && vcsAssets.Length > 0)
            {
                var vcsSo = new SerializedObject(vcsAssets[0]);
                SerializedProperty modeProp = vcsSo.FindProperty("m_Mode");
                if (modeProp != null)
                {
                    modeProp.stringValue = "Visible Meta Files";
                    vcsSo.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        private static void EnsureWindows64Target()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
            }
        }

        private static void ConfigureTimeAndTagManagers()
        {
            UnityEngine.Object[] timeAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TimeManager.asset");
            if (timeAssets != null && timeAssets.Length > 0)
            {
                var timeSo = new SerializedObject(timeAssets[0]);
                SerializedProperty fixedProp = timeSo.FindProperty("Fixed Timestep");
                SerializedProperty maxProp = timeSo.FindProperty("Maximum Allowed Timestep");
                if (fixedProp != null) fixedProp.floatValue = 0.01f;
                if (maxProp != null) maxProp.floatValue = 0.05f;
                timeSo.ApplyModifiedPropertiesWithoutUndo();
            }

            UnityEngine.Object[] tagAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (tagAssets != null && tagAssets.Length > 0)
            {
                var tagSo = new SerializedObject(tagAssets[0]);
                SerializedProperty tagsProp = tagSo.FindProperty("tags");
                AddTagIfMissing(tagsProp, "Player");
                AddTagIfMissing(tagsProp, "AIOpponent");
                AddTagIfMissing(tagsProp, "RespawnAnchor");

                SerializedProperty layersProp = tagSo.FindProperty("layers");
                SetLayerName(layersProp, 6, "TrackGround");
                SetLayerName(layersProp, 7, "TrackWall");
                SetLayerName(layersProp, 8, "VehicleBody");
                SetLayerName(layersProp, 9, "VehicleGhost");
                SetLayerName(layersProp, 10, "TriggerZone");
                SetLayerName(layersProp, 11, "CameraBlocker");

                tagSo.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void AddTagIfMissing(SerializedProperty tagsProp, string tag)
        {
            if (tagsProp == null) return;
            for (int i = 0; i < tagsProp.arraySize; i++)
            {
                if (tagsProp.GetArrayElementAtIndex(i).stringValue == tag)
                {
                    return;
                }
            }

            int idx = tagsProp.arraySize;
            tagsProp.InsertArrayElementAtIndex(idx);
            tagsProp.GetArrayElementAtIndex(idx).stringValue = tag;
        }

        private static void SetLayerName(SerializedProperty layersProp, int index, string layerName)
        {
            if (layersProp == null || index < 0 || index >= layersProp.arraySize) return;
            SerializedProperty element = layersProp.GetArrayElementAtIndex(index);
            if (string.IsNullOrEmpty(element.stringValue) || element.stringValue == layerName)
            {
                element.stringValue = layerName;
            }
        }

        private static void EnsureTmpEssentialResources()
        {
            if (File.Exists(TmpSettingsCheckPath))
            {
                return;
            }

            string tmpPackage = Path.Combine(
                EditorApplication.applicationContentsPath,
                "Resources",
                "PackageManager",
                "BuiltInPackages",
                "com.unity.ugui",
                "Package Resources",
                "TMP Essential Resources.unitypackage");

            if (File.Exists(tmpPackage))
            {
                AssetDatabase.ImportPackage(tmpPackage, false);
                Debug.Log("[NEXT SPEED][PLAN 02] Imported TMP Essential Resources.");
            }
            else
            {
                Debug.LogWarning($"[NEXT SPEED][PLAN 02] Could not locate TMP Essential Resources at: {tmpPackage}");
            }
        }

        private static void CreateAllScenes()
        {
            InputActionAsset inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            if (inputAsset == null)
            {
                throw new InvalidOperationException($"Missing InputActions asset at '{InputActionsPath}'.");
            }

            CreateBootstrapScene(SceneOrderPaths[0], inputAsset);
            CreateMainMenuScene(SceneOrderPaths[1], inputAsset);
            CreateGaragePlaceholderScene(SceneOrderPaths[2], inputAsset);
            CreateRaceCityPlaceholderScene(SceneOrderPaths[3], inputAsset);
            CreateTestVehicleScene(SceneOrderPaths[4]);
        }

        private static void RegisterBuildScenes()
        {
            var scenes = new EditorBuildSettingsScene[SceneOrderPaths.Length];
            for (int i = 0; i < SceneOrderPaths.Length; i++)
            {
                scenes[i] = new EditorBuildSettingsScene(SceneOrderPaths[i], true);
            }

            EditorBuildSettings.scenes = scenes;
        }

        private static void CreateBootstrapScene(string scenePath, InputActionAsset inputAsset)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera("BootstrapCamera", ObsidianDeep);

            var root = new GameObject("GameBootstrapper");
            root.AddComponent<GameSettings>();
            root.AddComponent<AudioManager>();
            root.AddComponent<GameManager>();
            root.AddComponent<SceneLoader>();
            root.AddComponent<ApplicationManager>();
            InputManager inputMgr = root.AddComponent<InputManager>();
            inputMgr.SetInputActionsAsset(inputAsset);
            root.AddComponent<GameBootstrapper>();

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void CreateMainMenuScene(string scenePath, InputActionAsset inputAsset)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera("MainCamera", ObsidianDeep);
            CreateDirectionalLight();
            CreateInputEventSystem(inputAsset);

            Canvas canvas = CreateCanvas("MainMenu_Canvas");

            // Background backdrop
            RectTransform bg = CreatePanel("Background", canvas.transform, ObsidianDeep);
            StretchFull(bg);

            // Diagonal futuristic accent strip
            RectTransform accentBar = CreatePanel("AccentStrip", bg, new Color(NeonCyan.r, NeonCyan.g, NeonCyan.b, 0.14f));
            accentBar.anchorMin = new Vector2(0.40f, 0f);
            accentBar.anchorMax = new Vector2(1f, 1f);
            accentBar.offsetMin = Vector2.zero;
            accentBar.offsetMax = Vector2.zero;

            // Header bar (top right status)
            TMP_Text editionTag = CreateLabel("HeaderTag", bg, "PC WINDOWS EDITION // PLAN 02 BUILD", 18, FontStyles.Bold, CoolSteel, TextAlignmentOptions.Right);
            SetAnchorRect(editionTag.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-560f, -64f), new Vector2(-48f, -24f));

            // Left Navigation Column
            RectTransform navCol = CreatePanel("NavigationPanel", bg, ObsidianNavy);
            SetAnchorRect(navCol, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(48f, 48f), new Vector2(540f, -48f));
            AddAccentBorderLeft(navCol, NeonCyan, 6f);

            TMP_Text logo = CreateLabel("Logo_NEXT_SPEED", navCol, "NEXT SPEED", 58, FontStyles.Bold | FontStyles.Italic, PureFrost, TextAlignmentOptions.Left);
            SetAnchorRect(logo.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(36f, -120f), new Vector2(-24f, -36f));

            TMP_Text subLogo = CreateLabel("Logo_Sub", navCol, "3D ARCADE RACING", 20, FontStyles.Bold, NeonCyan, TextAlignmentOptions.Left);
            SetAnchorRect(subLogo.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(38f, -156f), new Vector2(-24f, -122f));

            Button playBtn = CreateButton("Btn_Play", navCol, "PLAY", CarbonSlate, NeonCyan, PureFrost, 26);
            SetAnchorRect(playBtn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(36f, -270f), new Vector2(-36f, -200f));

            Button garageBtn = CreateButton("Btn_Garage", navCol, "GARAGE", CarbonSlate, CoolSteel, PureFrost, 24);
            SetAnchorRect(garageBtn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(36f, -356f), new Vector2(-36f, -290f));

            Button careerBtn = CreateButton("Btn_Career", navCol, "CAREER", CarbonSlate, CoolSteel, PureFrost, 24);
            SetAnchorRect(careerBtn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(36f, -442f), new Vector2(-36f, -376f));

            Button settingsBtn = CreateButton("Btn_Settings", navCol, "SETTINGS", CarbonSlate, CoolSteel, PureFrost, 24);
            SetAnchorRect(settingsBtn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(36f, -528f), new Vector2(-36f, -462f));

            Button exitBtn = CreateButton("Btn_Exit", navCol, "EXIT", CarbonSlate, CrimsonPulse, PureFrost, 24);
            SetAnchorRect(exitBtn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(36f, 36f), new Vector2(-36f, 102f));

            // Right Showcase Card
            RectTransform showcase = CreatePanel("ShowcaseInfoCard", bg, ObsidianNavy);
            SetAnchorRect(showcase, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-560f, 48f), new Vector2(-48f, 250f));
            AddAccentBorderLeft(showcase, ElectricAmber, 5f);

            TMP_Text showcaseTitle = CreateLabel("ShowcaseTitle", showcase, "NS-01 APEX GT  [CLASS C]", 28, FontStyles.Bold | FontStyles.Italic, PureFrost, TextAlignmentOptions.Left);
            SetAnchorRect(showcaseTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -66f), new Vector2(-24f, -20f));

            TMP_Text showcaseDesc = CreateLabel(
                "ShowcaseDesc",
                showcase,
                "Base Top Speed: 240 km/h  |  0-100 km/h: 3.4s\nSystem Ready: Core + Input + URP Foundation\n(3D Showcase activates in PLAN 11)",
                19,
                FontStyles.Normal,
                CoolSteel,
                TextAlignmentOptions.TopLeft);
            SetAnchorRect(showcaseDesc.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(28f, 20f), new Vector2(-24f, -76f));

            // Career Placeholder Overlay
            RectTransform careerPanel = CreatePanel("CareerPlaceholderPanel", bg, ObsidianNavy);
            SetAnchorRect(careerPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-360f, -200f), new Vector2(360f, 200f));
            AddAccentBorderLeft(careerPanel, ElectricAmber, 6f);

            TMP_Text careerTitle = CreateLabel("CareerTitle", careerPanel, "CAREER MODE — PLACEHOLDER", 30, FontStyles.Bold | FontStyles.Italic, ElectricAmber, TextAlignmentOptions.Center);
            SetAnchorRect(careerTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -90f), new Vector2(-24f, -28f));

            TMP_Text careerBody = CreateLabel(
                "CareerBody",
                careerPanel,
                "Career progression, event tiers, and unlock rewards will be implemented in PLAN 12.\nUse PLAY to test the Race City placeholder scene.",
                20,
                FontStyles.Normal,
                PureFrost,
                TextAlignmentOptions.Center);
            SetAnchorRect(careerBody.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(32f, 100f), new Vector2(-32f, -100f));

            Button careerBackBtn = CreateButton("Btn_CareerBack", careerPanel, "BACK", CarbonSlate, NeonCyan, PureFrost, 22);
            SetAnchorRect(careerBackBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-130f, 28f), new Vector2(130f, 84f));
            careerPanel.gameObject.SetActive(false);

            // Settings Panel
            SettingsPanelController settingsController = BuildSettingsPanel(bg);
            settingsController.gameObject.SetActive(false);

            // Wire MainMenuController
            MainMenuController controller = canvas.gameObject.AddComponent<MainMenuController>();
            var so = new SerializedObject(controller);
            so.FindProperty("playButton").objectReferenceValue = playBtn;
            so.FindProperty("garageButton").objectReferenceValue = garageBtn;
            so.FindProperty("careerButton").objectReferenceValue = careerBtn;
            so.FindProperty("settingsButton").objectReferenceValue = settingsBtn;
            so.FindProperty("exitButton").objectReferenceValue = exitBtn;
            so.FindProperty("careerPlaceholderPanel").objectReferenceValue = careerPanel.gameObject;
            so.FindProperty("careerBackButton").objectReferenceValue = careerBackBtn;
            so.FindProperty("settingsPanelController").objectReferenceValue = settingsController;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static SettingsPanelController BuildSettingsPanel(Transform parent)
        {
            RectTransform panel = CreatePanel("SettingsPanel", parent, ObsidianNavy);
            SetAnchorRect(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-420f, -340f), new Vector2(420f, 340f));
            AddAccentBorderLeft(panel, NeonCyan, 6f);

            TMP_Text header = CreateLabel("SettingsTitle", panel, "SETTINGS", 34, FontStyles.Bold | FontStyles.Italic, NeonCyan, TextAlignmentOptions.Left);
            SetAnchorRect(header.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(32f, -72f), new Vector2(-32f, -20f));

            CreateSliderRow(panel, "MasterVolume", "MASTER VOLUME", -115f, out Slider masterSlider, out TMP_Text masterText);
            CreateSliderRow(panel, "MusicVolume", "MUSIC VOLUME", -175f, out Slider musicSlider, out TMP_Text musicText);
            CreateSliderRow(panel, "SfxVolume", "SFX VOLUME", -235f, out Slider sfxSlider, out TMP_Text sfxText);

            TMP_Dropdown qualityDropdown = CreateDropdownRow(panel, "Quality", "GRAPHICS QUALITY", -305f);
            TMP_Dropdown resolutionDropdown = CreateDropdownRow(panel, "Resolution", "RESOLUTION", -375f);

            Toggle fullscreenToggle = CreateToggleRow(panel, "Fullscreen", "FULLSCREEN MODE", -445f);
            Toggle vSyncToggle = CreateToggleRow(panel, "VSync", "VSYNC", -505f);

            Button applyBtn = CreateButton("Btn_ApplySave", panel, "APPLY & SAVE", CarbonSlate, NeonCyan, PureFrost, 20);
            SetAnchorRect(applyBtn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(32f, 28f), new Vector2(272f, 84f));

            Button resetBtn = CreateButton("Btn_Reset", panel, "RESET DEFAULTS", CarbonSlate, ElectricAmber, PureFrost, 20);
            SetAnchorRect(resetBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-120f, 28f), new Vector2(120f, 84f));

            Button closeBtn = CreateButton("Btn_Close", panel, "CLOSE", CarbonSlate, CoolSteel, PureFrost, 20);
            SetAnchorRect(closeBtn.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-232f, 28f), new Vector2(-32f, 84f));

            SettingsPanelController settingsCtrl = panel.gameObject.AddComponent<SettingsPanelController>();
            var so = new SerializedObject(settingsCtrl);
            so.FindProperty("masterVolumeSlider").objectReferenceValue = masterSlider;
            so.FindProperty("masterVolumeValueText").objectReferenceValue = masterText;
            so.FindProperty("musicVolumeSlider").objectReferenceValue = musicSlider;
            so.FindProperty("musicVolumeValueText").objectReferenceValue = musicText;
            so.FindProperty("sfxVolumeSlider").objectReferenceValue = sfxSlider;
            so.FindProperty("sfxVolumeValueText").objectReferenceValue = sfxText;
            so.FindProperty("qualityDropdown").objectReferenceValue = qualityDropdown;
            so.FindProperty("resolutionDropdown").objectReferenceValue = resolutionDropdown;
            so.FindProperty("fullscreenToggle").objectReferenceValue = fullscreenToggle;
            so.FindProperty("vSyncToggle").objectReferenceValue = vSyncToggle;
            so.FindProperty("applySaveButton").objectReferenceValue = applyBtn;
            so.FindProperty("resetButton").objectReferenceValue = resetBtn;
            so.FindProperty("closeButton").objectReferenceValue = closeBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            return settingsCtrl;
        }

        private static void CreateGaragePlaceholderScene(string scenePath, InputActionAsset inputAsset)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera cam = CreateCamera("GarageCamera", ObsidianDeep);
            cam.transform.position = new Vector3(0f, 2.5f, -7f);
            cam.transform.LookAt(Vector3.zero);
            CreateDirectionalLight();
            CreateInputEventSystem(inputAsset);

            GameObject pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pedestal.name = "Placeholder_GaragePedestal";
            pedestal.transform.position = new Vector3(0f, -0.15f, 0f);
            pedestal.transform.localScale = new Vector3(5.5f, 0.15f, 5.5f);

            Canvas canvas = CreateCanvas("Garage_Canvas");
            RectTransform card = CreatePanel("GarageHeader", canvas.transform, ObsidianNavy);
            SetAnchorRect(card, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -200f), new Vector2(680f, -40f));
            AddAccentBorderLeft(card, NeonCyan, 6f);

            TMP_Text title = CreateLabel("Title", card, "GARAGE — PLACEHOLDER", 34, FontStyles.Bold | FontStyles.Italic, NeonCyan, TextAlignmentOptions.Left);
            SetAnchorRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -72f), new Vector2(-24f, -20f));

            TMP_Text desc = CreateLabel("Description", card, "3D vehicle selection, paint, and upgrades will be implemented in PLAN 11.", 20, FontStyles.Normal, PureFrost, TextAlignmentOptions.TopLeft);
            SetAnchorRect(desc.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(28f, 20f), new Vector2(-24f, -78f));

            Button backBtn = CreateButton("Btn_BackToMenu", canvas.transform, "BACK TO MAIN MENU", CarbonSlate, NeonCyan, PureFrost, 22);
            SetAnchorRect(backBtn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(40f, 40f), new Vector2(360f, 104f));

            PlaceholderSceneController ctrl = canvas.gameObject.AddComponent<PlaceholderSceneController>();
            var so = new SerializedObject(ctrl);
            so.FindProperty("backToMenuButton").objectReferenceValue = backBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void CreateRaceCityPlaceholderScene(string scenePath, InputActionAsset inputAsset)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera cam = CreateCamera("RacePlaceholderCamera", ObsidianDeep);
            cam.transform.position = new Vector3(0f, 5f, -12f);
            cam.transform.LookAt(Vector3.zero);
            CreateDirectionalLight();
            CreateInputEventSystem(inputAsset);

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Placeholder_TrackGround";
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(6f, 1f, 20f);

            Canvas canvas = CreateCanvas("RaceCity_Canvas");
            RectTransform card = CreatePanel("RaceHeader", canvas.transform, ObsidianNavy);
            SetAnchorRect(card, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-680f, -210f), new Vector2(-40f, -40f));
            AddAccentBorderLeft(card, ElectricAmber, 6f);

            TMP_Text title = CreateLabel("Title", card, "RACE CITY — PLACEHOLDER", 34, FontStyles.Bold | FontStyles.Italic, ElectricAmber, TextAlignmentOptions.Left);
            SetAnchorRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -72f), new Vector2(-24f, -20f));

            TMP_Text desc = CreateLabel("Description", card, "Temporary flat plane & lighting. Track design arrives in PLAN 07.\nPress F1 to toggle Input Tester, Esc to Pause.", 19, FontStyles.Normal, PureFrost, TextAlignmentOptions.TopLeft);
            SetAnchorRect(desc.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(28f, 20f), new Vector2(-24f, -78f));

            Button backBtn = CreateButton("Btn_BackToMenu", canvas.transform, "BACK TO MAIN MENU", CarbonSlate, NeonCyan, PureFrost, 22);
            SetAnchorRect(backBtn.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-360f, 40f), new Vector2(-40f, 104f));

            // Pause Overlay for Esc testing
            RectTransform pausePanel = CreatePanel("PauseOverlayPanel", canvas.transform, ObsidianNavy);
            SetAnchorRect(pausePanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-260f, -180f), new Vector2(260f, 180f));
            AddAccentBorderLeft(pausePanel, NeonCyan, 6f);

            TMP_Text pauseTitle = CreateLabel("PauseTitle", pausePanel, "PAUSED", 38, FontStyles.Bold | FontStyles.Italic, NeonCyan, TextAlignmentOptions.Center);
            SetAnchorRect(pauseTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -90f), new Vector2(-20f, -24f));

            Button resumeBtn = CreateButton("Btn_Resume", pausePanel, "RESUME", CarbonSlate, NeonCyan, PureFrost, 22);
            SetAnchorRect(resumeBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-150f, -10f), new Vector2(150f, 48f));

            Button pauseMenuBtn = CreateButton("Btn_PauseMainMenu", pausePanel, "MAIN MENU", CarbonSlate, CrimsonPulse, PureFrost, 22);
            SetAnchorRect(pauseMenuBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-150f, -90f), new Vector2(150f, -32f));
            pausePanel.gameObject.SetActive(false);

            PlaceholderSceneController ctrl = canvas.gameObject.AddComponent<PlaceholderSceneController>();
            var so = new SerializedObject(ctrl);
            so.FindProperty("backToMenuButton").objectReferenceValue = backBtn;
            so.FindProperty("pauseOverlayPanel").objectReferenceValue = pausePanel.gameObject;
            so.FindProperty("resumeButton").objectReferenceValue = resumeBtn;
            so.FindProperty("pauseBackToMenuButton").objectReferenceValue = pauseMenuBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            var testerGo = new GameObject("InputDebugTester");
            testerGo.AddComponent<InputDebugTester>();

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void CreateTestVehicleScene(string scenePath)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera("TestCamera", ObsidianDeep);
            CreateDirectionalLight();

            var testerGo = new GameObject("InputDebugTester");
            testerGo.AddComponent<InputDebugTester>();

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static Camera CreateCamera(string name, Color backgroundColor)
        {
            var go = new GameObject(name);
            go.tag = "MainCamera";
            Camera cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = backgroundColor;
            go.AddComponent<AudioListener>();
            return cam;
        }

        private static void CreateDirectionalLight()
        {
            var lightGo = new GameObject("Directional Light");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        private static void CreateInputEventSystem(InputActionAsset inputAsset)
        {
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            InputSystemUIInputModule uiModule = esGo.AddComponent<InputSystemUIInputModule>();

            if (inputAsset == null)
            {
                return;
            }

            uiModule.actionsAsset = inputAsset;

            var refs = new Dictionary<string, InputActionReference>(StringComparer.OrdinalIgnoreCase);
            UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(InputActionsPath);
            if (subAssets != null)
            {
                for (int i = 0; i < subAssets.Length; i++)
                {
                    if (subAssets[i] is InputActionReference actionRef && actionRef.action != null && actionRef.action.actionMap != null)
                    {
                        string key = $"{actionRef.action.actionMap.name}/{actionRef.action.name}";
                        refs[key] = actionRef;
                    }
                }
            }

            if (refs.TryGetValue("UI/Point", out var pointRef)) uiModule.point = pointRef;
            if (refs.TryGetValue("UI/Click", out var clickRef)) uiModule.leftClick = clickRef;
            if (refs.TryGetValue("UI/MiddleClick", out var middleRef)) uiModule.middleClick = middleRef;
            if (refs.TryGetValue("UI/RightClick", out var rightRef)) uiModule.rightClick = rightRef;
            if (refs.TryGetValue("UI/ScrollWheel", out var scrollRef)) uiModule.scrollWheel = scrollRef;
            if (refs.TryGetValue("UI/Navigate", out var moveRef)) uiModule.move = moveRef;
            if (refs.TryGetValue("UI/Submit", out var submitRef)) uiModule.submit = submitRef;
            if (refs.TryGetValue("UI/Cancel", out var cancelRef)) uiModule.cancel = cancelRef;
        }

        private static Canvas CreateCanvas(string name)
        {
            var canvasGo = new GameObject(name);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        private static RectTransform CreatePanel(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.color = color;
            return go.GetComponent<RectTransform>();
        }

        private static void AddAccentBorderLeft(RectTransform parent, Color color, float width)
        {
            RectTransform border = CreatePanel("AccentBorder", parent, color);
            border.anchorMin = new Vector2(0f, 0f);
            border.anchorMax = new Vector2(0f, 1f);
            border.offsetMin = Vector2.zero;
            border.offsetMax = new Vector2(width, 0f);
        }

        private static TMP_Text CreateLabel(
            string name,
            Transform parent,
            string text,
            float fontSize,
            FontStyles style,
            Color color,
            TextAlignmentOptions alignment)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
        }

        private static Button CreateButton(
            string name,
            Transform parent,
            string label,
            Color bgColor,
            Color accentColor,
            Color textColor,
            float fontSize)
        {
            RectTransform rect = CreatePanel(name, parent, bgColor);
            Button btn = rect.gameObject.AddComponent<Button>();

            ColorBlock colors = btn.colors;
            colors.normalColor = bgColor;
            colors.highlightedColor = Color.Lerp(bgColor, accentColor, 0.35f);
            colors.pressedColor = accentColor;
            colors.selectedColor = Color.Lerp(bgColor, accentColor, 0.25f);
            btn.colors = colors;

            AddAccentBorderLeft(rect, accentColor, 5f);

            TMP_Text tmp = CreateLabel("Label", rect, label, fontSize, FontStyles.Bold | FontStyles.Italic, textColor, TextAlignmentOptions.Center);
            StretchFull(tmp.rectTransform);
            return btn;
        }

        private static void CreateSliderRow(
            Transform parent,
            string name,
            string label,
            float topOffset,
            out Slider slider,
            out TMP_Text valueText)
        {
            RectTransform row = CreatePanel($"Row_{name}", parent, Color.clear);
            SetAnchorRect(row, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(32f, topOffset - 44f), new Vector2(-32f, topOffset));

            TMP_Text title = CreateLabel("Label", row, label, 20, FontStyles.Bold, PureFrost, TextAlignmentOptions.Left);
            SetAnchorRect(title.rectTransform, new Vector2(0f, 0f), new Vector2(0.42f, 1f), Vector2.zero, Vector2.zero);

            RectTransform sliderGo = CreatePanel($"Slider_{name}", row, Color.clear);
            SetAnchorRect(sliderGo, new Vector2(0.44f, 0.20f), new Vector2(0.86f, 0.80f), Vector2.zero, Vector2.zero);
            slider = sliderGo.gameObject.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;

            RectTransform track = CreatePanel("Background", sliderGo, CarbonSlate);
            SetAnchorRect(track, new Vector2(0f, 0.30f), new Vector2(1f, 0.70f), Vector2.zero, Vector2.zero);

            RectTransform fillArea = CreatePanel("Fill Area", sliderGo, Color.clear);
            StretchFull(fillArea);
            RectTransform fill = CreatePanel("Fill", fillArea, NeonCyan);
            StretchFull(fill);
            slider.fillRect = fill;

            RectTransform handleArea = CreatePanel("Handle Slide Area", sliderGo, Color.clear);
            StretchFull(handleArea);
            RectTransform handle = CreatePanel("Handle", handleArea, PureFrost);
            handle.sizeDelta = new Vector2(18f, 26f);
            slider.handleRect = handle;
            slider.targetGraphic = handle.GetComponent<Image>();

            valueText = CreateLabel("ValueText", row, "85%", 20, FontStyles.Bold, NeonCyan, TextAlignmentOptions.Right);
            SetAnchorRect(valueText.rectTransform, new Vector2(0.88f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
        }

        private static TMP_Dropdown CreateDropdownRow(Transform parent, string name, string label, float topOffset)
        {
            RectTransform row = CreatePanel($"Row_{name}", parent, Color.clear);
            SetAnchorRect(row, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(32f, topOffset - 48f), new Vector2(-32f, topOffset));

            TMP_Text title = CreateLabel("Label", row, label, 20, FontStyles.Bold, PureFrost, TextAlignmentOptions.Left);
            SetAnchorRect(title.rectTransform, new Vector2(0f, 0f), new Vector2(0.42f, 1f), Vector2.zero, Vector2.zero);

            RectTransform ddRect = CreatePanel($"Dropdown_{name}", row, CarbonSlate);
            SetAnchorRect(ddRect, new Vector2(0.44f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            TMP_Dropdown dropdown = ddRect.gameObject.AddComponent<TMP_Dropdown>();

            TMP_Text caption = CreateLabel("Label", ddRect, "Default", 19, FontStyles.Normal, PureFrost, TextAlignmentOptions.Left);
            SetAnchorRect(caption.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(16f, 4f), new Vector2(-36f, -4f));
            dropdown.captionText = caption;

            TMP_Text arrow = CreateLabel("Arrow", ddRect, "v", 18, FontStyles.Bold, NeonCyan, TextAlignmentOptions.Center);
            SetAnchorRect(arrow.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-32f, 0f), new Vector2(-8f, 0f));

            // Template hierarchy required by TMP_Dropdown
            RectTransform template = CreatePanel("Template", ddRect, ObsidianDeep);
            SetAnchorRect(template, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, -180f), new Vector2(0f, -2f));
            ScrollRect scrollRect = template.gameObject.AddComponent<ScrollRect>();

            RectTransform viewport = CreatePanel("Viewport", template, Color.white);
            StretchFull(viewport);
            Mask mask = viewport.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            RectTransform content = CreatePanel("Content", viewport, Color.clear);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = new Vector2(0f, 36f);

            RectTransform item = CreatePanel("Item", content, CarbonSlate);
            SetAnchorRect(item, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, -18f), new Vector2(0f, 18f));
            Toggle itemToggle = item.gameObject.AddComponent<Toggle>();

            RectTransform itemBg = CreatePanel("Item Background", item, CarbonSlate);
            StretchFull(itemBg);
            RectTransform itemCheck = CreatePanel("Item Checkmark", item, new Color(NeonCyan.r, NeonCyan.g, NeonCyan.b, 0.25f));
            StretchFull(itemCheck);
            TMP_Text itemLabel = CreateLabel("Item Label", item, "Option", 18, FontStyles.Normal, PureFrost, TextAlignmentOptions.Left);
            SetAnchorRect(itemLabel.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(16f, 0f), new Vector2(-12f, 0f));

            itemToggle.targetGraphic = itemBg.GetComponent<Image>();
            itemToggle.graphic = itemCheck.GetComponent<Image>();

            scrollRect.content = content;
            scrollRect.viewport = viewport;
            scrollRect.horizontal = false;

            dropdown.template = template;
            dropdown.itemText = itemLabel;
            template.gameObject.SetActive(false);

            return dropdown;
        }

        private static Toggle CreateToggleRow(Transform parent, string name, string label, float topOffset)
        {
            RectTransform row = CreatePanel($"Row_{name}", parent, Color.clear);
            SetAnchorRect(row, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(32f, topOffset - 42f), new Vector2(-32f, topOffset));

            TMP_Text title = CreateLabel("Label", row, label, 20, FontStyles.Bold, PureFrost, TextAlignmentOptions.Left);
            SetAnchorRect(title.rectTransform, new Vector2(0f, 0f), new Vector2(0.42f, 1f), Vector2.zero, Vector2.zero);

            RectTransform toggleGo = CreatePanel($"Toggle_{name}", row, Color.clear);
            SetAnchorRect(toggleGo, new Vector2(0.44f, 0.5f), new Vector2(0.44f, 0.5f), new Vector2(0f, -16f), new Vector2(32f, 16f));
            Toggle toggle = toggleGo.gameObject.AddComponent<Toggle>();

            RectTransform bg = CreatePanel("Background", toggleGo, CarbonSlate);
            StretchFull(bg);
            RectTransform checkmark = CreatePanel("Checkmark", bg, NeonCyan);
            SetAnchorRect(checkmark, new Vector2(0.2f, 0.2f), new Vector2(0.8f, 0.8f), Vector2.zero, Vector2.zero);

            toggle.targetGraphic = bg.GetComponent<Image>();
            toggle.graphic = checkmark.GetComponent<Image>();
            return toggle;
        }

        private static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void SetAnchorRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }

        private static Color HexColor(string hex, float alpha)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            c.a = alpha;
            return c;
        }
    }
}
