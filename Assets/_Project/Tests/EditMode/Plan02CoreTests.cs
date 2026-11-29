using System;
using NextSpeed.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NextSpeed.Tests.EditMode
{
    public sealed class Plan02CoreTests
    {
        private GameObject _tempGo;

        [TearDown]
        public void TearDown()
        {
            if (_tempGo != null)
            {
                UnityEngine.Object.DestroyImmediate(_tempGo);
                _tempGo = null;
            }
        }

        [Test]
        public void GameState_ContainsAllRequiredPlan02States()
        {
            string[] names = Enum.GetNames(typeof(GameState));
            CollectionAssert.AreEquivalent(
                new[]
                {
                    "Initializing",
                    "MainMenu",
                    "Loading",
                    "Garage",
                    "Countdown",
                    "Racing",
                    "Paused",
                    "Results"
                },
                names);
        }

        [Test]
        public void SceneNames_MatchNumberedPlan02Conventions()
        {
            Assert.AreEqual("00_Bootstrap", SceneNames.Bootstrap);
            Assert.AreEqual("01_MainMenu", SceneNames.MainMenu);
            Assert.AreEqual("02_Garage", SceneNames.Garage);
            Assert.AreEqual("03_Race_City", SceneNames.RaceCity);
            Assert.AreEqual("99_Test_Vehicle", SceneNames.TestVehicle);
        }

        [Test]
        public void GameManager_SetState_RaisesEventOnlyOnChange()
        {
            _tempGo = new GameObject("TestGameManager");
            GameManager gm = _tempGo.AddComponent<GameManager>();
            gm.Initialize();

            int transitions = 0;
            GameState observedPrev = GameState.Initializing;
            GameState observedCurr = GameState.Initializing;
            gm.OnGameStateChanged += (prev, curr) =>
            {
                transitions++;
                observedPrev = prev;
                observedCurr = curr;
            };

            gm.SetState(GameState.MainMenu);
            gm.SetState(GameState.MainMenu);

            Assert.AreEqual(1, transitions);
            Assert.AreEqual(GameState.Initializing, observedPrev);
            Assert.AreEqual(GameState.MainMenu, observedCurr);
            Assert.AreEqual(GameState.MainMenu, gm.CurrentState);
        }

        [Test]
        public void GameSettingsData_JsonRoundTrip_AndSanitize_ClampValues()
        {
            var dirty = new GameSettingsData
            {
                masterVolume = 2.5f,
                musicVolume = -0.3f,
                sfxVolume = 0.5f,
                qualityLevel = -10,
                resolutionWidth = 100,
                resolutionHeight = 50,
                fullscreen = false,
                vSyncEnabled = true
            };

            string json = JsonUtility.ToJson(dirty);
            GameSettingsData restored = GameSettings.Sanitize(JsonUtility.FromJson<GameSettingsData>(json), 0);

            Assert.AreEqual(1f, restored.masterVolume);
            Assert.AreEqual(0f, restored.musicVolume);
            Assert.AreEqual(0.5f, restored.sfxVolume);
            Assert.GreaterOrEqual(restored.qualityLevel, 0);
            Assert.AreEqual(1920, restored.resolutionWidth);
            Assert.AreEqual(1080, restored.resolutionHeight);
            Assert.IsFalse(restored.fullscreen);
            Assert.IsTrue(restored.vSyncEnabled);
        }

        [Test]
        public void InputActionsAsset_HasRequiredPlayerAndUIMaps()
        {
            var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(
                "Assets/_Project/Settings/Input/NextSpeed_InputActions.inputactions");
            Assert.IsNotNull(asset, "NextSpeed_InputActions.inputactions asset could not be loaded.");

            InputActionMap playerMap = asset.FindActionMap("Player", false);
            Assert.IsNotNull(playerMap);
            Assert.IsNotNull(playerMap.FindAction("Accelerate", false));
            Assert.IsNotNull(playerMap.FindAction("Brake", false));
            Assert.IsNotNull(playerMap.FindAction("Steering", false));
            Assert.IsNotNull(playerMap.FindAction("Drift", false));
            Assert.IsNotNull(playerMap.FindAction("Nitro", false));
            Assert.IsNotNull(playerMap.FindAction("Pause", false));

            InputActionMap uiMap = asset.FindActionMap("UI", false);
            Assert.IsNotNull(uiMap);
            Assert.IsNotNull(uiMap.FindAction("Navigate", false));
            Assert.IsNotNull(uiMap.FindAction("Submit", false));
            Assert.IsNotNull(uiMap.FindAction("Cancel", false));
        }
    }
}
