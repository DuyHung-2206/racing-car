using System.Collections;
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
    public sealed class Plan03VehiclePlayModeTests
    {
        private GameObject _floorGo;
        private GameObject _vehicleGo;
        private VehicleData _vehicleData;
        private VehicleController _controller;
        private VehicleInputHandler _inputHandler;
        private Transform _wheelVisFL;
        private Transform _wheelVisFR;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.fixedDeltaTime = 0.01f;

            _floorGo = new GameObject("TestFloor");
            _floorGo.layer = 0; // Default layer is always included in VehiclePhysics ground mask
            BoxCollider floorCol = _floorGo.AddComponent<BoxCollider>();
            floorCol.size = new Vector3(1000f, 1f, 1000f);
            _floorGo.transform.position = new Vector3(0f, -0.5f, 0f);

            _vehicleData = ScriptableObject.CreateInstance<VehicleData>();

            _vehicleGo = new GameObject("TestPlayerVehicle");
            _vehicleGo.layer = 2; // Ignore Raycast so downward wheel raycasts never hit chassis
            _vehicleGo.transform.position = new Vector3(0f, 0.08f, 0f);

            Rigidbody rb = _vehicleGo.AddComponent<Rigidbody>();
            _inputHandler = _vehicleGo.AddComponent<VehicleInputHandler>();
            VehiclePhysics physics = _vehicleGo.AddComponent<VehiclePhysics>();
            physics.SetGroundLayerMask(1 << 0);
            VehicleVisuals visuals = _vehicleGo.AddComponent<VehicleVisuals>();
            _controller = _vehicleGo.AddComponent<VehicleController>();

            var physicsRoot = new GameObject("Physics");
            physicsRoot.layer = 2;
            physicsRoot.transform.SetParent(_vehicleGo.transform, false);
            BoxCollider chassis = physicsRoot.AddComponent<BoxCollider>();
            chassis.center = new Vector3(0f, 0.74f, 0f);
            chassis.size = new Vector3(1.92f, 0.72f, 4.40f);

            Transform fl = CreateAnchor("FL", physicsRoot.transform, new Vector3(-0.86f, 0.72f, 1.42f));
            Transform fr = CreateAnchor("FR", physicsRoot.transform, new Vector3(0.86f, 0.72f, 1.42f));
            Transform rl = CreateAnchor("RL", physicsRoot.transform, new Vector3(-0.86f, 0.72f, -1.38f));
            Transform rr = CreateAnchor("RR", physicsRoot.transform, new Vector3(0.86f, 0.72f, -1.38f));

            var visualsRoot = new GameObject("Visuals");
            visualsRoot.transform.SetParent(_vehicleGo.transform, false);
            var bodyMesh = new GameObject("BodyMesh");
            bodyMesh.transform.SetParent(visualsRoot.transform, false);

            _wheelVisFL = CreateAnchor("VisFL", visualsRoot.transform, new Vector3(-0.88f, 0.36f, 1.42f));
            _wheelVisFR = CreateAnchor("VisFR", visualsRoot.transform, new Vector3(0.88f, 0.36f, 1.42f));
            Transform wheelVisRL = CreateAnchor("VisRL", visualsRoot.transform, new Vector3(-0.88f, 0.36f, -1.38f));
            Transform wheelVisRR = CreateAnchor("VisRR", visualsRoot.transform, new Vector3(0.88f, 0.36f, -1.38f));

            visuals.ConfigureVisuals(bodyMesh.transform, _wheelVisFL, _wheelVisFR, wheelVisRL, wheelVisRR);
            _controller.ConfigureReferences(
                _vehicleData,
                rb,
                physicsRoot.transform,
                visualsRoot.transform,
                fl,
                fr,
                rl,
                rr,
                _inputHandler,
                physics,
                visuals);
            _controller.ApplyRigidbodyConfiguration();

            yield return WaitFixedSeconds(0.5f);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_vehicleGo != null) Object.Destroy(_vehicleGo);
            if (_floorGo != null) Object.Destroy(_floorGo);
            if (_vehicleData != null) Object.Destroy(_vehicleData);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Vehicle_StaysStableOnFlatGround_WithRaycastSuspension()
        {
            Assert.IsTrue(_controller.IsGrounded);
            Assert.AreEqual(4, _controller.GroundedWheelCount);
            Assert.Greater(_vehicleGo.transform.position.y, -0.05f);
            Assert.Less(_vehicleGo.transform.position.y, 0.25f);

            Vector3 euler = _vehicleGo.transform.eulerAngles;
            float pitch = Mathf.DeltaAngle(0f, euler.x);
            float roll = Mathf.DeltaAngle(0f, euler.z);
            Assert.Less(Mathf.Abs(pitch), 3f);
            Assert.Less(Mathf.Abs(roll), 3f);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Vehicle_AcceleratesAndRespectsMaxSpeed()
        {
            _inputHandler.SetManualInputOverride(1f, 0f, 0f);
            yield return WaitFixedSeconds(3.5f);

            float speedAt35s = _controller.ForwardSpeedKmh;
            Assert.Greater(speedAt35s, 85f, "Vehicle should accelerate strongly under full throttle.");

            yield return WaitFixedSeconds(12.0f);

            float topSpeed = _controller.ForwardSpeedKmh;
            Assert.Greater(topSpeed, 210f);
            Assert.LessOrEqual(topSpeed, _vehicleData.MaxSpeedKmh + 5f, "Vehicle must respect MaxSpeedKmh cap.");
        }

        [UnityTest]
        public IEnumerator Vehicle_BrakesToStop_AndEntersReverse()
        {
            _inputHandler.SetManualInputOverride(1f, 0f, 0f);
            yield return WaitFixedSeconds(2.0f);
            Assert.Greater(_controller.ForwardSpeedKmh, 50f);

            _inputHandler.SetManualInputOverride(0f, 1f, 0f);
            yield return WaitFixedSeconds(2.5f);

            Assert.Less(_controller.ForwardSpeedKmh, 5f, "Braking should bring vehicle to a stop.");

            yield return WaitFixedSeconds(1.5f);
            Assert.Less(_controller.ForwardSpeedKmh, -15f, "Holding brake from rest should enter reverse.");
            Assert.GreaterOrEqual(_controller.ForwardSpeedKmh, -(_vehicleData.ReverseSpeedKmh + 5f));
        }

        [UnityTest]
        public IEnumerator Vehicle_SteersLeftAndRight_AndMaintainsLateralStability()
        {
            _inputHandler.SetManualInputOverride(1f, 0f, 0f);
            yield return WaitFixedSeconds(1.5f);

            float startYaw = _vehicleGo.transform.eulerAngles.y;

            _inputHandler.SetManualInputOverride(1f, 0f, 1f);
            yield return WaitFixedSeconds(1.0f);
            float rightDelta = Mathf.DeltaAngle(startYaw, _vehicleGo.transform.eulerAngles.y);
            Assert.Greater(rightDelta, 15f, "Positive steering should turn vehicle right.");

            _inputHandler.SetManualInputOverride(1f, 0f, -1f);
            yield return WaitFixedSeconds(1.5f);
            float leftDelta = Mathf.DeltaAngle(_vehicleGo.transform.eulerAngles.y, startYaw + rightDelta);
            Assert.Greater(leftDelta, 15f, "Negative steering should turn vehicle left.");

            float roll = Mathf.Abs(Mathf.DeltaAngle(0f, _vehicleGo.transform.eulerAngles.z));
            Assert.Less(roll, 8f, "Vehicle should not flip while steering at speed.");
        }

        [UnityTest]
        public IEnumerator VehicleVisuals_SpinsWheelsAndSteersFrontWheels()
        {
            _inputHandler.SetManualInputOverride(1f, 0f, 1f);
            yield return WaitFixedSeconds(1.0f);

            float steerY = Mathf.DeltaAngle(0f, _wheelVisFR.localEulerAngles.y);
            Assert.Greater(steerY, 5f, "Front visual wheel should rotate around Y when steering right.");
            Assert.AreEqual(0, _controller.VisualsRoot.GetComponentsInChildren<Collider>(true).Length);
        }

        private static Transform CreateAnchor(string name, Transform parent, Vector3 localPos)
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
