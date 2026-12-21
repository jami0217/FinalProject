using System;
using System.Collections.Generic;
using UnityEngine;

namespace FinalProject.Gym.Core
{
    /// <summary>Small cross-scene source of truth for completed gym equipment.</summary>
    [DisallowMultipleComponent]
    public sealed class GymEquipmentProgress : MonoBehaviour
    {
        private static readonly string[] EquipmentIds = { "Dumbbell", "Treadmill", "Squat", "SpinBike", "PullUp" };
        private static GymEquipmentProgress instance;
        private readonly HashSet<string> completed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public static GymEquipmentProgress Instance
        {
            get
            {
                if (instance == null) EnsureInstance();
                return instance;
            }
        }

        public IReadOnlyCollection<string> CompletedEquipmentIds => completed;
        public int CompletedCount => completed.Count;
        public int TotalCount => EquipmentIds.Length;
        public event Action ProgressChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap() => EnsureInstance();

        private static void EnsureInstance()
        {
            if (instance != null) return;
            GymEquipmentProgress existing = FindFirstObjectByType<GymEquipmentProgress>();
            if (existing != null) { instance = existing; return; }
            new GameObject("GymEquipmentProgress").AddComponent<GymEquipmentProgress>();
        }

        private void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public bool MarkEquipmentCompleted(string equipmentId)
        {
            if (string.IsNullOrWhiteSpace(equipmentId)) return false;
            string canonical = Canonicalize(equipmentId);
            if (canonical == null || !completed.Add(canonical)) return false;
            ProgressChanged?.Invoke();
            return true;
        }

        public bool IsCompleted(string equipmentId)
        {
            string canonical = Canonicalize(equipmentId);
            return canonical != null && completed.Contains(canonical);
        }

        public void ResetProgress()
        {
            if (completed.Count == 0) return;
            completed.Clear();
            ProgressChanged?.Invoke();
        }

        private static string Canonicalize(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            foreach (string known in EquipmentIds)
                if (string.Equals(id.Trim(), known, StringComparison.OrdinalIgnoreCase)) return known;
            switch (id.Trim().Replace(" ", string.Empty).Replace("-", string.Empty).ToLowerInvariant())
            {
                case "dumbbell": case "weightlifting": case "weightlifting2": return "Dumbbell";
                case "treadmill": return "Treadmill";
                case "squat": return "Squat";
                case "bike": case "spinningbike": case "spinbike": return "SpinBike";
                case "pullup": case "pullupbalance": return "PullUp";
                default: return null;
            }
        }
    }
}
