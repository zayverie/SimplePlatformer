using TMPro;
using UnityEngine;

public class GameplaySettingsController : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private EnhancedMeshGenerator meshGenerator;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private UnityEngine.UI.Button closeButton;
    [SerializeField] private TMP_Dropdown displayModeDropdown;
    [SerializeField] private UnityEngine.UI.Slider musicVolumeSlider;
    [SerializeField] private UnityEngine.UI.Slider sfxVolumeSlider;

    private bool isOpen;
    private float previousTimeScale;

    private void Awake()
    {
        if (gameManager == null || meshGenerator == null || settingsPanel == null ||
            closeButton == null || displayModeDropdown == null ||
            musicVolumeSlider == null || sfxVolumeSlider == null)
        {
            Debug.LogError("Assign all GameplaySettingsController references.", this);
            enabled = false;
            return;
        }

        settingsPanel.SetActive(false);
    }

    private void OnEnable()
    {
        closeButton.onClick.AddListener(CloseSettings);
        displayModeDropdown.onValueChanged.AddListener(GameSettings.SetDisplayMode);
        musicVolumeSlider.onValueChanged.AddListener(GameSettings.SetMusicVolume);
        sfxVolumeSlider.onValueChanged.AddListener(GameSettings.SetSfxVolume);
    }

    private void Update()
    {
        if (isOpen && !gameManager.IsRunning)
        {
            CloseSettings();
            return;
        }

        if (!Input.GetKeyDown(KeyCode.Escape)) return;
        if (isOpen)
            CloseSettings();
        else if (gameManager.IsRunning && meshGenerator.Player != null && !meshGenerator.Player.IsHurt)
            OpenSettings();
    }

    private void OpenSettings()
    {
        displayModeDropdown.SetValueWithoutNotify(GameSettings.DisplayModeIndex);
        musicVolumeSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
        sfxVolumeSlider.SetValueWithoutNotify(GameSettings.SfxVolume);

        previousTimeScale = Time.timeScale;
        isOpen = true;
        Time.timeScale = 0f;
        settingsPanel.SetActive(true);
        closeButton.Select();
        SFXHandler.Instance?.PlayMenuClick();
    }

    private void CloseSettings()
    {
        if (!isOpen) return;

        isOpen = false;
        Time.timeScale = previousTimeScale;
        if (displayModeDropdown != null) displayModeDropdown.Hide();
        if (settingsPanel != null) settingsPanel.SetActive(false);
        GameSettings.Save();
        SFXHandler.Instance?.PlayMenuClick();
    }

    private void OnDisable()
    {
        CloseSettings();
        if (closeButton != null) closeButton.onClick.RemoveListener(CloseSettings);
        if (displayModeDropdown != null)
            displayModeDropdown.onValueChanged.RemoveListener(GameSettings.SetDisplayMode);
        if (musicVolumeSlider != null)
            musicVolumeSlider.onValueChanged.RemoveListener(GameSettings.SetMusicVolume);
        if (sfxVolumeSlider != null)
            sfxVolumeSlider.onValueChanged.RemoveListener(GameSettings.SetSfxVolume);
    }
}
