// Tracks touch input for the gas and brake pedals

using UnityEngine;
using UnityEngine.EventSystems;

public class MobileTouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    private bool m_IsPressed = false;
    private int m_PointerId = -1;

    // Input value read by CarControl
    public bool IsPressed
    {
        get { return m_IsPressed; }
    }

    // Save the finger that pressed the pedal
    public void OnPointerDown(PointerEventData _eventData)
    {
        m_IsPressed = true;
        m_PointerId = _eventData.pointerId;
    }

    // Release from the same finger that pressed it
    public void OnPointerUp(PointerEventData _eventData)
    {
        if (_eventData.pointerId == m_PointerId)
        {
            m_IsPressed = false;
            m_PointerId = -1;
        }
    }

    // Reset the pedal when it is disabled
    private void OnDisable()
    {
        m_IsPressed = false;
        m_PointerId = -1;
    }
}
