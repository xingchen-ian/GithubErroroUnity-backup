using GameStructureSO.Game.Escape.Managers;
using UnityEngine;

namespace GameStructureSO.Game.Escape.Controllers
{
    /// <summary>
    /// Boundary trigger that reports crossing to BoundaryManager.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class BoundaryTrigger : MonoBehaviour
    {
        [SerializeField] private BoundaryManager boundaryManager;

        private void Awake()
        {
            if (boundaryManager == null)
            {
                boundaryManager = FindFirstObjectByType<BoundaryManager>();
            }
        }

        private void Reset()
        {
            Collider col = GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            SoldierController soldier = other.GetComponentInParent<SoldierController>();
            if (soldier == null || boundaryManager == null)
            {
                return;
            }

            boundaryManager.NotifyBoundaryCrossed(soldier, this);
        }
    }
}

