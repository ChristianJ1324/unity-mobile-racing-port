// Handles the three mobile steering modes and touch controls

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.UI;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

public class MobileInputManager : MonoBehaviour
{
    // Mobile steering modes
    public enum SteeringMode
    {
        AnalogStick = 0,
        RelativeTouch = 1,
        RotationalTilt = 2
    }

    public static MobileInputManager Instance { get; private set; }

    [Header("Current Mode")]
    public SteeringMode m_SteeringMode = SteeringMode.AnalogStick;

    [Header("Analog Stick Components")]
    public RectTransform m_JoystickBackground;
    public RectTransform m_JoystickHandle;
    public float m_JoystickRadius = 120.0f;

    [Header("Relative Touch Components")]
    public RectTransform m_RelativeTouchZone;
    public RectTransform m_RelativeTouchOriginMarker;
    public RectTransform m_RelativeTouchCurrentMarker;
    public float m_RelativeMaxDistance = 120.0f;

    [Header("Shared Steering Feel")]
    [Range(0.1f, 1.0f)] public float m_SteeringSensitivity = 0.7f;
    [Range(1.0f, 3.0f)] public float m_SteeringResponseCurve = 1.35f;

    [Header("Rotational Tilt Settings")]
    public float m_TiltSensitivity = 1.5f;
    public float m_TiltDeadzone = 0.04f;
    public GameObject m_TiltRecenterButton;

    [Header("Touch Pedals")]
    public MobileTouchButton m_GasButton;
    public MobileTouchButton m_BrakeButton;

    [Header("Visual Roots")]
    public GameObject m_JoystickRoot;
    public GameObject m_RelativeTouchRoot;

    [Header("Mobile Control Layout")]
    public RectTransform m_SpeedometerPanel;
    public RectTransform m_PedalsRoot;
    public RectTransform m_RespawnButton;
    public RectTransform m_PauseButton;

    // Input values used by CarControl
    private float m_SteerInput = 0.0f;
    private float m_ThrottleInput = 0.0f;

    // Fixed joystick state
    private bool m_IsJoystickActive = false;
    private int m_JoystickPointerId = -1;

    // Relative touch state
    private bool m_IsRelativeTouchActive = false;
    private int m_RelativePointerId = -1;
    private Vector2 m_RelativeOriginLocal = Vector2.zero;

    // Tilt calibration
    private float m_TiltCalibrationOffset = 0.0f;
    private bool m_EnabledEnhancedTouch = false;
    private readonly List<RaycastResult> m_UIRaycastResults = new List<RaycastResult>();
    private bool m_LastLayoutWasPortrait = false;

    // Values used by the car
    public float SteerInput
    {
        get { return m_SteerInput; }
    }

    public float ThrottleInput
    {
        get { return m_ThrottleInput; }
    }

    public SteeringMode CurrentMode
    {
        get { return m_SteeringMode; }
    }

    // Load the saved mobile settings
    private void Awake()
    {
        Instance = this;

        // Target 60 fps on mobile
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;

#if UNITY_ANDROID && !UNITY_EDITOR
        // Limit very high Android resolutions for performance
        if (Screen.height > 1080)
        {
            int targetWidth = Mathf.RoundToInt(Screen.width * (1080.0f / Screen.height));
            Screen.SetResolution(targetWidth, 1080, true);
        }
#endif

        // Load the saved steering mode
        int savedMode = PlayerPrefs.GetInt("MobileSteeringMode", 0);
        m_SteeringMode = (SteeringMode)Mathf.Clamp(savedMode, 0, 2);

        // Load the saved tilt position
        m_TiltCalibrationOffset = PlayerPrefs.GetFloat("MobileTiltCalibrationOffset", 0.0f);
    }

    // Enhanced Touch tracks the steering and pedal fingers separately
    private void OnEnable()
    {
        if (!EnhancedTouchSupport.enabled)
        {
            EnhancedTouchSupport.Enable();
            m_EnabledEnhancedTouch = true;
        }

        // Enable the accelerometer for tilt steering
        if (Accelerometer.current != null && !Accelerometer.current.enabled)
        {
            InputSystem.EnableDevice(Accelerometer.current);
        }
    }

    // Disable Enhanced Touch if it was enabled here
    private void OnDisable()
    {
        if (m_EnabledEnhancedTouch)
        {
            EnhancedTouchSupport.Disable();
            m_EnabledEnhancedTouch = false;
        }
    }

    // Apply the saved control layout
    private void Start()
    {
        ApplyControlSideLayout();
        UpdateUIForCurrentMode();
    }

