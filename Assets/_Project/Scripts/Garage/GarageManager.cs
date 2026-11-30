using System;
using NextSpeed.Core;
using NextSpeed.Progression;
using NextSpeed.Vehicle.Core;
using NextSpeed.Vehicle.Data;
using UnityEngine;

namespace NextSpeed.Garage
{
    /// <summary>
    /// Controls the 3D showroom preview, car browsing, paint switching, unlock purchase, and stat upgrades.
    /// Never allows using an unowned vehicle.
    /// </summary>
    public sealed class GarageManager : MonoBehaviour
    {
        [Header("Showroom References")]
        [SerializeField] private Transform turntableAnchor;
        [SerializeField] private GameObject showcaseVehiclePrefab;

        private VehicleController _previewVehicle;
        private int _previewCarIndex;

        public int PreviewCarIndex => _previewCarIndex;
        public VehicleData PreviewCarData { get; private set; }
        public int CarCount => ProgressionManager.Instance?.Catalog?.Cars?.Count ?? 0;

        public event Action OnPreviewChanged;

        private void Start()
        {
            SpawnPreviewVehicle();
            SelectInitialPreviewIndex();
            RefreshPreview();
        }

        public void Configure(Transform anchor, GameObject vehiclePrefab)
        {
            turntableAnchor = anchor;
            showcaseVehiclePrefab = vehiclePrefab;
        }

        public void NextCar()
        {
            int count = CarCount;
            if (count <= 0) return;
            _previewCarIndex = (_previewCarIndex + 1) % count;
            RefreshPreview();
        }

        public void PreviousCar()
        {
            int count = CarCount;
            if (count <= 0) return;
            _previewCarIndex = (_previewCarIndex - 1 + count) % count;
            RefreshPreview();
        }

        public bool IsPreviewCarOwned()
        {
            return PreviewCarData != null &&
                   ProgressionManager.Instance != null &&
                   ProgressionManager.Instance.IsCarOwned(PreviewCarData.VehicleId);
        }

        public bool IsPreviewCarSelected()
        {
            return PreviewCarData != null &&
                   ProgressionManager.Instance != null &&
                   ProgressionManager.Instance.SelectedCarId == PreviewCarData.VehicleId;
        }

        public bool TrySelectPreviewCar()
        {
            if (PreviewCarData == null || ProgressionManager.Instance == null) return false;
            bool ok = ProgressionManager.Instance.TrySelectCar(PreviewCarData.VehicleId);
            if (ok) RefreshPreview();
            return ok;
        }

        public bool TryBuyPreviewCar()
        {
            if (PreviewCarData == null || ProgressionManager.Instance == null) return false;
            bool ok = ProgressionManager.Instance.TryPurchaseCar(PreviewCarData.VehicleId);
            if (ok) RefreshPreview();
            return ok;
        }

        public bool TryUpgradePreviewStat(UpgradeStatType stat)
        {
            if (PreviewCarData == null || ProgressionManager.Instance == null) return false;
            bool ok = ProgressionManager.Instance.TryUpgradeStat(PreviewCarData.VehicleId, stat);
            if (ok) RefreshPreview();
            return ok;
        }

        public bool TrySetPreviewPaint(int paintIndex)
        {
            if (PreviewCarData == null || ProgressionManager.Instance == null) return false;
            bool ok = ProgressionManager.Instance.TrySetCarPaint(PreviewCarData.VehicleId, paintIndex);
            if (ok) RefreshPreview();
            return ok;
        }

        public void RefreshPreview()
        {
            var catalog = ProgressionManager.Instance?.Catalog;
            if (catalog == null || catalog.Cars == null || catalog.Cars.Count == 0)
            {
                return;
            }

            _previewCarIndex = Mathf.Clamp(_previewCarIndex, 0, catalog.Cars.Count - 1);
            PreviewCarData = catalog.Cars[_previewCarIndex];

            if (_previewVehicle != null && PreviewCarData != null)
            {
                string id = PreviewCarData.VehicleId;
                ProgressionManager prog = ProgressionManager.Instance;
                _previewVehicle.SetVehicleData(
                    PreviewCarData,
                    prog.GetUpgradeLevel(id, UpgradeStatType.TopSpeed),
                    prog.GetUpgradeLevel(id, UpgradeStatType.Acceleration),
                    prog.GetUpgradeLevel(id, UpgradeStatType.Handling),
                    prog.GetUpgradeLevel(id, UpgradeStatType.Nitro));

                Color paint = prog.GetCarPaintColor(id);
                _previewVehicle.Visuals?.ApplyPaintColor(paint);
            }

            OnPreviewChanged?.Invoke();
        }

        private void SelectInitialPreviewIndex()
        {
            var catalog = ProgressionManager.Instance?.Catalog;
            if (catalog == null || catalog.Cars == null) return;

            string selectedId = ProgressionManager.Instance.SelectedCarId;
            for (int i = 0; i < catalog.Cars.Count; i++)
            {
                if (catalog.Cars[i] != null && catalog.Cars[i].VehicleId == selectedId)
                {
                    _previewCarIndex = i;
                    return;
                }
            }
        }

        private void SpawnPreviewVehicle()
        {
            if (showcaseVehiclePrefab == null || _previewVehicle != null) return;

            Vector3 pos = turntableAnchor != null ? turntableAnchor.position : Vector3.zero;
            Quaternion rot = turntableAnchor != null ? turntableAnchor.rotation : Quaternion.Euler(0f, 150f, 0f);

            GameObject go = Instantiate(showcaseVehiclePrefab, pos, rot);
            go.name = "GarageShowcaseVehicle";
            if (turntableAnchor != null)
            {
                go.transform.SetParent(turntableAnchor, true);
            }

            // Disable physics simulation cleanly in Garage so showcase sits purely on turntable
            Rigidbody rb = go.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
                rb.useGravity = false;
            }

            _previewVehicle = go.GetComponent<VehicleController>();
            if (_previewVehicle != null)
            {
                _previewVehicle.SetControlsEnabled(false);
                if (_previewVehicle.Physics != null) _previewVehicle.Physics.enabled = false;
                if (_previewVehicle.InputHandler != null) _previewVehicle.InputHandler.enabled = false;
            }
        }
    }
}
