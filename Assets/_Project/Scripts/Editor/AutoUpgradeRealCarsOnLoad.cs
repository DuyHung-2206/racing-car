using System.IO;
using UnityEditor;

namespace NextSpeed.Editor
{
    /// <summary>
    /// One-shot Editor startup hook: if real 3D car visual prefabs have not been generated yet,
    /// triggers CompleteGameSetupTool.BuildAllAssetsAndScenes() automatically after compile finishes.
    /// </summary>
    [InitializeOnLoad]
    internal static class AutoUpgradeRealCarsOnLoad
    {
        private const string MarkerPrefabPath = "Assets/_Project/Prefabs/Vehicles/Visuals/Visual_NS01_ApexGT.prefab";
        private const string MarkerCityMeshPath = "Assets/_Project/Materials/Tracks/MESH_track_city_Road.asset";
        private const string MarkerCoastalMeshPath = "Assets/_Project/Materials/Tracks/MESH_track_coastal_Road.asset";
        private const string MarkerMountainMeshPath = "Assets/_Project/Materials/Tracks/MESH_track_mountain_Road.asset";
        private const string MarkerRunoffMeshPath = "Assets/_Project/Materials/Tracks/MESH_track_mountain_Runoff.asset";
        private const string MarkerAirWallMeshPath = "Assets/_Project/Materials/Tracks/MESH_track_mountain_AirWall.asset";
        private const string MarkerGpV4Path = "Assets/_Project/Materials/Tracks/track_gp_v4.txt";
        private const string MarkerBedrillMatPath = "Assets/_Project/Materials/ConvertedCars/URP_BEDRILL_TrackEnv.mat";
        private const string MarkerRoadTexPath = "Assets/_Project/Materials/Textures/TEX_AsphaltRoad.png";
        private const string MarkerCheckeredTexPath = "Assets/_Project/Materials/Textures/TEX_StartFinishCheckered.png";
        private static bool _scheduledThisReload;

        static AutoUpgradeRealCarsOnLoad()
        {
            if (_scheduledThisReload || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            if (NeedsRebuild())
            {
                _scheduledThisReload = true;
                EditorApplication.delayCall += RunUpgradeOnce;
            }
        }

        private static bool NeedsRebuild()
        {
            return !File.Exists(MarkerPrefabPath)
                || !File.Exists(MarkerCityMeshPath)
                || !File.Exists(MarkerCoastalMeshPath)
                || !File.Exists(MarkerMountainMeshPath)
                || !File.Exists(MarkerRunoffMeshPath)
                || !File.Exists(MarkerAirWallMeshPath)
                || !File.Exists(MarkerGpV4Path)
                || !File.Exists(MarkerBedrillMatPath)
                || !File.Exists(MarkerRoadTexPath)
                || !File.Exists(MarkerCheckeredTexPath);
        }

        private static void RunUpgradeOnce()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += RunUpgradeOnce;
                return;
            }

            if (NeedsRebuild())
            {
                CompleteGameSetupTool.BuildAllAssetsAndScenes();
            }
        }
    }
}
