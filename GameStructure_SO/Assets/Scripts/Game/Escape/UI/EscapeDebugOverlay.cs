using System.Text;
using GameStructureSO.Game.Escape.Controllers;
using GameStructureSO.Game.Escape.Managers;
using UnityEngine;

namespace GameStructureSO.Game.Escape.UI
{
    /// <summary>
    /// Minimal runtime debug overlay for Escape phase testing.
    /// Toggle with F3.
    /// </summary>
    public class EscapeDebugOverlay : MonoBehaviour
    {
        [Header("Display")]
        [SerializeField] private bool visibleByDefault = true;
        [SerializeField] private KeyCode toggleKey = KeyCode.F3;
        [SerializeField] private Vector2 topLeft = new Vector2(12f, 12f);
        [SerializeField] private Vector2 size = new Vector2(460f, 190f);

        private bool isVisible;
        private GUIStyle labelStyle;
        private StringBuilder sb;

        private EscapeManager escapeManager;
        private RunDirector runDirector;
        private BoundaryManager boundaryManager;
        private SoldierController soldierController;

        private void Awake()
        {
            isVisible = visibleByDefault;
            sb = new StringBuilder(512);
            labelStyle = new GUIStyle
            {
                fontSize = 13,
                normal = { textColor = Color.white },
                richText = false
            };
        }

        private void Update()
        {
            if (Input.GetKeyDown(toggleKey))
            {
                isVisible = !isVisible;
            }
        }

        private void OnGUI()
        {
            if (!isVisible)
            {
                return;
            }

            ResolveRefsIfNeeded();

            Rect panelRect = new Rect(topLeft.x, topLeft.y, size.x, size.y);
            GUI.Box(panelRect, "Escape Debug (F3)");

            sb.Clear();
            sb.AppendLine(GetRoundLine());
            sb.AppendLine(GetSpawnLine());
            sb.AppendLine(GetBoundaryLine());
            sb.AppendLine(GetPlayerLine());
            sb.AppendLine(GetTimerLine());

            Rect contentRect = new Rect(panelRect.x + 10f, panelRect.y + 25f, panelRect.width - 20f, panelRect.height - 30f);
            GUI.Label(contentRect, sb.ToString(), labelStyle);
        }

        private void ResolveRefsIfNeeded()
        {
            if (escapeManager == null) escapeManager = EscapeManager.Instance;
            if (runDirector == null) runDirector = FindFirstObjectByType<RunDirector>();
            if (boundaryManager == null) boundaryManager = FindFirstObjectByType<BoundaryManager>();
            if (soldierController == null) soldierController = FindFirstObjectByType<SoldierController>();
        }

        private string GetRoundLine()
        {
            if (escapeManager == null || escapeManager.GameData == null)
            {
                return "Round: manager not found";
            }

            return $"Round: state={escapeManager.GameData.currentState} ended={escapeManager.HasRoundEnded}";
        }

        private string GetSpawnLine()
        {
            if (runDirector == null)
            {
                return "Spawn: director not found";
            }

            string selected = runDirector.LastSelectedSpawnPoint != null ? runDirector.LastSelectedSpawnPoint.name : "(none)";
            return $"Spawn: selected={selected} candidates={runDirector.LastCandidateCount} filtered={runDirector.LastFilteredCount}";
        }

        private string GetBoundaryLine()
        {
            if (boundaryManager == null)
            {
                return "Boundary: manager not found";
            }

            Vector3 p = boundaryManager.LastTriggerPosition;
            return $"Boundary: crossed={boundaryManager.HasTriggeredWin} last=({p.x:F1}, {p.y:F1}, {p.z:F1})";
        }

        private string GetPlayerLine()
        {
            if (soldierController == null)
            {
                return "Player: soldier not found";
            }

            Vector3 p = soldierController.transform.position;
            return $"Player: pos=({p.x:F1}, {p.y:F1}, {p.z:F1}) inCover={soldierController.IsInCover} posture={soldierController.CurrentPosture}";
        }

        private string GetTimerLine()
        {
            if (escapeManager == null || escapeManager.GameData == null)
            {
                return "Timer: n/a";
            }

            return $"Timer: escape={escapeManager.GameData.escapeTime:F1}s total={escapeManager.GameData.totalGameTime:F1}s";
        }
    }
}

