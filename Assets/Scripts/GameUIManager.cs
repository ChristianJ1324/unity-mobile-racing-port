// Keeps the race HUD in sync and handles popups, feedback and the pause menu.

using UnityEngine;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameUIManager : MonoBehaviour
{
    private const float UNITS_PER_SECOND_TO_KILOMETRES_PER_HOUR = 3.6f;

    [Header("External Components")]
    public RaceManager m_RaceManager;
    public Rigidbody m_PlayerCar;

    [Header("Internal Components")]
    public TextMeshProUGUI m_TextDisplay;

    // Mobile pause settings
    [Header("Mobile Settings Components")]
    public TextMeshProUGUI m_PauseSteeringModeText;
    public TextMeshProUGUI m_PauseControlSideText;

    [Header("Popup Settings")]
    public float m_PopupLifeLength = 0.9f;

    // Custom HUD displays
    [Header("Custom HUD Components")]
    public TextMeshProUGUI m_LapTimeDisplay;
    public TextMeshProUGUI m_BestLapTimeDisplay;
    public TextMeshProUGUI m_LapDisplay;
    public TextMeshProUGUI m_CheckpointDisplay;
    public TextMeshProUGUI m_SpeedDisplay;

    // Track progress bar
    [Header("Track Progress Components")]
    public RectTransform m_TrackProgressFill;
    public RectTransform m_TrackProgressCarIndicator;

    // Speedometer
    [Header("Speedometer Settings")]
    public RectTransform m_SpeedometerNeedle;
    public float m_SpeedometerMinimumAngle = 130.0f;
    public float m_SpeedometerMaximumAngle = -130.0f;
    public float m_SpeedometerMaximumSpeed = 180.0f;

    // Race event banner and start lights
    [Header("Race Event Components")]
    public GameObject m_RaceEventRoot;
    public TextMeshProUGUI m_RaceEventText;
    public GameObject m_RaceEventDivider;
    public Image[] m_StartLights;
    public Sprite m_StartLightOffSprite;
    public Sprite m_StartLightRedSprite;
    public Sprite m_StartLightGreenSprite;
    public Color m_StartLightOffColour = new Color(0.15f, 0.08f, 0.04f, 0.65f);
    public Color m_StartLightOnColour = new Color(1.0f, 0.2f, 0.03f, 1.0f);

    // Checkpoint pulse effect and sound
    [Header("Checkpoint Feedback Components")]
    public RectTransform m_CheckpointPulseTarget;
    public CanvasGroup m_CheckpointScreenPulse;
    public AudioSource m_CheckpointAudio;
    public AudioClip m_CheckpointClip;
    public float m_CheckpointFeedbackDuration = 0.35f;
    [Range(0.0f, 0.5f)] public float m_CheckpointTextPulseScale = 0.12f;
    [Range(0.0f, 1.0f)] public float m_CheckpointScreenPulseMaximumAlpha = 0.18f;

    // Pause menu
    [Header("Pause Menu Components")]
    public GameObject m_PauseMenuRoot;

    // UI sound effects
    [Header("UI Button Audio Components")]
    public AudioClip m_HoverSound;
    public AudioClip m_ClickSound;

    private bool m_IsPaused = false;
    private float m_TimeScaleBeforePause = 1.0f;
    private CursorLockMode m_CursorLockModeBeforePause = CursorLockMode.None;
    private bool m_CursorVisibleBeforePause = true;
    private bool m_AudioListenerPausedBeforePause = false;

    public bool IsPaused
    {
        get { return m_IsPaused; }
    }

    private float m_RaceEventTimer = 0.0f;
    private float m_CheckpointFeedbackTimer = 0.0f;
    private int m_CheckpointFeedbackValue = 0;
    private int m_CheckpointFeedbackTotal = 0;
    private int m_LastActiveLightCount = 0;
    private bool m_HasPlayedGreenLightSound = false;
    private Vector3 m_CheckpointPulseTargetBaseScale = Vector3.one;

    /// <summary>
    /// Simple function to handle making text popups that clear after a short space of time
    /// Now uses the custom race event panel and start lights
    /// </summary>
    /// <param name="_popupText">The text to display</param>
    public void SpawnTextPopup(string _popupText)
    {
        SpawnTextPopup(_popupText, m_PopupLifeLength);
    }

    // Overload to allow custom popup duration
    public void SpawnTextPopup(string _popupText, float _popupLifeLength)
    {
        if (m_RaceEventRoot && m_RaceEventText)
        {
            string displayText = _popupText.ToUpperInvariant();
            m_RaceEventText.text = displayText;
            m_RaceEventTimer = Mathf.Max(0.0f, _popupLifeLength);
            m_RaceEventRoot.SetActive(true);

            int startLightCount = m_StartLights == null ? 0 : m_StartLights.Length;
            bool showStartLights = displayText == "GO";
            if (showStartLights && !m_HasPlayedGreenLightSound)
            {
                m_HasPlayedGreenLightSound = true;
                PlayStartLightSound(true);
            }

            bool isMultiLine = displayText.Contains("\n");
            SetStartLights(showStartLights ? startLightCount : 0, showStartLights, true, isMultiLine);
        }
    }

    // Trigger checkpoint audio, flash and text scale bump
    public void ShowCheckpointFeedback(int _checkpoint, int _checkpointTotal)
    {
        if (m_CheckpointAudio)
        {
            m_CheckpointAudio.pitch = 1.0f;
            if (m_CheckpointClip)
            {
                m_CheckpointAudio.PlayOneShot(m_CheckpointClip);
            }
            else
            {
                m_CheckpointAudio.Play();
            }
        }

        if (m_CheckpointFeedbackDuration <= 0.0f)
        {
            ResetCheckpointFeedback();
            return;
        }

        m_CheckpointFeedbackTotal = Mathf.Max(0, _checkpointTotal);
        m_CheckpointFeedbackValue = Mathf.Clamp(_checkpoint, 0, m_CheckpointFeedbackTotal);
        m_CheckpointFeedbackTimer = m_CheckpointFeedbackDuration;
        ApplyCheckpointFeedback(1.0f);
    }

    /// <summary>
    /// Editor-only function that is called when something changes, the scene starts, and 
    /// some other convenient locations/times
    /// Now links the TextMeshPro display used by the custom HUD
    /// </summary>
    private void OnValidate()
    {
        // Auto-attach text display from child
        // The custom HUD uses the renamed TextMeshPro display
        if (!m_TextDisplay)
        {
            Transform legacyTextDisplay = transform.Find("TextPrintout");
            if (legacyTextDisplay)
            {
                m_TextDisplay = legacyTextDisplay.GetComponent<TextMeshProUGUI>();
            }
        }
    }

    // Reset HUD effects and set up button audio
    private void Awake()
    {
        // Target 60 fps on mobile
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;

        if (m_RaceEventRoot)
        {
            m_RaceEventRoot.SetActive(false);
        }
        SetStartLights(0, false, false);

        if (m_PauseMenuRoot)
        {
            m_PauseMenuRoot.SetActive(false);
        }

        SetTrackProgress(0.0f);
        m_CheckpointPulseTargetBaseScale = m_CheckpointPulseTarget
            ? m_CheckpointPulseTarget.localScale
            : Vector3.one;
        ResetCheckpointFeedback();
        SetupButtonAudio();
        ClearSelectedButton();
    }

    // Play hover sound on button highlight
    private void PlayHoverSound()
    {
        if (m_CheckpointAudio && m_HoverSound)
        {
            m_CheckpointAudio.pitch = 1.0f;
            m_CheckpointAudio.PlayOneShot(m_HoverSound);
        }
    }

    // Play click sound on button press
    private void PlayClickSound()
    {
        if (m_CheckpointAudio && m_ClickSound)
        {
            m_CheckpointAudio.pitch = 1.0f;
            m_CheckpointAudio.PlayOneShot(m_ClickSound);
        }
    }

    // Play start light ding (pitched down for red lights, standard pitch for green)
    private void PlayStartLightSound(bool _isGreen)
    {
        if (!m_CheckpointAudio)
        {
            return;
        }

        AudioClip clipToPlay = m_CheckpointClip;
        if (!clipToPlay)
        {
            return;
        }

        m_CheckpointAudio.pitch = _isGreen ? 1.0f : 0.75f;
        m_CheckpointAudio.PlayOneShot(clipToPlay);
    }

    // Hook hover and click sounds to buttons
    private void SetupButtonAudio()
    {
        Button[] buttons = GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            Button btn = buttons[i];
            if (!btn)
            {
                continue;
            }

            btn.onClick.AddListener(PlayClickSound);

            EventTrigger trigger = btn.gameObject.GetComponent<EventTrigger>();
            if (!trigger)
            {
                trigger = btn.gameObject.AddComponent<EventTrigger>();
            }

            EventTrigger.Entry hoverEntry = new EventTrigger.Entry();
            hoverEntry.eventID = EventTriggerType.PointerEnter;
            hoverEntry.callback.AddListener(delegate { PlayHoverSound(); });
            trigger.triggers.Add(hoverEntry);

        }
    }

    // Toggle pause
    public void TogglePauseMenu()
    {
        SetPaused(!m_IsPaused);
    }

    // Resume button click
    public void OnResumeGame()
    {
        SetPaused(false);
    }

    // Restart the current race
    public void OnRestartRace()
    {
        SetPaused(false);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // Back to menu button click
    public void OnBackToMenu()
    {
        SetPaused(false);
        SceneManager.LoadScene("Menu");
    }

    // Respawn button click
    public void OnRespawnButton()
    {
        if (m_IsPaused || !m_RaceManager)
        {
            return;
        }

        m_RaceManager.BeginCarRespawn();

        ClearSelectedButton();
    }

    // Change the mobile steering mode
    public void OnToggleSteeringMode()
    {
        if (MobileInputManager.Instance != null)
        {
            MobileInputManager.Instance.CycleSteeringMode();
        }
        else
        {
            int current = PlayerPrefs.GetInt("MobileSteeringMode", 0);
            int next = (current + 1) % 3;
            PlayerPrefs.SetInt("MobileSteeringMode", next);
            PlayerPrefs.Save();
        }

        UpdatePauseSteeringModeDisplay();

        ClearSelectedButton();
    }

    // Swap the mobile control sides
    public void OnToggleControlSides()
    {
        if (MobileInputManager.Instance != null)
        {
            MobileInputManager.Instance.ToggleControlSides();
        }
        else
        {
            bool controlsSwapped = PlayerPrefs.GetInt("MobileControlsSwapped", 0) == 0;
            PlayerPrefs.SetInt("MobileControlsSwapped", controlsSwapped ? 1 : 0);
            PlayerPrefs.Save();
        }

        UpdatePauseControlSideDisplay();

        ClearSelectedButton();
    }

    // Update the control side text
    private void UpdatePauseControlSideDisplay()
    {
        if (m_PauseControlSideText)
        {
            bool controlsSwapped = PlayerPrefs.GetInt("MobileControlsSwapped", 0) == 1;
            m_PauseControlSideText.text = controlsSwapped ? "CONTROLS: LEFT-HANDED" : "CONTROLS: RIGHT-HANDED";
        }
    }

    // Update the steering mode text
    private void UpdatePauseSteeringModeDisplay()
    {
        if (!m_PauseSteeringModeText)
        {
            return;
        }

        int mode = MobileInputManager.Instance != null
            ? (int)MobileInputManager.Instance.CurrentMode
            : PlayerPrefs.GetInt("MobileSteeringMode", 0);

        switch (mode)
        {
            case 0:
                m_PauseSteeringModeText.text = "ANALOG STICK";
                break;
            case 1:
                m_PauseSteeringModeText.text = "RELATIVE TOUCH";
                break;
            case 2:
                m_PauseSteeringModeText.text = "TILT STEERING";
                break;
        }
    }

    // Pause or unpause the game
    private void SetPaused(bool _paused)
    {
        if (m_IsPaused == _paused)
        {
            return;
        }

        if (_paused)
        {
            m_TimeScaleBeforePause = Time.timeScale;
            m_CursorLockModeBeforePause = Cursor.lockState;
            m_CursorVisibleBeforePause = Cursor.visible;
            m_AudioListenerPausedBeforePause = AudioListener.pause;
            m_IsPaused = true;

            Time.timeScale = 0.0f;
            AudioListener.pause = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            UpdatePauseSteeringModeDisplay();
            UpdatePauseControlSideDisplay();

            if (m_PauseMenuRoot)
            {
                m_PauseMenuRoot.SetActive(true);
            }

            ClearSelectedButton();
        }
        else
        {
            if (m_PauseMenuRoot)
            {
                m_PauseMenuRoot.SetActive(false);
            }

            RestorePrePauseState();

            ClearSelectedButton();
        }
    }

    // Clear the selected button so it does not stay dark
    private void ClearSelectedButton()
    {
        if (EventSystem.current)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    // Restore state before pause
    private void RestorePrePauseState()
    {
        if (!m_IsPaused)
        {
            return;
        }

        Time.timeScale = m_TimeScaleBeforePause;
        AudioListener.pause = m_AudioListenerPausedBeforePause;
        Cursor.lockState = m_CursorLockModeBeforePause;
        Cursor.visible = m_CursorVisibleBeforePause;
        m_IsPaused = false;
    }

    // Make sure time is restored when leaving the scene
    private void OnDisable()
    {
        if (m_PauseMenuRoot)
        {
            m_PauseMenuRoot.SetActive(false);
        }

        ResetCheckpointFeedback();
        RestorePrePauseState();
    }

    // Format the race time string
    public string FormatRaceTime(float _time)
    {
        int totalMilliseconds = Mathf.Max(0, Mathf.RoundToInt(_time * 1000.0f));
        int minutes = totalMilliseconds / 60000;
        int seconds = (totalMilliseconds / 1000) % 60;
        int milliseconds = totalMilliseconds % 1000;
        return $"{minutes:00}:{seconds:00}.{milliseconds:000}";
    }

    // Update custom HUD values
    private void UpdateCustomHUD()
    {
        float speedKilometresPerHour = m_PlayerCar.linearVelocity.magnitude * UNITS_PER_SECOND_TO_KILOMETRES_PER_HOUR;

        if (m_LapTimeDisplay)
        {
            m_LapTimeDisplay.text = FormatRaceTime(m_RaceManager.LapTime);
        }

        if (m_BestLapTimeDisplay)
        {
            string bestLapKey = $"BestLapTime_{SceneManager.GetActiveScene().name}";
            m_BestLapTimeDisplay.text = PlayerPrefs.HasKey(bestLapKey)
                ? FormatRaceTime(PlayerPrefs.GetFloat(bestLapKey))
                : "--:--.---";
        }

        if (m_LapDisplay)
        {
            m_LapDisplay.text = m_RaceManager.HasFinishedRace()
                ? "FINISHED"
                : $"{m_RaceManager.CurrentLap} / {m_RaceManager.m_MaxLaps}";
        }

        if (m_CheckpointDisplay)
        {
            int checkpointCount = m_RaceManager.m_Checkpoints.Length;
            bool useFeedbackValue = m_CheckpointFeedbackTimer > 0.0f && m_CheckpointFeedbackTotal > 0;
            int currentCheckpoint = useFeedbackValue
                ? m_CheckpointFeedbackValue
                : (m_RaceManager.HasFinishedRace() ? checkpointCount : m_RaceManager.CurrentCheckpoint);
            m_CheckpointDisplay.text = $"{currentCheckpoint} / {checkpointCount}";
        }

        if (m_SpeedDisplay)
        {
            m_SpeedDisplay.text = Mathf.RoundToInt(speedKilometresPerHour).ToString();
        }

        if (m_SpeedometerNeedle)
        {
            float speedAlpha = Mathf.InverseLerp(0.0f, Mathf.Max(0.01f, m_SpeedometerMaximumSpeed), speedKilometresPerHour);
            float needleAngle = Mathf.Lerp(m_SpeedometerMinimumAngle, m_SpeedometerMaximumAngle, speedAlpha);
            Vector3 needleRotation = m_SpeedometerNeedle.localEulerAngles;
            needleRotation.z = needleAngle;
            m_SpeedometerNeedle.localEulerAngles = needleRotation;
        }

        SetTrackProgress(m_RaceManager.TrackProgress);
    }

    // Update bottom track progress bar and car marker
    private void SetTrackProgress(float _progress)
    {
        float progress = Mathf.Clamp01(_progress);

        if (m_TrackProgressFill)
        {
            Vector2 maximumAnchor = m_TrackProgressFill.anchorMax;
            maximumAnchor.x = progress;
            m_TrackProgressFill.anchorMax = maximumAnchor;
        }

        if (m_TrackProgressCarIndicator)
        {
            Vector2 minimumAnchor = m_TrackProgressCarIndicator.anchorMin;
            Vector2 maximumAnchor = m_TrackProgressCarIndicator.anchorMax;
            minimumAnchor.x = progress;
            maximumAnchor.x = progress;
            m_TrackProgressCarIndicator.anchorMin = minimumAnchor;
            m_TrackProgressCarIndicator.anchorMax = maximumAnchor;
        }
    }

    // Apply checkpoint text and screen pulse
    private void ApplyCheckpointFeedback(float _intensity)
    {
        float intensity = Mathf.Clamp01(_intensity);

        if (m_CheckpointPulseTarget)
        {
            m_CheckpointPulseTarget.localScale = m_CheckpointPulseTargetBaseScale *
                                                 (1.0f + m_CheckpointTextPulseScale * intensity);
        }

        if (m_CheckpointScreenPulse)
        {
            m_CheckpointScreenPulse.alpha = m_CheckpointScreenPulseMaximumAlpha * intensity;
        }
    }

    // Fade out the checkpoint effect
    private void UpdateCheckpointFeedback()
    {
        if (m_CheckpointFeedbackTimer <= 0.0f)
        {
            return;
        }

        m_CheckpointFeedbackTimer = Mathf.Max(0.0f, m_CheckpointFeedbackTimer - Time.unscaledDeltaTime);
        float remaining = Mathf.Clamp01(m_CheckpointFeedbackTimer / Mathf.Max(0.01f, m_CheckpointFeedbackDuration));
        float easedIntensity = remaining * remaining * (3.0f - 2.0f * remaining);
        ApplyCheckpointFeedback(easedIntensity);

        if (m_CheckpointFeedbackTimer <= 0.0f)
        {
            ResetCheckpointFeedback();
        }
    }

    // Reset checkpoint feedback
    private void ResetCheckpointFeedback()
    {
        m_CheckpointFeedbackTimer = 0.0f;
        m_CheckpointFeedbackValue = 0;
        m_CheckpointFeedbackTotal = 0;

        if (m_CheckpointPulseTarget)
        {
            m_CheckpointPulseTarget.localScale = m_CheckpointPulseTargetBaseScale;
        }

        if (m_CheckpointScreenPulse)
        {
            m_CheckpointScreenPulse.alpha = 0.0f;
        }
    }

    // Countdown and race event messages
    private void UpdateRaceEventPresentation()
    {
        if (!m_RaceEventRoot || !m_RaceEventText)
        {
            return;
        }

        if (m_RaceManager.CurrentState == RaceManager.RaceState.COUNTDOWN)
        {
            int countdownNumber = Mathf.Max(1, Mathf.CeilToInt(m_RaceManager.StateTimer));
            float elapsedCountdown = Mathf.Max(0.0f, m_RaceManager.m_CountdownLength - m_RaceManager.StateTimer);
            int startLightCount = m_StartLights == null ? 0 : m_StartLights.Length;
            int activeLights = Mathf.Clamp(Mathf.FloorToInt(elapsedCountdown) + 1, 0, startLightCount);

            if (activeLights > m_LastActiveLightCount)
            {
                m_LastActiveLightCount = activeLights;
                PlayStartLightSound(false);
            }

            m_RaceEventText.text = countdownNumber.ToString();
            m_RaceEventRoot.SetActive(true);
            SetStartLights(activeLights, true, false);
            m_HasPlayedGreenLightSound = false;
            return;
        }

        m_LastActiveLightCount = 0;

        if (m_RaceEventTimer > 0.0f)
        {
            m_RaceEventTimer -= Time.deltaTime;
            if (m_RaceEventTimer <= 0.0f)
            {
                m_RaceEventRoot.SetActive(false);
                SetStartLights(0, false, false);
            }
        }
    }

    // Update start light sprites, divider visibility, and message layout
    private void SetStartLights(int _activeLightCount, bool _visible, bool _isGreen = false, bool _isMultiLine = false)
    {
        if (m_RaceEventRoot)
        {
            RectTransform rootRect = m_RaceEventRoot.GetComponent<RectTransform>();
            if (rootRect)
            {
                rootRect.sizeDelta = _visible
                    ? new Vector2(350, 220)
                    : (_isMultiLine ? new Vector2(440, 110) : new Vector2(460, 76));
            }
        }

        if (m_RaceEventDivider)
        {
            m_RaceEventDivider.SetActive(_visible);
        }

        if (m_RaceEventText)
        {
            if (_visible)
            {
                m_RaceEventText.rectTransform.anchoredPosition = new Vector2(0, 12);
                m_RaceEventText.rectTransform.sizeDelta = new Vector2(320, 120);
                m_RaceEventText.fontSizeMax = 61;
            }
            else
            {
                m_RaceEventText.rectTransform.anchoredPosition = new Vector2(0, 0);
                m_RaceEventText.rectTransform.sizeDelta = _isMultiLine ? new Vector2(420, 92) : new Vector2(440, 60);
                m_RaceEventText.fontSizeMax = _isMultiLine ? 36 : 32;
            }
        }

        if (m_StartLights == null)
        {
            return;
        }

        for (int i = 0; i < m_StartLights.Length; i++)
        {
            if (m_StartLights[i])
            {
                m_StartLights[i].gameObject.SetActive(_visible);

                if (_isGreen)
                {
                    if (m_StartLightGreenSprite)
                    {
                        m_StartLights[i].sprite = m_StartLightGreenSprite;
                        m_StartLights[i].color = Color.white;
                    }
                    else
                    {
                        m_StartLights[i].color = Color.green;
                    }
                }
                else
                {
                    if (i < _activeLightCount)
                    {
                        if (m_StartLightRedSprite)
                        {
                            m_StartLights[i].sprite = m_StartLightRedSprite;
                            m_StartLights[i].color = Color.white;
                        }
                        else
                        {
                            m_StartLights[i].color = m_StartLightOnColour;
                        }
                    }
                    else
                    {
                        if (m_StartLightOffSprite)
                        {
                            m_StartLights[i].sprite = m_StartLightOffSprite;
                            m_StartLights[i].color = Color.white;
                        }
                        else
                        {
                            m_StartLights[i].color = m_StartLightOffColour;
                        }
                    }
                }
            }
        }
    }

    // Update the text display if it is still enabled
    private void UpdateLegacyTextDisplay()
    {
        if (!m_TextDisplay || !m_TextDisplay.gameObject.activeInHierarchy)
        {
            return;
        }

        // Reset text display
        m_TextDisplay.text = "";

        // State + state timer
        m_TextDisplay.text += $"State: {m_RaceManager.CurrentState} | {m_RaceManager.StateTimer}";

        // Respawn + respawn timer
        bool carRespawning = m_RaceManager.Respawning;
        m_TextDisplay.text += $"\nRespawning: {carRespawning}";
        if (carRespawning)
        {
            m_TextDisplay.text += $" | {m_RaceManager.RespawnTimer}";
        }
        
        // Car speed
        float speedKilometresPerHour = m_PlayerCar.linearVelocity.magnitude * UNITS_PER_SECOND_TO_KILOMETRES_PER_HOUR;
        m_TextDisplay.text += $"\nSpeed: {speedKilometresPerHour} km/h";

        // Track lengths + percentage
        float completedTrackLength = m_RaceManager.CompletedTrackLength;
        float fullTrackLength = m_RaceManager.FullTrackLength;
        m_TextDisplay.text += $"\nDistance: {completedTrackLength} / {fullTrackLength} ({completedTrackLength / fullTrackLength * 100}%)";

        // Checkpoints + laps progress
        m_TextDisplay.text += $"\nCheckpoint: {m_RaceManager.CurrentCheckpoint} / {m_RaceManager.m_Checkpoints.Length}";
        m_TextDisplay.text += $"\nLap: ";
        if (m_RaceManager.HasFinishedRace()) 
        {
            m_TextDisplay.text += $"FINISHED";
        }
        else
        {
            m_TextDisplay.text += $"{m_RaceManager.CurrentLap} / {m_RaceManager.m_MaxLaps}";
        }

        // Current lap + race time
        m_TextDisplay.text += $"\nLap Time: {m_RaceManager.LapTime} s";
        m_TextDisplay.text += $"\nRace Time: {m_RaceManager.RaceTime} s";

        // Best (saved to PlayerPrefs) lap + race time if available
        m_TextDisplay.text += $"\nBest Lap Time: ";
        if (!PlayerPrefs.HasKey($"BestLapTime_{SceneManager.GetActiveScene().name}")) 
        {
            m_TextDisplay.text += "-";
        }
        else
        {
            m_TextDisplay.text += $"{PlayerPrefs.GetFloat($"BestLapTime_{SceneManager.GetActiveScene().name}")} s";
        }

        m_TextDisplay.text += $"\nBest Race Time: ";
        if (!PlayerPrefs.HasKey($"BestRaceTime_{SceneManager.GetActiveScene().name}")) 
        {
            m_TextDisplay.text += $"-";
        }
        else
        {
            m_TextDisplay.text += $"{PlayerPrefs.GetFloat($"BestRaceTime_{SceneManager.GetActiveScene().name}")} s";
        }
    }

    /// <summary>
    /// Our update loop from Unity, called as fast as possible 
    /// Also updates the custom HUD and race messages
    /// </summary>
    private void Update()
    {
        UpdateCheckpointFeedback();

        if (!m_RaceManager || !m_PlayerCar)
        {
            return;
        }

        UpdateCustomHUD();
        UpdateRaceEventPresentation();
        UpdateLegacyTextDisplay();
    }
}