    // Swap and save the control sides
    public void ToggleControlSides()
    {
        bool controlsSwapped = PlayerPrefs.GetInt("MobileControlsSwapped", 0) == 0;
        PlayerPrefs.SetInt("MobileControlsSwapped", controlsSwapped ? 1 : 0);
        PlayerPrefs.Save();
        ApplyControlSideLayout();
    }

    // Position controls for the selected side and orientation
    private void ApplyControlSideLayout()
    {
        bool controlsSwapped = PlayerPrefs.GetInt("MobileControlsSwapped", 0) == 1;
        bool isPortrait = Screen.height > Screen.width;

        // Keep the stick pivot centred with its touch area
        float analogBottomInset = isPortrait ? 199.0f : 194.0f;
        SetBottomCorner(m_JoystickBackground, controlsSwapped, new Vector2(140.0f, analogBottomInset), true);
        float speedometerBottomInset = isPortrait ? 66.0f : 42.0f;
        float pedalsBottomInset = isPortrait ? 304.0f : 280.0f;
        SetBottomCorner(m_SpeedometerPanel, !controlsSwapped, new Vector2(18.0f, speedometerBottomInset));
        SetBottomCorner(m_PedalsRoot, !controlsSwapped, new Vector2(0.0f, pedalsBottomInset));

        SetTopCorner(m_RespawnButton, controlsSwapped, new Vector2(28.0f, 198.0f));
        SetTopCorner(m_PauseButton, controlsSwapped, new Vector2(28.0f, 292.0f));

        RectTransform tiltButton = m_TiltRecenterButton ? m_TiltRecenterButton.GetComponent<RectTransform>() : null;
        SetTopCorner(tiltButton, controlsSwapped, new Vector2(28.0f, 386.0f));

        m_LastLayoutWasPortrait = isPortrait;
    }

    // Position a control in either bottom corner
    private void SetBottomCorner(RectTransform _target, bool _useRightSide, Vector2 _inset, bool _useCenteredPivot = false)
    {
        if (!_target)
        {
            return;
        }

        float horizontalAnchor = _useRightSide ? 1.0f : 0.0f;
        _target.anchorMin = new Vector2(horizontalAnchor, 0.0f);
        _target.anchorMax = new Vector2(horizontalAnchor, 0.0f);
        _target.pivot = new Vector2(_useCenteredPivot ? 0.5f : horizontalAnchor, _target.pivot.y);
        _target.anchoredPosition = new Vector2(_useRightSide ? -_inset.x : _inset.x, _inset.y);
    }

    // Position a control in either top corner
    private void SetTopCorner(RectTransform _target, bool _useRightSide, Vector2 _inset)
    {
        if (!_target)
        {
            return;
        }

        float horizontalAnchor = _useRightSide ? 1.0f : 0.0f;
        _target.anchorMin = new Vector2(horizontalAnchor, 1.0f);
        _target.anchorMax = new Vector2(horizontalAnchor, 1.0f);
        _target.pivot = new Vector2(horizontalAnchor, 1.0f);
        _target.anchoredPosition = new Vector2(_useRightSide ? -_inset.x : _inset.x, -_inset.y);
    }

    // Save the steering mode and clear the old input
    private void SetSteeringMode(SteeringMode _newMode)
    {
        m_SteeringMode = _newMode;
        PlayerPrefs.SetInt("MobileSteeringMode", (int)m_SteeringMode);
        PlayerPrefs.Save();

        ResetInputStates();
        UpdateUIForCurrentMode();
    }

    // Cycle through the three steering modes
    public void CycleSteeringMode()
    {
        int nextMode = ((int)m_SteeringMode + 1) % 3;
        SetSteeringMode((SteeringMode)nextMode);
    }

    // Use the current phone angle as the new centre
    public void RecenterTilt()
    {
        m_TiltCalibrationOffset = GetRawTilt();
        PlayerPrefs.SetFloat("MobileTiltCalibrationOffset", m_TiltCalibrationOffset);
        PlayerPrefs.Save();
    }

    // Show the controls needed by the selected mode
    private void UpdateUIForCurrentMode()
    {
        if (m_JoystickRoot)
        {
            m_JoystickRoot.SetActive(m_SteeringMode == SteeringMode.AnalogStick);
        }

        if (m_RelativeTouchRoot)
        {
            m_RelativeTouchRoot.SetActive(m_SteeringMode == SteeringMode.RelativeTouch);
        }

        if (m_TiltRecenterButton)
        {
            m_TiltRecenterButton.SetActive(m_SteeringMode == SteeringMode.RotationalTilt);
        }

        if (m_RelativeTouchOriginMarker)
        {
            m_RelativeTouchOriginMarker.gameObject.SetActive(false);
        }

        if (m_RelativeTouchCurrentMarker)
        {
            m_RelativeTouchCurrentMarker.gameObject.SetActive(false);
        }

        ResetJoystickVisual();
    }

