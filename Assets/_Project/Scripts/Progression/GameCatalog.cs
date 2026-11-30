using System;
using System.Collections.Generic;
using NextSpeed.Track;
using NextSpeed.Vehicle.Data;
using UnityEngine;

namespace NextSpeed.Progression
{
    [Serializable]
    public struct PaintPreset
    {
        public string name;
        public Color color;
    }

    /// <summary>
    /// Central ScriptableObject registry of all playable cars, tracks, career events, and paint presets.
    /// </summary>
    [CreateAssetMenu(fileName = "GameCatalog", menuName = "NEXT SPEED/Progression/Game Catalog")]
    public sealed class GameCatalog : ScriptableObject
    {
        [SerializeField] private VehicleData[] cars;
        [SerializeField] private TrackData[] tracks;
        [SerializeField] private CareerEventData[] careerEvents;
        [SerializeField] private PaintPreset[] paintPresets;

        public IReadOnlyList<VehicleData> Cars => cars;
        public IReadOnlyList<TrackData> Tracks => tracks;
        public IReadOnlyList<CareerEventData> CareerEvents => careerEvents;
        public IReadOnlyList<PaintPreset> PaintPresets => paintPresets;

        public void Configure(
            VehicleData[] carList,
            TrackData[] trackList,
            CareerEventData[] eventList,
            PaintPreset[] paints)
        {
            cars = carList;
            tracks = trackList;
            careerEvents = eventList;
            paintPresets = paints;
        }

        public VehicleData FindCar(string carId)
        {
            if (cars == null || cars.Length == 0) return null;
            for (int i = 0; i < cars.Length; i++)
            {
                if (cars[i] != null && cars[i].VehicleId == carId) return cars[i];
            }

            return cars[0];
        }

        public TrackData FindTrack(string trackId)
        {
            if (tracks == null || tracks.Length == 0) return null;
            for (int i = 0; i < tracks.Length; i++)
            {
                if (tracks[i] != null && tracks[i].TrackId == trackId) return tracks[i];
            }

            return tracks[0];
        }

        public CareerEventData FindCareerEvent(string eventId)
        {
            if (careerEvents == null || string.IsNullOrEmpty(eventId)) return null;
            for (int i = 0; i < careerEvents.Length; i++)
            {
                if (careerEvents[i] != null && careerEvents[i].EventId == eventId) return careerEvents[i];
            }

            return null;
        }

        public Color GetPaintColor(int paintIndex, string fallbackHex = "#1E6BFF")
        {
            if (paintPresets != null && paintPresets.Length > 0)
            {
                int idx = Mathf.Clamp(paintIndex, 0, paintPresets.Length - 1);
                return paintPresets[idx].color;
            }

            ColorUtility.TryParseHtmlString(fallbackHex, out Color c);
            c.a = 1f;
            return c;
        }
    }
}
