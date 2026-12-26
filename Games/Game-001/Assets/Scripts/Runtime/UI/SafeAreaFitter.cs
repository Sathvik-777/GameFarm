using UnityEngine;

namespace ProjectGF.PrismRicochet
{
    /// <summary>
    /// Adapts a full-screen UI container RectTransform to Android/iOS portrait cutouts & notches
    /// using Screen.safeArea (AGENTS.md Portrait Safe Area Rule).
    /// Only recalculates when Screen.safeArea or resolution changes (zero per-frame allocations).
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform _rectTransform;
        private Rect _lastSafeArea;
        private Vector2Int _lastScreenSize;

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            RefreshIfChanged();
        }

        private void Update()
        {
            RefreshIfChanged();
        }

        private void RefreshIfChanged()
        {
            Rect safe = Screen.safeArea;
            Vector2Int size = new Vector2Int(Screen.width, Screen.height);
            if (safe == _lastSafeArea && size == _lastScreenSize) return;

            _lastSafeArea = safe;
            _lastScreenSize = size;

            if (size.x <= 0 || size.y <= 0) return;

            Vector2 anchorMin = safe.position;
            Vector2 anchorMax = safe.position + safe.size;
            anchorMin.x /= size.x;
            anchorMin.y /= size.y;
            anchorMax.x /= size.x;
            anchorMax.y /= size.y;

            _rectTransform.anchorMin = anchorMin;
            _rectTransform.anchorMax = anchorMax;
            _rectTransform.offsetMin = Vector2.zero;
            _rectTransform.offsetMax = Vector2.zero;
        }
    }
}
