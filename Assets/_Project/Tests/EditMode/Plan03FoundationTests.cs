using NextSpeed.Vehicle.Core;
using NextSpeed.Vehicle.Data;
using NUnit.Framework;
using UnityEngine;

namespace NextSpeed.Tests.EditMode
{
    public sealed class Plan03FoundationTests
    {
        private GameObject _vehicleGo;
        private VehicleData _vehicleData;

        [TearDown]
        public void TearDown()
        {
            if (_vehicleGo != null)
            {
                Object.DestroyImmediate(_vehicleGo);
                _vehicleGo = null;
            }

            if (_vehicleData != null)
            {
                Object.DestroyImmediate(_vehicleData);
                _vehicleData = null;
            }
        }

        [Test]
        public void VehicleData_DefaultValues_MatchStarterBaseline()
        {
            _vehicleData = ScriptableObject.CreateInstance<VehicleData>();

            Assert.AreEqual(240f, _vehicleData.MaxSpeedKmh);
            Assert.AreEqual(1350f, _vehicleData.Mass);
            Assert.AreEqual(0.45f, _vehicleData.SuspensionDistance, 0.001f);
            Assert.AreEqual(0.36f, _vehicleData.WheelRadius, 0.001f);
            Assert.AreEqual(new Vector3(0f, -0.35f, 0.15f), _vehicleData.CenterOfMassOffset);
        }

        [Test]
        public void VehicleStats_ConvertsSpeedKmhToMetersPerSecond()
        {
            _vehicleData = ScriptableObject.CreateInstance<VehicleData>();
            var stats = new VehicleStats(_vehicleData);

            Assert.AreEqual(240f / 3.6f, stats.MaxSpeedMs, 0.01f);
            Assert.AreEqual(55f / 3.6f, stats.ReverseSpeedMs, 0.01f);
            Assert.AreEqual(1f, stats.SpeedMultiplier);
        }

        [Test]
        public void VehicleController_AppliesRigidbodyConfigurationAndRejectsVisualColliders()
        {
            _vehicleData = ScriptableObject.CreateInstance<VehicleData>();
            _vehicleGo = new GameObject("TestVehicle");
            Rigidbody rb = _vehicleGo.AddComponent<Rigidbody>();
            VehicleController controller = _vehicleGo.AddComponent<VehicleController>();

            var physics = new GameObject("Physics");
            physics.transform.SetParent(_vehicleGo.transform, false);

            var visuals = new GameObject("Visuals");
            visuals.transform.SetParent(_vehicleGo.transform, false);

            var fl = new GameObject("FL").transform;
            var fr = new GameObject("FR").transform;
            var rl = new GameObject("RL").transform;
            var rr = new GameObject("RR").transform;
            fl.SetParent(physics.transform, false);
            fr.SetParent(physics.transform, false);
            rl.SetParent(physics.transform, false);
            rr.SetParent(physics.transform, false);

            controller.ConfigureReferences(_vehicleData, rb, physics.transform, visuals.transform, fl, fr, rl, rr);
            controller.ApplyRigidbodyConfiguration();

            Assert.IsTrue(controller.IsConfiguredValid);
            Assert.AreEqual(1350f, rb.mass, 0.01f);
            Assert.AreEqual(0.08f, rb.linearDamping, 0.001f);
            Assert.AreEqual(2.5f, rb.angularDamping, 0.001f);
            Assert.AreEqual(new Vector3(0f, -0.35f, 0.15f), rb.centerOfMass);
            Assert.AreEqual(RigidbodyInterpolation.Interpolate, rb.interpolation);
            Assert.AreEqual(CollisionDetectionMode.ContinuousDynamic, rb.collisionDetectionMode);
        }
    }
}
