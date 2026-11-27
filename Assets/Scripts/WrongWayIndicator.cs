using UnityEngine;

// Checks if the car is going the wrong way around the track and shows a warning

public class WrongWayIndicator : MonoBehaviour
{
    [Header("External Components")]
    public RaceManager m_RaceManager;
    public Rigidbody m_PlayerCar;

    [Header("Alert Components")]
    public GameObject m_AlertRoot;
    public CanvasGroup m_AlertCanvasGroup;

    // Fullscreen red flash during wrong way warning
    [Header("Screen Pulse Components")]
    public CanvasGroup m_ScreenPulseCanvasGroup;
    [Range(0.0f, 1.0f)] public float m_ScreenPulseMaximumAlpha = 0.2f;

    [Header("Detection Settings")]
    public float m_MinimumSpeed = 4.0f;
    [Range(-1.0f, 1.0f)] public float m_DirectionDotThreshold = -0.35f;
    [Range(-1.0f, 1.0f)] public float m_RecoveryDotThreshold = 0.1f;
    public float m_DetectionDelay = 0.75f;
    public float m_RecoveryDelay = 0.3f;
    public float m_CheckpointChangeGrace = 0.25f;

    [Header("Pulse Settings")]
    public float m_PulseFrequency = 1.5f;
    [Range(0.0f, 1.0f)] public float m_MinimumPulseAlpha = 0.25f;

    private float m_DetectionTimer = 0.0f;
    private float m_RecoveryTimer = 0.0f;
    private float m_CheckpointGraceTimer = 0.0f;
    private int m_LastCheckpoint = -1;
    private bool m_IsWrongWay = false;

    // Get the canvas group from the alert object
    private void OnValidate()
    {
        if (!m_AlertCanvasGroup && m_AlertRoot)
        {
            m_AlertCanvasGroup = m_AlertRoot.GetComponent<CanvasGroup>();
        }
    }

    // Find race references and reset the warning
    private void Awake()
    {
        ResolveRaceReferences();
        ResetIndicator();
    }

    // Try finding references in scene or UI manager
    private void ResolveRaceReferences()
    {
        GameUIManager gameUI = GetComponent<GameUIManager>();
        if (!gameUI)
        {
            gameUI = GetComponentInParent<GameUIManager>();
        }

        if (!m_RaceManager && gameUI)
        {
            m_RaceManager = gameUI.m_RaceManager;
        }

        if (!m_RaceManager)
        {
            m_RaceManager = FindAnyObjectByType<RaceManager>();
        }

        if (!m_PlayerCar && gameUI)
        {
            m_PlayerCar = gameUI.m_PlayerCar;
        }

        if (!m_PlayerCar && m_RaceManager)
        {
            m_PlayerCar = m_RaceManager.m_PlayerCar;
        }
    }

    // Reset the warning when disabled
    private void OnDisable()
    {
        ResetIndicator();
    }

    // Calculate track direction from previous checkpoint to next
    private bool TryGetTrackDirection(out Vector3 _trackDirection)
    {
        _trackDirection = Vector3.zero;
        if (!m_RaceManager || m_RaceManager.m_Checkpoints == null || m_RaceManager.m_Checkpoints.Length < 2)
        {
            return false;
        }

        int checkpointCount = m_RaceManager.m_Checkpoints.Length;
        int previousCheckpointIndex = (m_RaceManager.CurrentCheckpoint + checkpointCount - 1) % checkpointCount;
        int nextCheckpointIndex = m_RaceManager.CurrentCheckpoint % checkpointCount;
        RaceCheckpoint previousCheckpoint = m_RaceManager.m_Checkpoints[previousCheckpointIndex];
        RaceCheckpoint nextCheckpoint = m_RaceManager.m_Checkpoints[nextCheckpointIndex];

        if (!previousCheckpoint || !nextCheckpoint)
        {
            return false;
        }

        _trackDirection = Vector3.ProjectOnPlane(
            nextCheckpoint.transform.position - previousCheckpoint.transform.position,
            Vector3.up);

        if (_trackDirection.sqrMagnitude <= 0.001f)
        {
            return false;
        }

        _trackDirection.Normalize();
        return true;
    }