    // Clear steering when changing modes
    private void ResetInputStates()
    {
        m_SteerInput = 0.0f;
        m_IsJoystickActive = false;
        m_JoystickPointerId = -1;
        m_IsRelativeTouchActive = false;
        m_RelativePointerId = -1;
        ResetJoystickVisual();
    }

    // Return the analog handle to the centre
    private void ResetJoystickVisual()
    {
        if (m_JoystickHandle)
        {
            m_JoystickHandle.anchoredPosition = Vector2.zero;
        }
    }

    // Update the layout and read the current input mode
    private void Update()
    {
        // Refresh controls after rotating the phone
        if ((Screen.height > Screen.width) != m_LastLayoutWasPortrait)
        {
            ApplyControlSideLayout();
        }

        UpdateThrottleFromPedals();

        switch (m_SteeringMode)
        {
            case SteeringMode.AnalogStick:
                UpdateAnalogStick();
                break;

            case SteeringMode.RelativeTouch:
                UpdateRelativeTouch();
                break;

            case SteeringMode.RotationalTilt:
                UpdateRotationalTilt();
                break;
        }
    }

    // Convert the gas and brake buttons into one throttle value
    private void UpdateThrottleFromPedals()
    {
        float gas = (m_GasButton && m_GasButton.IsPressed) ? 1.0f : 0.0f;
        float brake = (m_BrakeButton && m_BrakeButton.IsPressed) ? 1.0f : 0.0f;

        m_ThrottleInput = gas - brake;
    }

    // Read touch on mobile and mouse input in the editor
    private void UpdateAnalogStick()
    {
        if (!m_JoystickBackground)
        {
            return;
        }

        if (Touch.activeTouches.Count > 0)
        {
            HandleJoystickTouches();
        }
        else
        {
            HandleJoystickMouse();
        }
    }

