using System.Collections.Generic;
using GameStructureSO.Game.Escape.Controllers;
using UnityEngine;

namespace GameStructureSO.Game.Escape.Managers
{
    /// <summary>
    /// Phase 1 run bootstrap: random spawn selection.
    /// </summary>
    public class RunDirector : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SoldierController playerSoldier;

        [Header("Spawn Settings")]
        [SerializeField] private List<Transform> spawnPoints = new List<Transform>();
        [SerializeField] private bool autoCollectSpawnPointMarkers = true;
        [SerializeField] private float minDistanceFromDrone = 8f;
        [SerializeField] private bool randomizeYaw = true;

        public Transform LastSelectedSpawnPoint { get; private set; }
        public int LastCandidateCount { get; private set; }
        public int LastFilteredCount { get; private set; }

        private void Start()
        {
            InitializeRun();
        }

        [ContextMenu("Initialize Run")]
        public void InitializeRun()
        {
            if (playerSoldier == null)
            {
                playerSoldier = FindFirstObjectByType<SoldierController>();
            }

            if (playerSoldier == null)
            {
                Debug.LogWarning("[RunDirector] SoldierController not found.");
                return;
            }

            List<Transform> candidates = GetSpawnCandidates();
            LastCandidateCount = candidates.Count;
            if (candidates.Count == 0)
            {
                Debug.LogWarning("[RunDirector] No spawn points found. Keep current player position.");
                LastSelectedSpawnPoint = null;
                LastFilteredCount = 0;
                return;
            }

            List<Transform> filtered = FilterByDroneDistance(candidates);
            LastFilteredCount = filtered.Count;
            if (filtered.Count == 0)
            {
                filtered = candidates;
            }

            Transform selected = filtered[Random.Range(0, filtered.Count)];
            LastSelectedSpawnPoint = selected;
            playerSoldier.transform.position = selected.position;

            if (randomizeYaw)
            {
                float yaw = Random.Range(0f, 360f);
                playerSoldier.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            }
            else
            {
                playerSoldier.transform.rotation = selected.rotation;
            }

            Debug.Log($"[RunDirector] Spawned player at: {selected.position}");
        }

        private List<Transform> GetSpawnCandidates()
        {
            var result = new List<Transform>();

            foreach (Transform point in spawnPoints)
            {
                if (point != null)
                {
                    result.Add(point);
                }
            }

            if (autoCollectSpawnPointMarkers)
            {
                SpawnPointMarker[] markers = FindObjectsByType<SpawnPointMarker>(FindObjectsSortMode.None);
                foreach (SpawnPointMarker marker in markers)
                {
                    if (marker != null && marker.transform != null && !result.Contains(marker.transform))
                    {
                        result.Add(marker.transform);
                    }
                }
            }

            return result;
        }

        private List<Transform> FilterByDroneDistance(List<Transform> candidates)
        {
            var result = new List<Transform>();
            DroneController[] drones = FindObjectsByType<DroneController>(FindObjectsSortMode.None);

            if (drones.Length == 0)
            {
                result.AddRange(candidates);
                return result;
            }

            foreach (Transform candidate in candidates)
            {
                bool valid = true;
                foreach (DroneController drone in drones)
                {
                    if (drone == null) continue;
                    float distance = Vector3.Distance(candidate.position, drone.transform.position);
                    if (distance < minDistanceFromDrone)
                    {
                        valid = false;
                        break;
                    }
                }

                if (valid)
                {
                    result.Add(candidate);
                }
            }

            return result;
        }
    }
}

