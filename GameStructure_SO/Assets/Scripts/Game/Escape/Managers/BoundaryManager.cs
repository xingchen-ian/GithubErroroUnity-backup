using GameStructureSO.Game.Escape.Controllers;
using UnityEngine;

namespace GameStructureSO.Game.Escape.Managers
{
    /// <summary>
    /// Handles boundary-based win condition for Phase 1.
    /// </summary>
    public class BoundaryManager : MonoBehaviour
    {
        [SerializeField] private EscapeManager escapeManager;
        [SerializeField] private bool logBoundaryCross = true;

        private bool hasTriggeredWin;
        public bool HasTriggeredWin => hasTriggeredWin;
        public Vector3 LastTriggerPosition { get; private set; }

        private void Awake()
        {
            if (escapeManager == null)
            {
                escapeManager = EscapeManager.Instance;
            }
        }

        public void NotifyBoundaryCrossed(SoldierController soldier, BoundaryTrigger trigger)
        {
            if (hasTriggeredWin || soldier == null)
            {
                return;
            }

            hasTriggeredWin = true;
            LastTriggerPosition = trigger.transform.position;

            if (logBoundaryCross)
            {
                Debug.Log($"[BoundaryManager] Boundary crossed at: {trigger.transform.position}");
            }

            if (escapeManager != null)
            {
                escapeManager.TriggerEscapeSuccess("BoundaryCrossed");
            }
        }
    }
}

