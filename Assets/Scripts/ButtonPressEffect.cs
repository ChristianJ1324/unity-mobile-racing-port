// Scales UI buttons down slightly while they are pressed

using UnityEngine;
using UnityEngine.EventSystems;

public class ButtonPressEffect : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [Range(0.5f, 1.0f)] public float m_PressedSize = 0.9f;
    public float m_ChangeSpeed = 18.0f;

    private Vector3 m_NormalSize;
    private bool m_IsPressed = false;

    // Save the starting scale set in the Inspector
    private void Awake()
    {
        m_NormalSize = transform.localScale;
    }

    // Smoothly move between the normal and pressed sizes
    private void Update()
    {
        float changeAmount = Mathf.Clamp01(m_ChangeSpeed * Time.unscaledDeltaTime);
        Vector3 newSize = m_IsPressed ? m_NormalSize * m_PressedSize : m_NormalSize;
        transform.localScale = Vector3.Lerp(transform.localScale, newSize, changeAmount);
    }

    // Start the pressed effect
    public void OnPointerDown(PointerEventData _eventData)
    {
        m_IsPressed = true;
    }

    // Return to the normal size
    public void OnPointerUp(PointerEventData _eventData)
    {
        m_IsPressed = false;
    }

    // Reset the scale if the button is disabled
    private void OnDisable()
    {
        transform.localScale = m_NormalSize;
        m_IsPressed = false;
    }
}