    // Toggle wrong way visual
    private void SetWrongWay(bool _wrongWay)
    {
        if (m_IsWrongWay == _wrongWay)
        {
            return;
        }

        m_IsWrongWay = _wrongWay;
        if (m_AlertRoot)
        {
            m_AlertRoot.SetActive(m_IsWrongWay);
        }

        if (m_AlertCanvasGroup)
        {
            m_AlertCanvasGroup.alpha = m_IsWrongWay ? 1.0f : 0.0f;
        }

        if (m_ScreenPulseCanvasGroup && !_wrongWay)
        {
            m_ScreenPulseCanvasGroup.alpha = 0.0f;
        }
    }

    // Reset all timers and hide warning
    private void ResetIndicator()
    {
        m_DetectionTimer = 0.0f;
        m_RecoveryTimer = 0.0f;
        m_CheckpointGraceTimer = 0.0f;
        m_LastCheckpoint = m_RaceManager ? m_RaceManager.CurrentCheckpoint : -1;
        m_IsWrongWay = false;

        if (m_AlertRoot && m_AlertRoot != gameObject)
        {
            m_AlertRoot.SetActive(false);
        }

        if (m_AlertCanvasGroup)
        {
            m_AlertCanvasGroup.alpha = 0.0f;
        }

        if (m_ScreenPulseCanvasGroup)
        {
            m_ScreenPulseCanvasGroup.alpha = 0.0f;
        }
    }

    // Pulse alpha and screen flash when warning is active
    private void UpdatePulse()
    {
        if (!m_IsWrongWay)
        {
            if (m_ScreenPulseCanvasGroup)
            {
                m_ScreenPulseCanvasGroup.alpha = 0.0f;
            }
            return;
        }

        float pulse = (Mathf.Sin(Time.unscaledTime * m_PulseFrequency * Mathf.PI * 2.0f) + 1.0f) * 0.5f;

        if (m_AlertCanvasGroup)
        {
            m_AlertCanvasGroup.alpha = Mathf.Lerp(m_MinimumPulseAlpha, 1.0f, pulse);
        }

        if (m_ScreenPulseCanvasGroup)
        {
            m_ScreenPulseCanvasGroup.alpha = Mathf.Lerp(0.0f, m_ScreenPulseMaximumAlpha, pulse);
        }
    }

    // Check the car direction after a short delay to avoid false warnings
    private void Update()
    {
        // Only check while in race
        if (!m_RaceManager || !m_PlayerCar ||
            m_RaceManager.CurrentState != RaceManager.RaceState.IN_RACE ||
            m_RaceManager.Respawning)
        {
            ResetIndicator();
            return;
        }

        // Add a small grace period after hitting a checkpoint for sharp turns
        int currentCheckpoint = m_RaceManager.CurrentCheckpoint;
        if (currentCheckpoint != m_LastCheckpoint)
        {
            m_LastCheckpoint = currentCheckpoint;
            m_DetectionTimer = 0.0f;
            m_RecoveryTimer = 0.0f;
            m_CheckpointGraceTimer = m_CheckpointChangeGrace;
        }

        if (m_CheckpointGraceTimer > 0.0f)
        {
            m_CheckpointGraceTimer -= Time.deltaTime;
            UpdatePulse();
            return;
        }

        Vector3 horizontalVelocity = Vector3.ProjectOnPlane(m_PlayerCar.linearVelocity, Vector3.up);
        bool movingWrongWay = false;
        bool movingCorrectWay = false;

        if (horizontalVelocity.magnitude >= m_MinimumSpeed && TryGetTrackDirection(out Vector3 trackDirection))
        {
            float directionDot = Vector3.Dot(horizontalVelocity.normalized, trackDirection);
            movingWrongWay = directionDot <= m_DirectionDotThreshold;
            movingCorrectWay = directionDot >= m_RecoveryDotThreshold;
        }

        if (movingWrongWay)
        {
            m_RecoveryTimer = 0.0f;
            if (!m_IsWrongWay)
            {
                m_DetectionTimer += Time.deltaTime;
                if (m_DetectionTimer >= m_DetectionDelay)
                {
                    SetWrongWay(true);
                }
            }
        }
        else if (movingCorrectWay)
        {
            m_DetectionTimer = 0.0f;
            if (m_IsWrongWay)
            {
                m_RecoveryTimer += Time.deltaTime;
                if (m_RecoveryTimer >= m_RecoveryDelay)
                {
                    SetWrongWay(false);
                }
            }
        }
        else
        {
            m_DetectionTimer = 0.0f;
            m_RecoveryTimer = 0.0f;
        }

        UpdatePulse();
    }
}
