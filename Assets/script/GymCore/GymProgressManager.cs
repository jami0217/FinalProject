using System;
using System.Collections.Generic;
using UnityEngine;

namespace FinalProject.Gym.Core
{
    public enum GymStationCompletionSource { Workout, Skipped }

    [DisallowMultipleComponent]
    public sealed class GymProgressManager : MonoBehaviour
    {
        [SerializeField] private GymStationDefinition[] stations = GymStationDefinition.Defaults();
        private GymProgressModel model;
        // Provenance only; the existing model remains the sole authority for completion and 5/5.
        private readonly Dictionary<string, GymStationCompletionSource> completionSources = new Dictionary<string, GymStationCompletionSource>();
        public event Action ProgressChanged;
        public event Action AllStationsCompleted;
        public event Action RoundReset;
        public int CompletedCount => Model.CompletedCount;
        public int TotalCount => Model.TotalCount;
        public bool AllCompleted => Model.AllCompleted;
        public int RoundVersion { get; private set; }
        public IReadOnlyList<GymStationDefinition> Stations => Model.Stations;
        private GymProgressModel Model { get { if (model == null) Initialize(stations); return model; } }

        private void Initialize(GymStationDefinition[] definitions)
        {
            try { model = new GymProgressModel(definitions); }
            catch (ArgumentException error)
            {
                Debug.LogWarning(error.Message + " Using five default stations for this Play session; fix the Inspector list.", this);
                model = new GymProgressModel(GymStationDefinition.Defaults());
            }
        }

        public bool ConfigureStations(GymStationDefinition[] definitions)
        {
            GymProgressModel replacement;
            try { replacement = new GymProgressModel(definitions); }
            catch (ArgumentException error) { Debug.LogWarning(error.Message, this); return false; }
            if (Model.HasAnyProgress)
            {
                for (int i = 0; i < TotalCount; i++)
                    if (Model.Stations[i].id != replacement.Stations[i].id)
                    { Debug.LogWarning("Station IDs cannot change during an active round. Existing progress was kept.", this); return false; }
                return true;
            }
            stations = definitions;
            model = replacement;
            ProgressChanged?.Invoke();
            return true;
        }

        // The saved gym uses these two legacy IDs. Resolve at the existing boundary; never rewrite Scene fields.
        private string ResolveStationId(string id)
        {
            if (Model.Contains(id)) return id;
            if (string.Equals(id, "spinning bike", StringComparison.OrdinalIgnoreCase) && Model.Contains("Bike")) return "Bike";
            if (string.Equals(id, "leg press machine", StringComparison.OrdinalIgnoreCase) && Model.Contains("LegPress")) return "LegPress";
            if (string.Equals(id, "SpinBike", StringComparison.OrdinalIgnoreCase) && Model.Contains("Bike")) return "Bike";
            if (string.Equals(id, "PullUp", StringComparison.OrdinalIgnoreCase) && Model.Contains("LegPress")) return "LegPress";
            return id;
        }
        public GymStationState GetState(string id) => Model.GetState(ResolveStationId(id));
        public bool IsCompleted(string id) => Model.GetState(ResolveStationId(id)) == GymStationState.Completed;
        public GymStationCompletionSource GetCompletionSource(string id)
        {
            id = ResolveStationId(id);
            return id != null && completionSources.TryGetValue(id, out GymStationCompletionSource source) ? source : GymStationCompletionSource.Workout;
        }
        public int GetCompletedCount(bool includeSkipped)
        {
            if (includeSkipped) return CompletedCount;
            int count = 0;
            foreach (GymStationDefinition station in Stations)
                if (IsCompleted(station.id) && GetCompletionSource(station.id) != GymStationCompletionSource.Skipped) count++;
            return count;
        }
        public bool StartStation(string id)
        {
            id = ResolveStationId(id);
            GymStationState previous = Model.GetState(id);
            if (!Model.StartStation(id)) { Debug.LogWarning("Unregistered station ID: " + (id ?? "<null>"), this); return false; }
            if (previous != Model.GetState(id)) ProgressChanged?.Invoke();
            return true;
        }
        public bool CompleteStation(string id) => CompleteStation(id, GymStationCompletionSource.Workout);
        public bool SkipStation(string id) => CompleteStation(id, GymStationCompletionSource.Skipped);
        public bool CompleteStation(string id, GymStationCompletionSource source)
        {
            id = ResolveStationId(id);
            if (!Model.CompleteStation(id)) return false;
            completionSources[id] = source;
            ProgressChanged?.Invoke();
            if (AllCompleted) AllStationsCompleted?.Invoke();
            return true;
        }
        public void ResetRound()
        {
            Model.Reset();
            completionSources.Clear();
            RoundVersion++;
            RoundReset?.Invoke();
            ProgressChanged?.Invoke();
        }
    }
}
