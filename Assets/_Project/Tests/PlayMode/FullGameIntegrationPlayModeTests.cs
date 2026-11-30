using System.Collections;
using System.Collections.Generic;
using NextSpeed.AI;
using NextSpeed.Airborne;
using NextSpeed.Core;
using NextSpeed.Drift;
using NextSpeed.Nitro;
using NextSpeed.Track;
using NextSpeed.Vehicle.Core;
using NextSpeed.Vehicle.Data;
using NextSpeed.Vehicle.Input;
using NextSpeed.Vehicle.Physics;
using NextSpeed.Vehicle.Visuals;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace NextSpeed.Tests.PlayMode
{
    public sealed class FullGameIntegrationPlayModeTests
    {
        private sealed class ScriptedInputSource : IVehicleInputSource
        {
            public VehicleDriveInput Input;
            public VehicleDriveInput DriveInput => Input;
            public void SetInputEnabled(bool enabled) { }
        }

        private readonly List<Object> _cleanupObjects = new List<Object>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.fixedDeltaTime = 0.01f;

            var floorGo = new GameObject("IntegrationTestFloor");
            floorGo.layer = 0;
            BoxCollider col = floorGo.AddComponent<BoxCollider>();
            col.size = new Vector3(1500f, 1f, 1500f);
            floorGo.transform.position = new Vector3(0f, -0.5f, 0f);
            _cleanupObjects.Add(floorGo);

            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            for (int i = _cleanupObjects.Count - 1; i >= 0; i--)
            {
                if (_cleanupObjects[i] != null)
                {
                    Object.Destroy(_cleanupObjects[i]);
                }
            }

            _cleanupObjects.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator VehicleController_WithNitroAndDrift_BoostsSpeedAndDriftsOnTrack()
        {
            VehicleController car = BuildTestVehicle("IntegrationPlayerCar", new Vector3(0f, 0.08f, 0f), out _);
            var scriptedInput = new ScriptedInputSource();
            car.SetInputSource(scriptedInput);

            // Settle suspension
            yield return WaitFixedSeconds(0.4f);

            // 1. Accelerate straight to > 85 km/h
            scriptedInput.Input = new VehicleDriveInput
            {
                Throttle = 1f,
                Steer = 0f
            };
            yield return WaitFixedSeconds(2.0f);

            float preNitroSpeed = car.CurrentSpeedKmh;
            Assert.Greater(preNitroSpeed, 85f, $"Car must accelerate past 85 km/h; actual={preNitroSpeed:F1}");

            // 2. Initiate Drift while steering right
            scriptedInput.Input = new VehicleDriveInput
            {
                Throttle = 1f,
                Steer = 1f,
                DriftHeld = true
            };
            yield return WaitFixedSeconds(0.6f);

            Assert.IsTrue(car.Drift.IsDrifting, "VehicleController should enter Drift at >80 km/h with DriftHeld + Steer.");

            // 3. Fire Nitro (triggers Drift cancel + Normal Nitro speed boost)
            car.Nitro.ResetMeter(80f);
            scriptedInput.Input = new VehicleDriveInput
            {
                Throttle = 1f,
                Steer = 0f,
                DriftHeld = false,
                NitroPressed = true
            };
            yield return WaitFixedSeconds(0.05f);
            scriptedInput.Input.NitroPressed = false;

            Assert.IsFalse(car.Drift.IsDrifting, "Nitro press should cancel active drift.");
            Assert.AreEqual(NitroTier.Normal, car.Nitro.ActiveTier);

            yield return WaitFixedSeconds(1.0f);
            Assert.Greater(car.CurrentSpeedKmh, preNitroSpeed + 5f, "Active Nitro should push vehicle speed above baseline.");
        }

        [UnityTest]
        public IEnumerator AIVehicleDriver_SteersAndAcceleratesAlongLoopPath()
        {
            var pathGo = new GameObject("AITestWaypointPath");
            _cleanupObjects.Add(pathGo);
            TrackWaypointPath path = pathGo.AddComponent<TrackWaypointPath>();

            var pts = new List<Vector3>();
            const int count = 16;
            const float radius = 80f;
            for (int i = 0; i < count; i++)
            {
                float angle = (i / (float)count) * Mathf.PI * 2f;
                pts.Add(new Vector3(Mathf.Sin(angle) * radius, 0f, Mathf.Cos(angle) * radius));
            }
            path.SetWaypoints(pts, 12f);

            AIDifficultyConfig aiConfig = ScriptableObject.CreateInstance<AIDifficultyConfig>();
            aiConfig.Configure(AIDifficulty.Normal, 0.95f, 0.7f, 0.05f);
            _cleanupObjects.Add(aiConfig);

            VehicleController aiCar = BuildTestVehicle("IntegrationAICar", pts[0] + Vector3.up * 0.08f, out _);
            aiCar.transform.rotation = Quaternion.LookRotation((pts[1] - pts[0]).normalized, Vector3.up);

            AIVehicleDriver aiDriver = aiCar.gameObject.AddComponent<AIVehicleDriver>();
            aiDriver.Configure(aiCar, path, aiConfig, 0f, null);
            aiDriver.SetInputEnabled(true);

            Vector3 startPos = aiCar.transform.position;
            yield return WaitFixedSeconds(2.5f);

            float movedDist = Vector3.Distance(startPos, aiCar.transform.position);
            Assert.Greater(movedDist, 18f, $"AI car should drive along waypoint loop; moved={movedDist:F1}m");
            Assert.Greater(aiCar.CurrentSpeedKmh, 30f, $"AI car should reach racing speed; actual={aiCar.CurrentSpeedKmh:F1} km/h");
        }

        private VehicleController BuildTestVehicle(string name, Vector3 position, out VehicleData data)
        {
            data = ScriptableObject.CreateInstance<VehicleData>();
            data.ConfigureCarProfile("test_car", "Test Car", VehicleClass.ClassC, 0, 260f, 22f, 1.3f, 1.15f, 1.1f, "#1E6BFF", "#00E5FF");
            _cleanupObjects.Add(data);

            var go = new GameObject(name);
            go.layer = 2; // Ignore Raycast
            go.transform.position = position;
            _cleanupObjects.Add(go);

            Rigidbody rb = go.AddComponent<Rigidbody>();
            VehicleInputHandler input = go.AddComponent<VehicleInputHandler>();
            VehiclePhysics physics = go.AddComponent<VehiclePhysics>();
            physics.SetGroundLayerMask(1 << 0);
            VehicleVisuals visuals = go.AddComponent<VehicleVisuals>();
            go.AddComponent<NitroSystem>();
            go.AddComponent<DriftSystem>();
            go.AddComponent<AirborneSystem>();
            VehicleController controller = go.AddComponent<VehicleController>();

            var physicsRoot = new GameObject("Physics");
            physicsRoot.layer = 2;
            physicsRoot.transform.SetParent(go.transform, false);
            BoxCollider chassis = physicsRoot.AddComponent<BoxCollider>();
            chassis.center = new Vector3(0f, 0.74f, 0f);
            chassis.size = new Vector3(1.92f, 0.72f, 4.40f);

            Transform fl = CreateChild("FL", physicsRoot.transform, new Vector3(-0.86f, 0.72f, 1.42f));
            Transform fr = CreateChild("FR", physicsRoot.transform, new Vector3(0.86f, 0.72f, 1.42f));
            Transform rl = CreateChild("RL", physicsRoot.transform, new Vector3(-0.86f, 0.72f, -1.38f));
            Transform rr = CreateChild("RR", physicsRoot.transform, new Vector3(0.86f, 0.72f, -1.38f));

            var visualsRoot = new GameObject("Visuals");
            visualsRoot.transform.SetParent(go.transform, false);
            Transform bodyMesh = CreateChild("BodyMesh", visualsRoot.transform, Vector3.zero);
            Transform visFL = CreateChild("VisFL", visualsRoot.transform, new Vector3(-0.88f, 0.36f, 1.42f));
            Transform visFR = CreateChild("VisFR", visualsRoot.transform, new Vector3(0.88f, 0.36f, 1.42f));
            Transform visRL = CreateChild("VisRL", visualsRoot.transform, new Vector3(-0.88f, 0.36f, -1.38f));
            Transform visRR = CreateChild("VisRR", visualsRoot.transform, new Vector3(0.88f, 0.36f, -1.38f));

            visuals.ConfigureVisuals(bodyMesh, visFL, visFR, visRL, visRR);
            controller.ConfigureReferences(data, rb, physicsRoot.transform, visualsRoot.transform, fl, fr, rl, rr, input, physics, visuals);
            controller.ApplyRigidbodyConfiguration();
            return controller;
        }

        private static Transform CreateChild(string name, Transform parent, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        private static IEnumerator WaitFixedSeconds(float seconds)
        {
            int steps = Mathf.CeilToInt(seconds / Time.fixedDeltaTime);
            for (int i = 0; i < steps; i++)
            {
                yield return new WaitForFixedUpdate();
            }
        }
    }
}
