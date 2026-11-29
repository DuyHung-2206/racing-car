using System;
using System.Collections.Generic;
using System.IO;
using NextSpeed.Core;
using NextSpeed.Input;
using NextSpeed.UI;
using NextSpeed.Vehicle.Core;
using NextSpeed.Vehicle.Data;
using NextSpeed.Vehicle.Input;
using NextSpeed.Vehicle.Physics;
using NextSpeed.Vehicle.Visuals;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NextSpeed.Editor
{
    /// <summary>
    /// Automates PLAN 03 setup in Unity Editor:
    /// - Phase 03.1 foundation builder
    /// - Full PLAN 03 PlayerVehicle prefab (Raycast Suspension + Input + Physics + Visuals)
    ///   and complete 99_Test_Vehicle.unity Test Track + toggleable VehicleDebugHUD.
    /// </summary>
    public static class Plan03Phase01SetupTool
    {
        private const string CarsFolder = "Assets/_Project/ScriptableObjects/Cars";
        private const string VehicleDataPath = CarsFolder + "/DefaultVehicleData.asset";
        private const string PrefabsPlayerFolder = "Assets/_Project/Prefabs/Vehicles/Player";
        private const string PlayerPrefabPath = PrefabsPlayerFolder + "/PlayerVehicle.prefab";
        private const string MaterialsFolder = "Assets/_Project/Materials";
        private const string InputActionsPath = "Assets/_Project/Settings/Input/NextSpeed_InputActions.inputactions";
        private const string TestScenePath = "Assets/_Project/Scenes/" + SceneNames.TestVehicle + ".unity";
        private const string WallPhysMatPath = MaterialsFolder + "/PMAT_Wall_Frictionless.physicsMaterial";

        private static readonly Color ObsidianNavy = HexColor("#0A0E17", 0.90f);
        private static readonly Color CarbonSlate = HexColor("#161E2E", 0.96f);
        private static readonly Color NeonCyan = HexColor("#00E5FF", 1.00f);
        private static readonly Color ElectricAmber = HexColor("#FF9E00", 1.00f);
        private static readonly Color PureFrost = HexColor("#F4F7FA", 1.00f);
        private static readonly Color CoolSteel = HexColor("#8E9BB0", 1.00f);

        [MenuItem("NEXT SPEED/PLAN 03/Phase 03.1: Build Vehicle Foundation & Prefab")]
        public static void BuildVehicleFoundation()
        {
            BuildCompleteVehicleAndTestTrack();
        }

        [MenuItem("NEXT SPEED/PLAN 03/Build Complete Vehicle & Test Track (All Phases)")]
        public static void BuildCompleteVehicleAndTestTrack()
        {
            EnsureFolders();
            ConfigureFixedTimestep();

            VehicleData vehicleData = CreateOrLoadVehicleData();
            InputActionAsset inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);

            Material bodyMat = CreateOrLoadLitMaterial(MaterialsFolder + "/MAT_Vehicle_Body_Placeholder.mat", "#1E2B45", 0.35f, 0.70f, false);
            Material accentMat = CreateOrLoadLitMaterial(MaterialsFolder + "/MAT_Vehicle_Accent_Placeholder.mat", "#00E5FF", 0.10f, 0.85f, true);
            Material rearLightMat = CreateOrLoadLitMaterial(MaterialsFolder + "/MAT_Vehicle_RearLight_Placeholder.mat", "#6B0A14", 0.05f, 0.85f, true);
            Material wheelMat = CreateOrLoadLitMaterial(MaterialsFolder + "/MAT_Vehicle_Wheel_Placeholder.mat", "#12161F", 0.05f, 0.35f, false);
            Material floorMat = CreateOrLoadLitMaterial(MaterialsFolder + "/MAT_TestFloor_Placeholder.mat", "#1E2430", 0.00f, 0.20f, false);
            Material roadMat = CreateOrLoadLitMaterial(MaterialsFolder + "/MAT_TestTrack_Road.mat", "#2D3545", 0.00f, 0.30f, false);
            Material wallMat = CreateOrLoadLitMaterial(MaterialsFolder + "/MAT_TestTrack_Wall.mat", "#131924", 0.20f, 0.45f, false);
            Material brakeStripMat = CreateOrLoadLitMaterial(MaterialsFolder + "/MAT_TestTrack_BrakeZone.mat", "#FF9E00", 0.00f, 0.50f, true);

            PhysicsMaterial wallPhysMat = CreateOrLoadFrictionlessWallMaterial();

            GameObject prefabAsset = CreateOrUpdateCompletePlayerVehiclePrefab(
                vehicleData,
                inputAsset,
                bodyMat,
                accentMat,
                rearLightMat,
                wheelMat);

            BuildFullTestTrackScene(
                prefabAsset,
                inputAsset,
                floorMat,
                roadMat,
                wallMat,
                accentMat,
                brakeStripMat,
                wallPhysMat);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log(
                $"[NEXT SPEED][PLAN 03] Complete Vehicle & Test Track built -> " +
                $"FixedTimestep={Time.fixedDeltaTime:F3}s, " +
                $"VehicleData='{VehicleDataPath}', " +
                $"Prefab='{PlayerPrefabPath}', " +
                $"Scene='{TestScenePath}'.");
        }

        private static void EnsureFolders()
        {
            EnsureFolder(CarsFolder);
            EnsureFolder(PrefabsPlayerFolder);
            EnsureFolder(MaterialsFolder);
        }

        private static void EnsureFolder(string projectRelativePath)
        {
            if (!Directory.Exists(projectRelativePath))
            {
                Directory.CreateDirectory(projectRelativePath);
            }
        }

        private static void ConfigureFixedTimestep()
        {
            Time.fixedDeltaTime = 0.01f;
            Time.maximumDeltaTime = 0.05f;
        }

        private static VehicleData CreateOrLoadVehicleData()
        {
            VehicleData existing = AssetDatabase.LoadAssetAtPath<VehicleData>(VehicleDataPath);
            if (existing != null)
            {
                return existing;
            }

            VehicleData created = ScriptableObject.CreateInstance<VehicleData>();
            AssetDatabase.CreateAsset(created, VehicleDataPath);
            EditorUtility.SetDirty(created);
            return created;
        }

        private static PhysicsMaterial CreateOrLoadFrictionlessWallMaterial()
        {
            PhysicsMaterial existing = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(WallPhysMatPath);
            if (existing == null)
            {
                existing = new PhysicsMaterial("PMAT_Wall_Frictionless");
                AssetDatabase.CreateAsset(existing, WallPhysMatPath);
            }

            existing.dynamicFriction = 0f;
            existing.staticFriction = 0f;
            existing.bounciness = 0.05f;
            existing.frictionCombine = PhysicsMaterialCombine.Minimum;
            existing.bounceCombine = PhysicsMaterialCombine.Minimum;
            EditorUtility.SetDirty(existing);
            return existing;
        }

        private static Material CreateOrLoadLitMaterial(
            string assetPath,
            string hexColor,
            float metallic,
            float smoothness,
            bool emissive)
        {
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (existing != null)
            {
                return existing;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            Material mat = new Material(shader);
            ColorUtility.TryParseHtmlString(hexColor, out Color color);
            color.a = 1f;

            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", color);
            }

            if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", color);
            }

            if (mat.HasProperty("_Metallic"))
            {
                mat.SetFloat("_Metallic", metallic);
            }

            if (mat.HasProperty("_Smoothness"))
            {
                mat.SetFloat("_Smoothness", smoothness);
            }

            if (emissive && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * 1.4f);
            }

            AssetDatabase.CreateAsset(mat, assetPath);
            return mat;
        }

        private static GameObject CreateOrUpdateCompletePlayerVehiclePrefab(
            VehicleData vehicleData,
            InputActionAsset inputAsset,
            Material bodyMat,
            Material accentMat,
            Material rearLightMat,
            Material wheelMat)
        {
            int vehicleLayer = LayerMask.NameToLayer("VehicleBody");
            if (vehicleLayer < 0)
            {
                vehicleLayer = 0;
            }

            int trackGroundLayer = LayerMask.NameToLayer("TrackGround");
            LayerMask groundMask = trackGroundLayer >= 0
                ? (1 << 0) | (1 << trackGroundLayer)
                : (1 << 0);

            var root = new GameObject("PlayerVehicle");
            root.tag = "Player";
            root.layer = vehicleLayer;

            Rigidbody rb = root.AddComponent<Rigidbody>();
            VehicleInputHandler inputHandler = root.AddComponent<VehicleInputHandler>();
            inputHandler.SetFallbackInputAsset(inputAsset);

            VehiclePhysics vehiclePhysics = root.AddComponent<VehiclePhysics>();
            vehiclePhysics.SetGroundLayerMask(groundMask);

            VehicleVisuals vehicleVisuals = root.AddComponent<VehicleVisuals>();
            VehicleController controller = root.AddComponent<VehicleController>();

            // 1. Physics hierarchy (no TemporaryStaticSupportCollider — rides purely on Raycast Suspension)
            var physicsRoot = new GameObject("Physics");
            physicsRoot.layer = vehicleLayer;
            physicsRoot.transform.SetParent(root.transform, false);

            var chassisGo = new GameObject("ChassisCollider");
            chassisGo.layer = vehicleLayer;
            chassisGo.transform.SetParent(physicsRoot.transform, false);
            BoxCollider chassisCol = chassisGo.AddComponent<BoxCollider>();
            chassisCol.center = new Vector3(0f, 0.74f, 0f);
            chassisCol.size = new Vector3(1.92f, 0.72f, 4.40f);

            var anchorsRoot = new GameObject("WheelAnchors");
            anchorsRoot.layer = vehicleLayer;
            anchorsRoot.transform.SetParent(physicsRoot.transform, false);

            // Anchors at Y = 0.72m so equilibrium compression (~0.087m) places wheels flush on Y = 0
            Transform anchorFL = CreateChildTransform("WheelAnchor_FL", anchorsRoot.transform, new Vector3(-0.86f, 0.72f, 1.42f), vehicleLayer);
            Transform anchorFR = CreateChildTransform("WheelAnchor_FR", anchorsRoot.transform, new Vector3(0.86f, 0.72f, 1.42f), vehicleLayer);
            Transform anchorRL = CreateChildTransform("WheelAnchor_RL", anchorsRoot.transform, new Vector3(-0.86f, 0.72f, -1.38f), vehicleLayer);
            Transform anchorRR = CreateChildTransform("WheelAnchor_RR", anchorsRoot.transform, new Vector3(0.86f, 0.72f, -1.38f), vehicleLayer);

            // 2. Visuals hierarchy (strictly zero colliders)
            var visualsRoot = new GameObject("Visuals");
            visualsRoot.transform.SetParent(root.transform, false);

            var bodyMeshRoot = new GameObject("BodyMesh");
            bodyMeshRoot.transform.SetParent(visualsRoot.transform, false);

            CreateVisualPrimitive("LowerChassis", PrimitiveType.Cube, bodyMeshRoot.transform, new Vector3(0f, 0.56f, 0f), new Vector3(1.90f, 0.44f, 4.35f), bodyMat);
            CreateVisualPrimitive("Cabin", PrimitiveType.Cube, bodyMeshRoot.transform, new Vector3(0f, 0.94f, -0.15f), new Vector3(1.45f, 0.38f, 2.05f), bodyMat);
            CreateVisualPrimitive("FrontSplitter", PrimitiveType.Cube, bodyMeshRoot.transform, new Vector3(0f, 0.34f, 2.08f), new Vector3(1.92f, 0.10f, 0.32f), accentMat);
            CreateVisualPrimitive("FrontLightBar", PrimitiveType.Cube, bodyMeshRoot.transform, new Vector3(0f, 0.58f, 2.18f), new Vector3(1.55f, 0.08f, 0.06f), accentMat);
            CreateVisualPrimitive("RearWing", PrimitiveType.Cube, bodyMeshRoot.transform, new Vector3(0f, 1.02f, -1.96f), new Vector3(1.84f, 0.08f, 0.38f), accentMat);
            Renderer rearLightRenderer = CreateVisualPrimitive("RearLightBar", PrimitiveType.Cube, bodyMeshRoot.transform, new Vector3(0f, 0.62f, -2.18f), new Vector3(1.62f, 0.10f, 0.06f), rearLightMat);

            var wheelsVisualRoot = new GameObject("Wheels");
            wheelsVisualRoot.transform.SetParent(visualsRoot.transform, false);

            Transform wheelVisFL = CreateWheelVisual("WheelVisual_FL", wheelsVisualRoot.transform, new Vector3(-0.88f, 0.36f, 1.42f), wheelMat);
            Transform wheelVisFR = CreateWheelVisual("WheelVisual_FR", wheelsVisualRoot.transform, new Vector3(0.88f, 0.36f, 1.42f), wheelMat);
            Transform wheelVisRL = CreateWheelVisual("WheelVisual_RL", wheelsVisualRoot.transform, new Vector3(-0.88f, 0.36f, -1.38f), wheelMat);
            Transform wheelVisRR = CreateWheelVisual("WheelVisual_RR", wheelsVisualRoot.transform, new Vector3(0.88f, 0.36f, -1.38f), wheelMat);

            vehicleVisuals.ConfigureVisuals(
                bodyMeshRoot.transform,
                wheelVisFL,
                wheelVisFR,
                wheelVisRL,
                wheelVisRR,
                rearLightRenderer);

            controller.ConfigureReferences(
                vehicleData,
                rb,
                physicsRoot.transform,
                visualsRoot.transform,
                anchorFL,
                anchorFR,
                anchorRL,
                anchorRR,
                inputHandler,
                vehiclePhysics,
                vehicleVisuals);
            controller.ApplyRigidbodyConfiguration();

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            Object.DestroyImmediate(root);
            return savedPrefab;
        }

        private static void BuildFullTestTrackScene(
            GameObject playerPrefab,
            InputActionAsset inputAsset,
            Material floorMat,
            Material roadMat,
            Material wallMat,
            Material accentMat,
            Material brakeStripMat,
            PhysicsMaterial wallPhysMat)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            int groundLayer = LayerMask.NameToLayer("TrackGround");
            if (groundLayer < 0) groundLayer = 0;

            int wallLayer = LayerMask.NameToLayer("TrackWall");
            if (wallLayer < 0) wallLayer = 0;

            // Camera + temporary Test Follow Camera
            var camGo = new GameObject("TestCamera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            ColorUtility.TryParseHtmlString("#0A0E17", out Color bgColor);
            cam.backgroundColor = bgColor;
            cam.farClipPlane = 1000f;
            camGo.AddComponent<AudioListener>();
            VehicleTestCamera testCam = camGo.AddComponent<VehicleTestCamera>();

            // Directional Light
            var lightGo = new GameObject("Directional Light");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.35f;
            lightGo.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

            // Track Hierarchy Root
            var trackRoot = new GameObject("TestTrack");

            // 1. Wide Base Ground Apron (600m x 600m top surface at Y = 0)
            GameObject apron = GameObject.CreatePrimitive(PrimitiveType.Cube);
            apron.name = "GroundApron";
            apron.layer = groundLayer;
            apron.transform.SetParent(trackRoot.transform, false);
            apron.transform.position = new Vector3(70f, -0.5f, 140f);
            apron.transform.localScale = new Vector3(600f, 1f, 700f);
            apron.GetComponent<Renderer>().sharedMaterial = floorMat;

            // 2. Main Acceleration & Braking Straight (X = 0, Z = -40 .. 330)
            CreateVisualRoadSegment("Straight_Main", trackRoot.transform, new Vector3(0f, 0.005f, 145f), new Vector3(26f, 0.01f, 370f), roadMat);
            CreateVisualRoadSegment("StartLine", trackRoot.transform, new Vector3(0f, 0.015f, 0f), new Vector3(26f, 0.01f, 1.5f), accentMat);
            CreateArchGate("Gate_Start", trackRoot.transform, new Vector3(0f, 0f, 0f), 26f, accentMat);

            // Distance markers along acceleration zone (50m, 100m, 150m, 200m)
            for (int z = 50; z <= 200; z += 50)
            {
                CreateMarkerPair($"Marker_{z}m", trackRoot.transform, new Vector3(0f, 0f, z), 26f, accentMat);
            }

            // Braking Zone (Z = 240 .. 330)
            CreateArchGate("Gate_BrakeZone", trackRoot.transform, new Vector3(0f, 0f, 240f), 26f, brakeStripMat);
            for (int z = 250; z <= 325; z += 25)
            {
                CreateVisualRoadSegment($"BrakeStrip_{z}", trackRoot.transform, new Vector3(0f, 0.015f, z), new Vector3(24f, 0.01f, 1.2f), brakeStripMat);
            }

            // Outer walls along main straight
            CreateWall("Wall_Main_Left", trackRoot.transform, new Vector3(-13.5f, 1.25f, 145f), new Vector3(1f, 2.5f, 370f), wallLayer, wallMat, wallPhysMat);
            CreateWall("Wall_Main_Right_Inner", trackRoot.transform, new Vector3(13.5f, 1.25f, 145f), new Vector3(1f, 2.5f, 370f), wallLayer, wallMat, wallPhysMat);

            // 3. Right Turn Sweeper (Center X = 70, Z = 330, Radius = 70m, curving clockwise from X=0 to X=140)
            BuildCurveArc("Turn_Right_North", trackRoot.transform, new Vector3(70f, 0f, 330f), 70f, 28f, 180f, 0f, 12, roadMat, wallMat, wallLayer, wallPhysMat);

            // 4. Return Straight with Slopes & Slalom (X = 140, Z = 330 .. -40)
            CreateVisualRoadSegment("Straight_Return", trackRoot.transform, new Vector3(140f, 0.005f, 145f), new Vector3(26f, 0.01f, 370f), roadMat);
            CreateWall("Wall_Return_Outer", trackRoot.transform, new Vector3(153.5f, 1.25f, 145f), new Vector3(1f, 2.5f, 370f), wallLayer, wallMat, wallPhysMat);
            CreateWall("Wall_Return_Inner", trackRoot.transform, new Vector3(126.5f, 1.25f, 145f), new Vector3(1f, 2.5f, 370f), wallLayer, wallMat, wallPhysMat);

            // Gentle Uphill & Downhill Slope Bridge on Return Straight (X = 140, Z = 230 -> 130, driving -Z)
            BuildSlopeBridge(trackRoot.transform, 140f, 230f, groundLayer, roadMat, accentMat);

            // Slalom test pylons along Return Straight (X = 140, Z = 100 -> -10)
            for (int i = 0; i < 5; i++)
            {
                float zPos = 95f - i * 24f;
                float xOffset = (i % 2 == 0) ? -4.5f : 4.5f;
                CreateMarkerPost($"SlalomPylon_{i}", trackRoot.transform, new Vector3(140f + xOffset, 0f, zPos), 2.2f, accentMat);
            }

            // 5. Left Turn Sweeper (Center X = 70, Z = -40, Radius = 70m, curving from X=140 around Z=-110 back to X=0)
            BuildCurveArc("Turn_Left_South", trackRoot.transform, new Vector3(70f, 0f, -40f), 70f, 28f, 0f, -180f, 12, roadMat, wallMat, wallLayer, wallPhysMat);

            // 6. Instantiate PlayerVehicle at Start Line (0, 0.08, 0) facing +Z
            VehicleController spawnedController = null;
            if (playerPrefab != null)
            {
                GameObject instance = PrefabUtility.InstantiatePrefab(playerPrefab) as GameObject;
                if (instance != null)
                {
                    instance.transform.position = new Vector3(0f, 0.08f, 0f);
                    instance.transform.rotation = Quaternion.identity;
                    spawnedController = instance.GetComponent<VehicleController>();
                    testCam.SetTarget(instance.transform);
                }
            }

            // 7. Build Debug HUD + EventSystem
            CreateInputEventSystem(inputAsset);
            BuildVehicleDebugHUD(spawnedController);

            EditorSceneManager.SaveScene(scene, TestScenePath);
        }

        private static void BuildCurveArc(
            string name,
            Transform parent,
            Vector3 center,
            float radius,
            float width,
            float startAngleDeg,
            float endAngleDeg,
            int segments,
            Material roadMat,
            Material wallMat,
            int wallLayer,
            PhysicsMaterial wallPhysMat)
        {
            var arcRoot = new GameObject(name);
            arcRoot.transform.SetParent(parent, false);

            float step = (endAngleDeg - startAngleDeg) / segments;
            float chordLength = 2f * radius * Mathf.Sin(Mathf.Abs(step) * 0.5f * Mathf.Deg2Rad) + 3.5f;
            float outerRadius = radius + width * 0.5f + 0.5f;
            float outerChord = 2f * outerRadius * Mathf.Sin(Mathf.Abs(step) * 0.5f * Mathf.Deg2Rad) + 1.5f;

            for (int i = 0; i < segments; i++)
            {
                float midAngle = startAngleDeg + (i + 0.5f) * step;
                float rad = midAngle * Mathf.Deg2Rad;
                Vector3 pos = center + new Vector3(Mathf.Cos(rad) * radius, 0.005f, Mathf.Sin(rad) * radius);
                float yaw = 180f - midAngle;

                GameObject seg = CreateVisualRoadSegment($"Seg_{i:00}", arcRoot.transform, pos, new Vector3(width, 0.01f, chordLength), roadMat);
                seg.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

                Vector3 wallPos = center + new Vector3(Mathf.Cos(rad) * outerRadius, 1.25f, Mathf.Sin(rad) * outerRadius);
                GameObject wall = CreateWall($"OuterWall_{i:00}", arcRoot.transform, wallPos, new Vector3(1f, 2.5f, outerChord), wallLayer, wallMat, wallPhysMat);
                wall.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            }
        }

        private static void BuildSlopeBridge(
            Transform parent,
            float centerX,
            float entryZ,
            int groundLayer,
            Material roadMat,
            Material accentMat)
        {
            var bridgeRoot = new GameObject("SlopeBridge");
            bridgeRoot.transform.SetParent(parent, false);

            // Gentle 6.1 degree ramp: run = 30m, height = 3.2m
            float rampLen = 30f;
            float deckHeight = 3.2f;
            float rampAngleDeg = Mathf.Atan2(deckHeight, rampLen) * Mathf.Rad2Deg;
            float hypLen = Mathf.Sqrt(rampLen * rampLen + deckHeight * deckHeight);

            // Driving in -Z direction: Uphill ramp from entryZ to entryZ - 30
            GameObject upRamp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            upRamp.name = "Ramp_Uphill";
            upRamp.layer = groundLayer;
            upRamp.transform.SetParent(bridgeRoot.transform, false);
            upRamp.transform.position = new Vector3(centerX, deckHeight * 0.5f - 0.25f, entryZ - rampLen * 0.5f);
            upRamp.transform.rotation = Quaternion.Euler(rampAngleDeg, 0f, 0f);
            upRamp.transform.localScale = new Vector3(18f, 0.5f, hypLen + 0.6f);
            upRamp.GetComponent<Renderer>().sharedMaterial = roadMat;

            // Flat top deck (34m long)
            float deckCenterZ = entryZ - rampLen - 17f;
            GameObject deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
            deck.name = "Bridge_Deck";
            deck.layer = groundLayer;
            deck.transform.SetParent(bridgeRoot.transform, false);
            deck.transform.position = new Vector3(centerX, deckHeight - 0.25f, deckCenterZ);
            deck.transform.localScale = new Vector3(18f, 0.5f, 34f);
            deck.GetComponent<Renderer>().sharedMaterial = roadMat;

            // Downhill ramp from deck end to ground
            float downCenterZ = entryZ - rampLen - 34f - rampLen * 0.5f;
            GameObject downRamp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            downRamp.name = "Ramp_Downhill";
            downRamp.layer = groundLayer;
            downRamp.transform.SetParent(bridgeRoot.transform, false);
            downRamp.transform.position = new Vector3(centerX, deckHeight * 0.5f - 0.25f, downCenterZ);
            downRamp.transform.rotation = Quaternion.Euler(-rampAngleDeg, 0f, 0f);
            downRamp.transform.localScale = new Vector3(18f, 0.5f, hypLen + 0.6f);
            downRamp.GetComponent<Renderer>().sharedMaterial = roadMat;

            CreateArchGate("Gate_SlopeEntry", bridgeRoot.transform, new Vector3(centerX, 0f, entryZ), 18f, accentMat);
        }

        private static GameObject CreateVisualRoadSegment(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                Object.DestroyImmediate(col);
            }

            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject CreateWall(
            string name,
            Transform parent,
            Vector3 pos,
            Vector3 scale,
            int layer,
            Material mat,
            PhysicsMaterial physMat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                col.sharedMaterial = physMat;
            }

            return go;
        }

        private static void CreateArchGate(string name, Transform parent, Vector3 centerPos, float width, Material mat)
        {
            var gate = new GameObject(name);
            gate.transform.SetParent(parent, false);
            gate.transform.position = centerPos;

            float halfW = width * 0.5f + 0.5f;
            CreateVisualPrimitive("Pillar_L", PrimitiveType.Cube, gate.transform, new Vector3(-halfW, 3f, 0f), new Vector3(0.6f, 6f, 0.6f), mat);
            CreateVisualPrimitive("Pillar_R", PrimitiveType.Cube, gate.transform, new Vector3(halfW, 3f, 0f), new Vector3(0.6f, 6f, 0.6f), mat);
            CreateVisualPrimitive("TopBeam", PrimitiveType.Cube, gate.transform, new Vector3(0f, 6f, 0f), new Vector3(width + 1.6f, 0.5f, 0.6f), mat);
        }

        private static void CreateMarkerPair(string name, Transform parent, Vector3 centerPos, float width, Material mat)
        {
            float halfW = width * 0.5f + 0.3f;
            CreateMarkerPost($"{name}_L", parent, centerPos + new Vector3(-halfW, 0f, 0f), 2.5f, mat);
            CreateMarkerPost($"{name}_R", parent, centerPos + new Vector3(halfW, 0f, 0f), 2.5f, mat);
        }

        private static void CreateMarkerPost(string name, Transform parent, Vector3 basePos, float height, Material mat)
        {
            CreateVisualPrimitive(name, PrimitiveType.Cylinder, parent, basePos + new Vector3(0f, height * 0.5f, 0f), new Vector3(0.45f, height * 0.5f, 0.45f), mat);
        }

        private static void BuildVehicleDebugHUD(VehicleController targetVehicle)
        {
            var canvasGo = new GameObject("VehicleDebug_Canvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            // Panel top-left
            RectTransform panel = CreateUIPanel("DebugPanel", canvas.transform, ObsidianNavy);
            SetAnchorRect(panel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -330f), new Vector2(440f, -72f));
            AddAccentBorderLeft(panel, NeonCyan, 5f);

            TMP_Text header = CreateUILabel("Header", panel, "VEHICLE TELEMETRY", 18, FontStyles.Bold, NeonCyan, TextAlignmentOptions.Left);
            SetAnchorRect(header.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -34f), new Vector2(-16f, -10f));

            TMP_Text speedTxt = CreateUILabel("SpeedText", panel, "0 KM/H", 42, FontStyles.Bold | FontStyles.Italic, PureFrost, TextAlignmentOptions.Left);
            SetAnchorRect(speedTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -86f), new Vector2(-16f, -36f));

            TMP_Text stateTxt = CreateUILabel("StateText", panel, "STATE: Idle", 18, FontStyles.Bold, ElectricAmber, TextAlignmentOptions.Left);
            SetAnchorRect(stateTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -114f), new Vector2(-16f, -88f));

            TMP_Text groundTxt = CreateUILabel("GroundedText", panel, "GROUNDED: YES (4/4)", 17, FontStyles.Normal, PureFrost, TextAlignmentOptions.Left);
            SetAnchorRect(groundTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -142f), new Vector2(-16f, -116f));

            TMP_Text steerTxt = CreateUILabel("SteeringText", panel, "STEER: 0.00 (0.0 deg)", 17, FontStyles.Normal, PureFrost, TextAlignmentOptions.Left);
            SetAnchorRect(steerTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -170f), new Vector2(-16f, -144f));

            TMP_Text accelTxt = CreateUILabel("ThrottleText", panel, "ACCEL: 0.00", 17, FontStyles.Normal, PureFrost, TextAlignmentOptions.Left);
            SetAnchorRect(accelTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -196f), new Vector2(-16f, -172f));

            TMP_Text brakeTxt = CreateUILabel("BrakeText", panel, "BRAKE: 0.00", 17, FontStyles.Normal, PureFrost, TextAlignmentOptions.Left);
            SetAnchorRect(brakeTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -222f), new Vector2(-16f, -198f));

            TMP_Text velTxt = CreateUILabel("VelocityText", panel, "VEL: (0.0, 0.0, 0.0) m/s", 16, FontStyles.Normal, CoolSteel, TextAlignmentOptions.Left);
            SetAnchorRect(velTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -250f), new Vector2(-16f, -224f));

            // Toggle button top-left above panel
            RectTransform btnRect = CreateUIPanel("Btn_ToggleDebug", canvas.transform, CarbonSlate);
            SetAnchorRect(btnRect, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -62f), new Vector2(240f, -20f));
            AddAccentBorderLeft(btnRect, NeonCyan, 4f);
            Button toggleBtn = btnRect.gameObject.AddComponent<Button>();
            TMP_Text toggleLbl = CreateUILabel("Label", btnRect, "HIDE DEBUG (F3)", 16, FontStyles.Bold, PureFrost, TextAlignmentOptions.Center);
            toggleLbl.rectTransform.anchorMin = Vector2.zero;
            toggleLbl.rectTransform.anchorMax = Vector2.one;
            toggleLbl.rectTransform.offsetMin = Vector2.zero;
            toggleLbl.rectTransform.offsetMax = Vector2.zero;

            // Controls hint bottom-left
            TMP_Text controlsHint = CreateUILabel(
                "ControlsHint",
                canvas.transform,
                "W / UP: Accelerate  |  S / DOWN: Brake & Reverse  |  A / D / ARROWS: Steer  |  F3: Toggle Debug",
                17,
                FontStyles.Bold,
                CoolSteel,
                TextAlignmentOptions.Left);
            SetAnchorRect(controlsHint.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(24f, 18f), new Vector2(-24f, 48f));

            VehicleDebugHUD hud = canvasGo.AddComponent<VehicleDebugHUD>();
            var so = new SerializedObject(hud);
            so.FindProperty("vehicleController").objectReferenceValue = targetVehicle;
            so.FindProperty("panelRoot").objectReferenceValue = panel.gameObject;
            so.FindProperty("toggleButton").objectReferenceValue = toggleBtn;
            so.FindProperty("toggleButtonLabel").objectReferenceValue = toggleLbl;
            so.FindProperty("speedText").objectReferenceValue = speedTxt;
            so.FindProperty("stateText").objectReferenceValue = stateTxt;
            so.FindProperty("groundedText").objectReferenceValue = groundTxt;
            so.FindProperty("steeringText").objectReferenceValue = steerTxt;
            so.FindProperty("throttleText").objectReferenceValue = accelTxt;
            so.FindProperty("brakeText").objectReferenceValue = brakeTxt;
            so.FindProperty("velocityText").objectReferenceValue = velTxt;
            so.ApplyModifiedPropertiesWithoutUndo();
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
            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(InputActionsPath);
            if (subAssets != null)
            {
                for (int i = 0; i < subAssets.Length; i++)
                {
                    if (subAssets[i] is InputActionReference actionRef && actionRef.action != null && actionRef.action.actionMap != null)
                    {
                        refs[$"{actionRef.action.actionMap.name}/{actionRef.action.name}"] = actionRef;
                    }
                }
            }

            if (refs.TryGetValue("UI/Point", out var pointRef)) uiModule.point = pointRef;
            if (refs.TryGetValue("UI/Click", out var clickRef)) uiModule.leftClick = clickRef;
            if (refs.TryGetValue("UI/Navigate", out var moveRef)) uiModule.move = moveRef;
            if (refs.TryGetValue("UI/Submit", out var submitRef)) uiModule.submit = submitRef;
            if (refs.TryGetValue("UI/Cancel", out var cancelRef)) uiModule.cancel = cancelRef;
        }

        private static Transform CreateChildTransform(string name, Transform parent, Vector3 localPos, int layer)
        {
            var go = new GameObject(name);
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        private static Renderer CreateVisualPrimitive(
            string name,
            PrimitiveType type,
            Transform parent,
            Vector3 localPos,
            Vector3 localScale,
            Material material)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;

            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                Object.DestroyImmediate(col);
            }

            Renderer rend = go.GetComponent<Renderer>();
            if (material != null && rend != null)
            {
                rend.sharedMaterial = material;
            }

            return rend;
        }

        private static Transform CreateWheelVisual(string pivotName, Transform parent, Vector3 localPos, Material wheelMat)
        {
            var pivot = new GameObject(pivotName);
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = localPos;

            GameObject mesh = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            mesh.name = "Mesh";
            mesh.transform.SetParent(pivot.transform, false);
            mesh.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            mesh.transform.localScale = new Vector3(0.72f, 0.13f, 0.72f);

            Collider col = mesh.GetComponent<Collider>();
            if (col != null)
            {
                Object.DestroyImmediate(col);
            }

            if (wheelMat != null)
            {
                mesh.GetComponent<Renderer>().sharedMaterial = wheelMat;
            }

            return pivot.transform;
        }

        private static RectTransform CreateUIPanel(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            return go.GetComponent<RectTransform>();
        }

        private static void AddAccentBorderLeft(RectTransform parent, Color color, float width)
        {
            RectTransform border = CreateUIPanel("AccentBorder", parent, color);
            border.anchorMin = new Vector2(0f, 0f);
            border.anchorMax = new Vector2(0f, 1f);
            border.offsetMin = Vector2.zero;
            border.offsetMax = new Vector2(width, 0f);
        }

        private static TMP_Text CreateUILabel(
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
            return tmp;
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
