// Helper to fit UI into screen safe area

using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class SafeAreaFitter : MonoBehaviour
{
    [Header("Additional Device Edge Padding")]
    [Min(0.0f)] public float m_PortraitEdgePaddingPixels = 16.0f;
    [Min(0.0f)] public float m_LandscapeEdgePaddingPixels = 16.0f;

    private RectTransform m_RectTransform;
    private CanvasScaler m_CanvasScaler;
    private Rect m_LastSafeArea;
    private Vector2Int m_LastScreenSize;

    // Get the UI components and apply the safe area
    private void OnEnable()
    {
        m_RectTransform = GetComponent<RectTransform>();
        m_CanvasScaler = GetComponentInParent<CanvasScaler>();
        ApplySafeArea();
    }

    // Update after the safe area or screen size changes
    private void Update()
    {
        Vector2Int screenSize = new Vector2Int(Screen.width, Screen.height);
        if (Screen.safeArea != m_LastSafeArea || screenSize != m_LastScreenSize)
        {
            ApplySafeArea();
        }
    }

    // Convert Screen.safeArea to anchor coordinates
    private void ApplySafeArea()
    {
        if (!m_RectTransform || Screen.width <= 0 || Screen.height <= 0)
        {
            return;
        }

        Rect reportedSafeArea = Screen.safeArea;
        Rect safeArea = reportedSafeArea;
        bool isPortrait = Screen.height > Screen.width;

        // Add some extra space around rounded screen edges
        float requestedPadding = isPortrait ? m_PortraitEdgePaddingPixels : m_LandscapeEdgePaddingPixels;
        float horizontalPadding = Mathf.Min(requestedPadding, safeArea.width * 0.1f);
        float verticalPadding = Mathf.Min(requestedPadding, safeArea.height * 0.1f);
        safeArea.xMin += horizontalPadding;
        safeArea.xMax -= horizontalPadding;
        safeArea.yMin += verticalPadding;
        safeArea.yMax -= verticalPadding;

        // Use a larger UI scale in portrait for readability
        if (m_CanvasScaler && m_CanvasScaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize)
        {
            m_CanvasScaler.matchWidthOrHeight = isPortrait ? 0.30f : 1.0f;
        }

        Vector2 anchorMin = safeArea.position;
        Vector2 anchorMax = safeArea.position + safeArea.size;
        anchorMin.x /= Screen.width;
        anchorMin.y /= Screen.height;
        anchorMax.x /= Screen.width;
        anchorMax.y /= Screen.height;

        m_RectTransform.anchorMin = anchorMin;
        m_RectTransform.anchorMax = anchorMax;
        m_RectTransform.offsetMin = Vector2.zero;
        m_RectTransform.offsetMax = Vector2.zero;

        m_LastSafeArea = reportedSafeArea;
        m_LastScreenSize = new Vector2Int(Screen.width, Screen.height);
    }
}
