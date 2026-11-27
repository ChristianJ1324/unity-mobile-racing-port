// Controls menu navigation, saved race times and the mobile control choices.

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class MenuUIManager : MonoBehaviour
{
    [Header("External Components")]
    public InputActionAsset m_InputActions;
    
    [Header("Internal Components")]
    public TextMeshProUGUI m_ScoreDisplay;

    // Menu panels
    [Header("Menu Panels")]
    public GameObject m_MainMenuPanel;
    public GameObject m_LevelSelectPanel;
    public GameObject m_SettingsPanel;

    // UI sound effects
    [Header("Audio Components")]
    public AudioSource m_UIAudioSource;
    public AudioClip m_HoverSound;
    public AudioClip m_ClickSound;

    [Header("Mobile Settings Controls")]
    public TextMeshProUGUI m_SteeringModeText;
    public TextMeshProUGUI m_ControlSideText;
    public RectTransform m_LevelSelectList;

    // Level select time displays
    [Header("Level Score Displays")]
    public TextMeshProUGUI[] m_BestLapDisplays = new TextMeshProUGUI[3];
    public TextMeshProUGUI[] m_BestRaceDisplays = new TextMeshProUGUI[3];
    public TextMeshProUGUI m_ClearDataStatus;

    private enum MenuPanel
    {
        MAIN,
        LEVEL_SELECT,
        SETTINGS
    }
    private MenuPanel m_CurrentPanel = MenuPanel.MAIN;
    private bool m_LastLayoutWasPortrait = false;

    /// <summary>
    /// Placeholder function to play level 1
    /// </summary>
    public void OnPlayLevel1()
    {
        SceneManager.LoadScene("Level1");
    }

    /// <summary>
    /// Placeholder function to play level 2
    /// </summary>
    public void OnPlayLevel2()
    {
        SceneManager.LoadScene("Level2");
    }

    /// <summary>
    /// Placeholder function to play level 3
    /// </summary>
    public void OnPlayLevel3()
    {
        SceneManager.LoadScene("Level3");
    }

    /// <summary>
    /// Placeholder function to clear scores
    /// Also refreshes the menu after the data is cleared
    /// </summary>
    public void OnClearData()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();

        RefreshScoreDisplays();
        if (m_ClearDataStatus)
        {
            m_ClearDataStatus.text = "DATA CLEARED";
        }
        UpdateControlSideDisplay();
        UpdateSteeringModeDisplay();
    }

    /// <summary>
    /// Placeholder function to quit
    /// </summary>
    public void OnExitGame()
    {
        Application.Quit();
    }

    // Open level select menu
    public void OnOpenLevelSelect()
    {
        RefreshScoreDisplays();
        SetMenuPanel(MenuPanel.LEVEL_SELECT);
    }

    // Open settings menu
    public void OnOpenSettings()
    {
        if (m_ClearDataStatus)
        {
            m_ClearDataStatus.text = "";
        }

        UpdateSteeringModeDisplay();
        UpdateControlSideDisplay();
        SetMenuPanel(MenuPanel.SETTINGS);
    }

    // Change steering mode and save it
    public void OnToggleSteeringMode()
    {
        int current = PlayerPrefs.GetInt("MobileSteeringMode", 0);
        int next = (current + 1) % 3;
        PlayerPrefs.SetInt("MobileSteeringMode", next);
        PlayerPrefs.Save();

        UpdateSteeringModeDisplay();

        ClearSelectedButton();
    }

    // Swap the mobile control sides
    public void OnToggleControlSides()
    {
        bool controlsSwapped = PlayerPrefs.GetInt("MobileControlsSwapped", 0) == 0;
        PlayerPrefs.SetInt("MobileControlsSwapped", controlsSwapped ? 1 : 0);
        PlayerPrefs.Save();
        UpdateControlSideDisplay();

        ClearSelectedButton();
    }

    // Update the control side text
    private void UpdateControlSideDisplay()
    {
        if (m_ControlSideText)
        {
            bool controlsSwapped = PlayerPrefs.GetInt("MobileControlsSwapped", 0) == 1;
            m_ControlSideText.text = controlsSwapped ? "CONTROLS: LEFT-HANDED" : "CONTROLS: RIGHT-HANDED";
        }
    }

    // Update the steering mode text
    private void UpdateSteeringModeDisplay()
    {
        if (!m_SteeringModeText)
        {
            return;
        }

        int mode = PlayerPrefs.GetInt("MobileSteeringMode", 0);
        switch (mode)
        {
            case 0:
                m_SteeringModeText.text = "ANALOG STICK";
                break;
            case 1:
                m_SteeringModeText.text = "RELATIVE TOUCH";
                break;
            case 2:
                m_SteeringModeText.text = "TILT STEERING";
                break;
        }
    }

    // Return to main menu
    public void OnReturnToMainMenu()
    {
        SetMenuPanel(MenuPanel.MAIN);
    }

    // Switch panels and clear the old button selection
    private void SetMenuPanel(MenuPanel _targetPanel)
    {
        m_CurrentPanel = _targetPanel;

        if (m_MainMenuPanel)
        {
            m_MainMenuPanel.SetActive(_targetPanel == MenuPanel.MAIN);
        }
        if (m_LevelSelectPanel)
        {
            m_LevelSelectPanel.SetActive(_targetPanel == MenuPanel.LEVEL_SELECT);
        }
        if (m_SettingsPanel)
        {
            m_SettingsPanel.SetActive(_targetPanel == MenuPanel.SETTINGS);
        }

        ClearSelectedButton();
    }

    // Clear the selected button so it does not stay dark
    private void ClearSelectedButton()
    {
        if (EventSystem.current)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    // Format the race time string
    private string FormatTime(float _time)
    {
        int totalMilliseconds = Mathf.Max(0, Mathf.RoundToInt(_time * 1000.0f));
        int minutes = totalMilliseconds / 60000;
        int seconds = totalMilliseconds % 60000 / 1000;
        int milliseconds = totalMilliseconds % 1000;
        return $"{minutes:00}:{seconds:00}.{milliseconds:000}";
    }

    // Get formatted time from player prefs or default if empty
    private string GetSavedTime(string _key)
    {
        if (!PlayerPrefs.HasKey(_key))
        {
            return "--:--.---";
        }

        return FormatTime(PlayerPrefs.GetFloat(_key));
    }

    // Update level select best times
    private void RefreshScoreDisplays()
    {
        bool hasCustomScoreDisplay = false;
        for (int i = 0; i < 3; i++)
        {
            if (m_BestLapDisplays != null && i < m_BestLapDisplays.Length && m_BestLapDisplays[i])
            {
                m_BestLapDisplays[i].text = GetSavedTime($"BestLapTime_Level{i + 1}");
                hasCustomScoreDisplay = true;
            }

            if (m_BestRaceDisplays != null && i < m_BestRaceDisplays.Length && m_BestRaceDisplays[i])
            {
                m_BestRaceDisplays[i].text = GetSavedTime($"BestRaceTime_Level{i + 1}");
                hasCustomScoreDisplay = true;
            }
        }

        if (!hasCustomScoreDisplay)
        {
            DisplayScores();
        }
        else if (m_ScoreDisplay)
        {
            m_ScoreDisplay.text = "";
        }
    }

    /// <summary>
    /// Placeholder function to write our saved player scores to screen
    /// Uses the same time format as the level select slots
    /// </summary>
    private void DisplayScores()
    {
        if (!m_ScoreDisplay)
        {
            return;
        }

        m_ScoreDisplay.text = "";
        for (int i = 1; i <= 3; i++)
        {
            if (i != 1)
            {
                m_ScoreDisplay.text += "\n\n";
            }
            m_ScoreDisplay.text += $"Level {i}";
            m_ScoreDisplay.text += $"\nBest Lap Time: {GetSavedTime($"BestLapTime_Level{i}")}";
            m_ScoreDisplay.text += $"\nBest Race Time: {GetSavedTime($"BestRaceTime_Level{i}")}";
        }
    }

    // Enable menu input
    private void OnEnable()
    {
        if (m_InputActions)
        {
            m_InputActions.Enable();
        }
    }

    // Disable menu input when leaving the scene
    private void OnDisable()
    {
        if (m_InputActions)
        {
            m_InputActions.Disable();
        }
    }

    /// <summary>
    /// Called when this gameObject is first made active
    /// Also sets up the mobile menu and saved control options
    /// </summary>
    private void Start()
    {
        // Target 60 fps on mobile
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;

        // Unlock mouse cursor because it can be left locked from the game scene!
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (m_ClearDataStatus)
        {
            m_ClearDataStatus.text = "";
        }
        SetMenuPanel(MenuPanel.MAIN);
        // Update player pref scores
        // This now happens when the menu opens instead of every frame
        RefreshScoreDisplays();
        UpdateSteeringModeDisplay();
        UpdateControlSideDisplay();
        ApplyLevelSelectOrientationScale();
        SetupButtonAudio();
    }

    // Play hover sound on button highlight
    private void PlayHoverSound()
    {
        if (m_UIAudioSource && m_HoverSound)
        {
            m_UIAudioSource.PlayOneShot(m_HoverSound);
        }
    }

    // Play click sound on button press
    private void PlayClickSound()
    {
        if (m_UIAudioSource && m_ClickSound)
        {
            m_UIAudioSource.PlayOneShot(m_ClickSound);
        }
    }

    // Hook hover and click sounds to all buttons in the canvas
    private void SetupButtonAudio()
    {
        if (!m_UIAudioSource)
        {
            m_UIAudioSource = GetComponent<AudioSource>();
        }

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

    /// <summary>
    /// Our update loop from Unity, called as fast as possible 
    /// Also updates the layout after rotating the device
    /// </summary>
    private void Update()
    {
        if ((Screen.height > Screen.width) != m_LastLayoutWasPortrait)
        {
            ApplyLevelSelectOrientationScale();
        }

        // Use input to trigger exit as well
        // Back and escape button handling
        // Sub menus return to the main menu instead
        InputAction quitAction = m_InputActions ? m_InputActions.FindAction("Quit", false) : null;
        if (quitAction != null && quitAction.WasPressedThisFrame())
        {
            if (m_CurrentPanel == MenuPanel.MAIN)
            {
                OnExitGame();
            }
            else
            {
                OnReturnToMainMenu();
            }
        }
    }

    // Scale down the level list in portrait so it fits the screen
    private void ApplyLevelSelectOrientationScale()
    {
        bool isPortrait = Screen.height > Screen.width;

        if (m_LevelSelectList)
        {
            m_LevelSelectList.localScale = isPortrait ? new Vector3(0.90f, 0.90f, 1.0f) : Vector3.one;
        }

        m_LastLayoutWasPortrait = isPortrait;
    }

}
