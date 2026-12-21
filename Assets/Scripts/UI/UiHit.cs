using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PCExpert
{
    /// <summary>Screen-space UI hit test that works for both mouse and touch pointers.</summary>
    public static class UiHit
    {
        public static GraphicRaycaster Raycaster;
        private static readonly List<RaycastResult> Results = new List<RaycastResult>();

        public static bool IsOverUI(Vector2 screenPos)
        {
            if (Raycaster == null) return false;
            var ped = new PointerEventData(EventSystem.current) { position = screenPos };
            Results.Clear();
            Raycaster.Raycast(ped, Results);
            return Results.Count > 0;
        }
    }
}