    // Follow one finger that begins inside the analog circle
    private void HandleJoystickTouches()
    {
        if (!m_IsJoystickActive)
        {
            for (int i = 0; i < Touch.activeTouches.Count; i++)
            {
                Touch touch = Touch.activeTouches[i];
                if (touch.phase == UnityEngine.InputSystem.TouchPhase.Began)
                {
                    if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                        m_JoystickBackground, touch.screenPosition, null, out Vector2 localPoint))
                    {
                        // Ignore touches that begin outside the circle
                        if (localPoint.magnitude <= m_JoystickRadius)
                        {
                            m_IsJoystickActive = true;
                            m_JoystickPointerId = touch.finger.index;
                            ProcessJoystickLocal(localPoint);
                            break;
                        }
                    }
                }
            }
        }
        else
        {
            bool foundFinger = false;
            for (int i = 0; i < Touch.activeTouches.Count; i++)
            {
                Touch touch = Touch.activeTouches[i];
                if (touch.finger.index == m_JoystickPointerId)
                {
                    foundFinger = true;
                    if (touch.phase == UnityEngine.InputSystem.TouchPhase.Moved ||
                        touch.phase == UnityEngine.InputSystem.TouchPhase.Stationary)
                    {
                        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                            m_JoystickBackground, touch.screenPosition, null, out Vector2 localPoint))
                        {
                            ProcessJoystickLocal(localPoint);
                        }
                    }
                    else if (touch.phase == UnityEngine.InputSystem.TouchPhase.Ended ||
                        touch.phase == UnityEngine.InputSystem.TouchPhase.Canceled)
                    {
                        m_IsJoystickActive = false;
                        m_JoystickPointerId = -1;
                        m_SteerInput = 0.0f;
                        ResetJoystickVisual();
                    }
                    break;
                }
            }

            if (!foundFinger)
            {
                m_IsJoystickActive = false;
                m_JoystickPointerId = -1;
                m_SteerInput = 0.0f;
                ResetJoystickVisual();
            }
        }
    }

    // Test the analog stick with the mouse in the editor
    private void HandleJoystickMouse()
    {
        if (Mouse.current == null)
        {
            return;
        }

        Vector2 mousePosition = Mouse.current.position.ReadValue();

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(m_JoystickBackground, mousePosition, null, out Vector2 localPoint))
            {
                if (localPoint.magnitude <= m_JoystickRadius)
                {
                    m_IsJoystickActive = true;
                    ProcessJoystickLocal(localPoint);
                }
            }
        }
        else if (Mouse.current.leftButton.isPressed && m_IsJoystickActive)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(m_JoystickBackground, mousePosition, null, out Vector2 localPoint))
            {
                ProcessJoystickLocal(localPoint);
            }
        }
        else if (Mouse.current.leftButton.wasReleasedThisFrame && m_IsJoystickActive)
        {
            m_IsJoystickActive = false;
            m_SteerInput = 0.0f;
            ResetJoystickVisual();
        }
    }

    // Clamp the handle and calculate steering from its position
    private void ProcessJoystickLocal(Vector2 _localPoint)
    {
        Vector2 clampedOffset = Vector2.ClampMagnitude(_localPoint, m_JoystickRadius);

        if (m_JoystickHandle)
        {
            m_JoystickHandle.anchoredPosition = clampedOffset;
        }

        float rawSteering = clampedOffset.x / Mathf.Max(1.0f, m_JoystickRadius);
        m_SteerInput = ApplySteeringResponse(rawSteering);
    }

    // Read relative touch on mobile or mouse input in the editor
    private void UpdateRelativeTouch()
    {
        if (Touch.activeTouches.Count > 0)
        {
            HandleRelativeTouches();
        }
        else
        {
            HandleRelativeMouse();
        }
    }

    // Steer from the distance moved away from the first touch
    private void HandleRelativeTouches()
    {
        if (!m_RelativeTouchZone)
        {
            return;
        }

        if (!m_IsRelativeTouchActive)
        {
            for (int i = 0; i < Touch.activeTouches.Count; i++)
            {
                Touch touch = Touch.activeTouches[i];
                if (touch.phase == UnityEngine.InputSystem.TouchPhase.Began)
                {
                    // Ignore touches that start over another control
                    if (IsTouchOverControl(touch.screenPosition))
                    {
                        continue;
                    }

                    if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                        m_RelativeTouchZone, touch.screenPosition, null, out Vector2 localPoint) &&
                        m_RelativeTouchZone.rect.Contains(localPoint))
                    {
                        m_IsRelativeTouchActive = true;
                        m_RelativePointerId = touch.finger.index;
                        m_RelativeOriginLocal = localPoint;
                        UpdateRelativeMarkers(m_RelativeTouchZone, localPoint, localPoint);
                        m_SteerInput = 0.0f;
                        break;
                    }
                }
            }
        }
        else
        {
            bool foundFinger = false;
            for (int i = 0; i < Touch.activeTouches.Count; i++)
            {
                Touch touch = Touch.activeTouches[i];
                if (touch.finger.index == m_RelativePointerId)
                {
                    foundFinger = true;
                    if (touch.phase == UnityEngine.InputSystem.TouchPhase.Moved ||
                        touch.phase == UnityEngine.InputSystem.TouchPhase.Stationary)
                    {
                        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                            m_RelativeTouchZone, touch.screenPosition, null, out Vector2 localPoint))
                        {
                            ProcessRelativeLocal(m_RelativeTouchZone, localPoint);
                        }
                    }
                    else if (touch.phase == UnityEngine.InputSystem.TouchPhase.Ended ||
                        touch.phase == UnityEngine.InputSystem.TouchPhase.Canceled)
                    {
                        EndRelativeTouch();
                    }
                    break;
                }
            }

            if (!foundFinger)
            {
                EndRelativeTouch();
            }
        }
    }

    // Test relative touch with the mouse in the editor
    private void HandleRelativeMouse()
    {
        if (Mouse.current == null || !m_RelativeTouchZone)
        {
            return;
        }

        Vector2 mousePosition = Mouse.current.position.ReadValue();

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                m_RelativeTouchZone, mousePosition, null, out Vector2 localPoint) &&
                m_RelativeTouchZone.rect.Contains(localPoint))
            {
                m_IsRelativeTouchActive = true;
                m_RelativeOriginLocal = localPoint;
                UpdateRelativeMarkers(m_RelativeTouchZone, localPoint, localPoint);
                m_SteerInput = 0.0f;
            }
        }
        else if (Mouse.current.leftButton.isPressed && m_IsRelativeTouchActive)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                m_RelativeTouchZone, mousePosition, null, out Vector2 localPoint))
            {
                ProcessRelativeLocal(m_RelativeTouchZone, localPoint);
            }
        }
        else if (Mouse.current.leftButton.wasReleasedThisFrame && m_IsRelativeTouchActive)
        {
            EndRelativeTouch();
        }
    }

    // Calculate steering from the floating stick position
    private void ProcessRelativeLocal(RectTransform _zone, Vector2 _currentLocal)
    {
        // Keep the handle inside the outer circle
        Vector2 offset = Vector2.ClampMagnitude(_currentLocal - m_RelativeOriginLocal, m_RelativeMaxDistance);
        float rawSteering = offset.x / Mathf.Max(1.0f, m_RelativeMaxDistance);
        m_SteerInput = ApplySteeringResponse(rawSteering);
        UpdateRelativeMarkers(_zone, m_RelativeOriginLocal, m_RelativeOriginLocal + offset);
    }

    // Stop one touch from steering and pressing a button together
    private bool IsTouchOverControl(Vector2 _screenPosition)
    {
        if (EventSystem.current == null)
        {
            return false;
        }

        PointerEventData pointerData = new PointerEventData(EventSystem.current);
        pointerData.position = _screenPosition;
        m_UIRaycastResults.Clear();
        EventSystem.current.RaycastAll(pointerData, m_UIRaycastResults);

        for (int i = 0; i < m_UIRaycastResults.Count; i++)
        {
            Transform hitTransform = m_UIRaycastResults[i].gameObject.transform;

            if (m_RelativeTouchRoot && hitTransform.IsChildOf(m_RelativeTouchRoot.transform))
            {
                continue;
            }

            if (hitTransform.GetComponentInParent<Selectable>() || hitTransform.GetComponentInParent<MobileTouchButton>())
            {
                return true;
            }
        }

        return false;
    }

    // Place the relative touch circles under the finger
    private void UpdateRelativeMarkers(RectTransform _zone, Vector2 _originLocal, Vector2 _currentLocal)
    {
        if (m_RelativeTouchOriginMarker)
        {
            m_RelativeTouchOriginMarker.gameObject.SetActive(true);
            m_RelativeTouchOriginMarker.anchoredPosition = _originLocal;
        }

        if (m_RelativeTouchCurrentMarker)
        {
            m_RelativeTouchCurrentMarker.gameObject.SetActive(true);
            m_RelativeTouchCurrentMarker.anchoredPosition = _currentLocal;
        }
    }

    // Clear and hide the relative touch controls
    private void EndRelativeTouch()
    {
        m_IsRelativeTouchActive = false;
        m_RelativePointerId = -1;
        m_SteerInput = 0.0f;

        if (m_RelativeTouchOriginMarker)
        {
            m_RelativeTouchOriginMarker.gameObject.SetActive(false);
        }

        if (m_RelativeTouchCurrentMarker)
        {
            m_RelativeTouchCurrentMarker.gameObject.SetActive(false);
        }
    }

    // Calculate tilt from the saved centre angle
    private void UpdateRotationalTilt()
    {
        float rawTilt = GetRawTilt();

        // Use keyboard input to test tilt in the editor
#if UNITY_EDITOR
        if (Mathf.Approximately(rawTilt, 0.0f))
        {
            float keyboardTilt = 0.0f;

            if (Keyboard.current != null)
            {
                if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
                {
                    keyboardTilt -= 1.0f;
                }

                if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
                {
                    keyboardTilt += 1.0f;
                }
            }

            rawTilt = keyboardTilt * 0.4f;
        }
#endif

        float calibratedTilt = rawTilt - m_TiltCalibrationOffset;

        // Ignore small device movements
        if (Mathf.Abs(calibratedTilt) < m_TiltDeadzone)
        {
            m_SteerInput = 0.0f;
        }
        else
        {
            float effectiveTilt = calibratedTilt - Mathf.Sign(calibratedTilt) * m_TiltDeadzone;
            m_SteerInput = ApplySteeringResponse(effectiveTilt * m_TiltSensitivity);
        }
    }

    // Soften small steering movements with a response curve
    private float ApplySteeringResponse(float _rawSteering)
    {
        float normalizedSteering = Mathf.Clamp(_rawSteering, -1.0f, 1.0f);
        float curvedSteering = Mathf.Pow(Mathf.Abs(normalizedSteering), m_SteeringResponseCurve);
        return Mathf.Sign(normalizedSteering) * curvedSteering * m_SteeringSensitivity;
    }

    // Read sideways acceleration based on the phone orientation
    private float GetRawTilt()
    {
        Vector3 accel = Accelerometer.current != null
            ? Accelerometer.current.acceleration.ReadValue()
            : Vector3.zero;

        // Reverse the value for landscape right
        if (Screen.orientation == ScreenOrientation.LandscapeRight)
        {
            return -accel.x;
        }

        return accel.x;
    }
}
