using System;
using System.IO;
using NextSpeed.Airborne;
using NextSpeed.Core;
using NextSpeed.Drift;
using NextSpeed.Nitro;
using NextSpeed.Progression;
using NextSpeed.Race;
using NextSpeed.Save;
using NextSpeed.Vehicle.Data;
using NUnit.Framework;
using UnityEngine;

namespace NextSpeed.Tests.EditMode
{
    public sealed class FullGameSystemsEditModeTests
    {
        private string _tempDir;

        [SetUp]
        public void SetUp()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "NextSpeed_Tests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
        }

        [TearDown]
        public void TearDown()
        {
            if (!string.IsNullOrEmpty(_tempDir) && Directory.Exists(_tempDir))
            {
                try
                {
                    Directory.Delete(_tempDir, true);
                }
                catch
                {
                    // Ignore OS file lock cleanup issues in temp folder
                }
            }
        }

        [Test]
        public void NitroSystem_Tiers_PerfectWindow_Shockwave_And_BrakeCancel()
        {
            var go = new GameObject("NitroTest");
            try
            {
                NitroSystem nitro = go.AddComponent<NitroSystem>();

                // Insufficient (<15%) does not activate
                nitro.ResetMeter(10f);
                nitro.TickFixed(true, false, false, 1.0f, 0.02f);
                Assert.AreEqual(NitroTier.None, nitro.ActiveTier);

                // Normal activation spawns Perfect window
                nitro.ResetMeter(60f);
                nitro.TickFixed(true, false, false, 1.0f, 0.02f);
                Assert.AreEqual(NitroTier.Normal, nitro.ActiveTier);
                Assert.IsTrue(nitro.HasPerfectWindow);

                // Drain until inside Perfect window, then press Nitro to trigger Perfect tier
                int guard = 0;
                while (!nitro.IsInPerfectWindow && guard++ < 200)
                {
                    nitro.TickFixed(false, false, false, 1.0f, 0.02f);
                }
                Assert.IsTrue(nitro.IsInPerfectWindow, "Expected meter to enter Perfect Nitro window.");
                nitro.TickFixed(true, false, false, 1.0f, 0.02f);
                Assert.AreEqual(NitroTier.Perfect, nitro.ActiveTier);

                // Brake cancels active Nitro
                nitro.TickFixed(false, false, true, 1.0f, 0.02f);
                Assert.AreEqual(NitroTier.None, nitro.ActiveTier);

                // 100% + double tap triggers Shockwave with aura & immunity
                nitro.ResetMeter(100f);
                nitro.TickFixed(false, true, false, 1.0f, 0.02f);
                Assert.AreEqual(NitroTier.Shockwave, nitro.ActiveTier);
                Assert.IsTrue(nitro.HasKnockdownAura);
                Assert.IsTrue(nitro.HasKnockdownImmunity);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void DriftSystem_Entry_NitroCharge_AntiInfiniteGuard_And_NitroCancel()
        {
            var go = new GameObject("DriftTest");
            try
            {
                DriftSystem drift = go.AddComponent<DriftSystem>();
                drift.ResetState();

                // Below 80 km/h does not enter drift
                drift.TickFixed(true, 70f, 1f, true, false, 1f, 0.02f);
                Assert.IsFalse(drift.IsDrifting);

                // >=80 km/h + driftHeld + steer enters drift
                float gained = drift.TickFixed(true, 110f, 1f, true, false, 1f, 0.02f);
                Assert.IsTrue(drift.IsDrifting);
                Assert.Greater(gained, 0f);
                Assert.Less(drift.LateralGripScale, 0.8f);

                // Nitro triggers drift-cancel exit immediately
                drift.TickFixed(true, 120f, 1f, true, true, 1f, 0.02f);
                Assert.IsFalse(drift.IsDrifting);

                // Re-enter drift and run past MaxContinuousDriftSec (8.0s) anti-infinite guard
                drift.ResetState();
                drift.TickFixed(true, 120f, -1f, true, false, 1f, 0.02f);
                Assert.IsTrue(drift.IsDrifting);

                for (int i = 0; i < 420 && drift.IsDrifting; i++)
                {
                    drift.TickFixed(true, 110f, -1f, true, false, 1f, 0.02f);
                }

                Assert.IsFalse(drift.IsDrifting, "DriftSystem must enforce 8.0s anti-infinite drift guard.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void AirborneSystem_BarrelRoll_Spin360_And_LandingEvaluation()
        {
            var go = new GameObject("AirborneTest");
            try
            {
                AirborneSystem air = go.AddComponent<AirborneSystem>();
                air.ResetState();

                // Barrel roll ramp launch -> airborne + completes a barrel roll -> Clean landing
                air.TriggerRampLaunch(RampType.BarrelRoll, 8f, 9f, 1);
                float totalAirNitro = 0f;
                for (int i = 0; i < 55; i++)
                {
                    totalAirNitro += air.TickFixed(false, 1f, 0f, 1f, 6f, 0.02f);
                }

                Assert.IsTrue(air.IsAirborne);
                Assert.Greater(totalAirNitro, 5f);
                Assert.GreaterOrEqual(air.CompletedBarrelRolls, 1);

                AirborneLandingResult cleanResult = air.EvaluateLanding(4f, 6f, false);
                Assert.AreEqual(LandingQuality.Clean, cleanResult.Quality);
                Assert.Greater(cleanResult.NitroReward, 15f);

                // Hard landing & Wreck landing thresholds
                air.TriggerRampLaunch(RampType.Flat, 5f, 6f, 1);
                air.TickFixed(false, 0f, 0f, 0f, 3f, 0.1f);
                AirborneLandingResult hardResult = air.EvaluateLanding(34f, 5f, false);
                Assert.AreEqual(LandingQuality.Hard, hardResult.Quality);
                Assert.Less(hardResult.SpeedMultiplier, 1f);

                air.TriggerRampLaunch(RampType.Flat, 5f, 6f, 1);
                air.TickFixed(false, 0f, 0f, 0f, 3f, 0.1f);
                AirborneLandingResult wreckResult = air.EvaluateLanding(10f, 75f, false);
                Assert.AreEqual(LandingQuality.Wreck, wreckResult.Quality);

                // 360 Spin completes cleanly at high speed
                air.ResetState();
                Assert.IsTrue(air.TryTrigger360Spin(120f, true, 1f));
                for (int i = 0; i < 45; i++)
                {
                    air.TickFixed(true, 1f, 0f, 0f, 0f, 0.02f);
                }
                Assert.GreaterOrEqual(air.CompletedSpins, 1);
                Assert.IsFalse(air.IsSpinning360);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void SaveManager_AtomicWrite_Reload_And_BackupRecovery()
        {
            string savePath = Path.Combine(_tempDir, "nextspeed_save.json");
            var go = new GameObject("SaveManagerTest");
            try
            {
                SaveManager save = go.AddComponent<SaveManager>();
                save.InitializeWithCustomPath(savePath);

                // Modify credits, save twice so .bak exists with valid snapshot
                save.Data.credits = 4500;
                Assert.IsTrue(save.Save());
                save.Data.credits = 7200;
                Assert.IsTrue(save.Save());

                Assert.IsTrue(File.Exists(savePath));
                Assert.IsTrue(File.Exists(savePath + ".bak"));

                // Reload cleanly from disk
                save.Data.credits = 0;
                save.Load();
                Assert.AreEqual(7200, save.Data.credits);

                // Corrupt primary file -> should recover from .bak
                File.WriteAllText(savePath, "{ corrupted json !!!");
                save.Load();
                Assert.AreEqual(4500, save.Data.credits);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void ProgressionManager_EnforcesOwnership_NonNegativeCredits_MaxUpgradeCap_And_NoDuplicateReward()
        {
            string savePath = Path.Combine(_tempDir, "prog_save.json");
            var saveGo = new GameObject("SaveMgr");
            var progGo = new GameObject("ProgMgr");
            VehicleData starterCar = ScriptableObject.CreateInstance<VehicleData>();
            VehicleData lockedCar = ScriptableObject.CreateInstance<VehicleData>();
            GameCatalog catalog = ScriptableObject.CreateInstance<GameCatalog>();

            try
            {
                starterCar.ConfigureCarProfile("ns01_apex_gt", "Apex GT", VehicleClass.ClassC, 0, 260f, 22f, 1.3f, 1.1f, 1.0f, "#1E6BFF", "#00E5FF");
                lockedCar.ConfigureCarProfile("ns02_vortex_rs", "Vortex RS", VehicleClass.ClassB, 3500, 300f, 25f, 1.4f, 1.2f, 1.1f, "#FF2D55", "#FFD166");
                catalog.Configure(new[] { starterCar, lockedCar }, null, null, null);

                SaveManager save = saveGo.AddComponent<SaveManager>();
                save.InitializeWithCustomPath(savePath);

                ProgressionManager prog = progGo.AddComponent<ProgressionManager>();
                prog.SetCatalog(catalog);
                prog.Initialize();

                // Cannot select or purchase locked car when credits (1200) < 3500
                Assert.IsFalse(prog.TrySelectCar("ns02_vortex_rs"));
                Assert.IsFalse(prog.TryPurchaseCar("ns02_vortex_rs"));
                Assert.GreaterOrEqual(prog.Credits, 0);

                // Award race reward once; second call with same raceInstanceGuid must return 0 credits
                string raceGuid = Guid.NewGuid().ToString("N");
                RaceRewardSummary firstReward = prog.AwardRaceRewards(raceGuid, RaceModeType.QuickRace, "track_city", 1, 4, 2, 3, null, 75f, 36f);
                RaceRewardSummary dupReward = prog.AwardRaceRewards(raceGuid, RaceModeType.QuickRace, "track_city", 1, 4, 2, 3, null, 75f, 36f);
                Assert.Greater(firstReward.CreditsEarned, 0);
                Assert.AreEqual(0, dupReward.CreditsEarned);

                // Give enough credits and verify max upgrade cap = 5
                save.Data.credits = 100000;
                for (int i = 0; i < 8; i++)
                {
                    bool upgraded = prog.TryUpgradeStat("ns01_apex_gt", UpgradeStatType.TopSpeed);
                    if (i < ProgressionManager.MaxUpgradeLevel)
                    {
                        Assert.IsTrue(upgraded);
                    }
                    else
                    {
                        Assert.IsFalse(upgraded);
                    }
                }
                Assert.AreEqual(ProgressionManager.MaxUpgradeLevel, prog.GetUpgradeLevel("ns01_apex_gt", UpgradeStatType.TopSpeed));

                // Can purchase locked car when affordable and select it
                Assert.IsTrue(prog.TryPurchaseCar("ns02_vortex_rs"));
                Assert.IsTrue(prog.IsCarOwned("ns02_vortex_rs"));
                Assert.IsTrue(prog.TrySelectCar("ns02_vortex_rs"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(catalog);
                UnityEngine.Object.DestroyImmediate(lockedCar);
                UnityEngine.Object.DestroyImmediate(starterCar);
                UnityEngine.Object.DestroyImmediate(progGo);
                UnityEngine.Object.DestroyImmediate(saveGo);
            }
        }

        [Test]
        public void RaceParticipant_SequentialCheckpoints_AntiSkip_And_ProgressRanking()
        {
            var participant = new RaceParticipant(0, "Player", true, null, totalLaps: 2, checkpointCount: 3);

            // Out-of-order checkpoint skip must be rejected
            Assert.IsFalse(participant.TryPassCheckpoint(1, 5f, out _));
            Assert.IsFalse(participant.TryPassCheckpoint(2, 6f, out _));
            Assert.AreEqual(0, participant.CheckpointsPassedInLap);

            // Sequential Lap 1: 0 -> 1 -> 2
            Assert.IsFalse(participant.TryPassCheckpoint(0, 10f, out _));
            Assert.IsFalse(participant.TryPassCheckpoint(1, 20f, out _));
            Assert.IsTrue(participant.TryPassCheckpoint(2, 30f, out bool finishedLap1));
            Assert.IsFalse(finishedLap1);
            Assert.AreEqual(2, participant.CurrentLap);

            // Sequential Lap 2: 0 -> 1 -> 2 -> Finish
            Assert.IsFalse(participant.TryPassCheckpoint(0, 40f, out _));
            Assert.IsFalse(participant.TryPassCheckpoint(1, 50f, out _));
            Assert.IsTrue(participant.TryPassCheckpoint(2, 62f, out bool finishedLap2));
            Assert.IsTrue(finishedLap2);
            Assert.IsTrue(participant.IsFinished);
            Assert.AreEqual(30f, participant.BestLapTimeSec, 0.01f);

            // Leader vs trailing participant progress score ordering
            var behind = new RaceParticipant(1, "AI", false, null, totalLaps: 2, checkpointCount: 3);
            behind.UpdateProgress(0.25f);
            participant.UpdateProgress(1.0f);
            Assert.Greater(participant.TotalProgressScore, behind.TotalProgressScore);
        }
    }
}
