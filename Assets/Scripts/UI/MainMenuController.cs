using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject menuButtons;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject creditsPanel;

    [Header("Buttons")]
    [SerializeField] private UnityEngine.UI.Button playButton;
    [SerializeField] private UnityEngine.UI.Button settingsButton;
    [SerializeField] private UnityEngine.UI.Button quitButton;
    [SerializeField] private UnityEngine.UI.Button closeSettingsButton;
    [SerializeField] private UnityEngine.UI.Button creditsButton;
    [SerializeField] private UnityEngine.UI.Button closeCreditsButton;

    [Header("Settings")]
    [SerializeField] private TMP_Dropdown displayModeDropdown;
    [SerializeField] private UnityEngine.UI.Slider musicVolumeSlider;
    [SerializeField] private UnityEngine.UI.Slider sfxVolumeSlider;

    [Header("Gameplay")]
    [SerializeField] private string gameplaySceneName = "SampleScene";

    private void Awake()
    {
        if (menuButtons == null || settingsPanel == null || playButton == null ||
            settingsButton == null || quitButton == null || closeSettingsButton == null ||
            displayModeDropdown == null || musicVolumeSlider == null || sfxVolumeSlider == null ||
            creditsPanel == null || creditsButton == null || closeCreditsButton == null)
        {
            Debug.LogError("Assign all MainMenuController references.", this);
            enabled = false;
            return;
        }

        settingsPanel.SetActive(false);
        creditsPanel.SetActive(false);
        menuButtons.SetActive(true);
    }

    private void OnEnable()
    {
        displayModeDropdown.SetValueWithoutNotify(GameSettings.DisplayModeIndex);
        musicVolumeSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
        sfxVolumeSlider.SetValueWithoutNotify(GameSettings.SfxVolume);

        playButton.onClick.AddListener(Play);
        settingsButton.onClick.AddListener(OpenSettings);
        quitButton.onClick.AddListener(Quit);
        closeSettingsButton.onClick.AddListener(CloseSettings);
        creditsButton.onClick.AddListener(OpenCredits);
        closeCreditsButton.onClick.AddListener(CloseCredits);
        displayModeDropdown.onValueChanged.AddListener(GameSettings.SetDisplayMode);
        musicVolumeSlider.onValueChanged.AddListener(GameSettings.SetMusicVolume);
        sfxVolumeSlider.onValueChanged.AddListener(GameSettings.SetSfxVolume);
    }

    private void OnDisable()
    {
        if (playButton != null) playButton.onClick.RemoveListener(Play);
        if (settingsButton != null) settingsButton.onClick.RemoveListener(OpenSettings);
        if (quitButton != null) quitButton.onClick.RemoveListener(Quit);
        if (closeSettingsButton != null) closeSettingsButton.onClick.RemoveListener(CloseSettings);
        if (creditsButton != null) creditsButton.onClick.RemoveListener(OpenCredits);
        if (closeCreditsButton != null) closeCreditsButton.onClick.RemoveListener(CloseCredits);
        if (displayModeDropdown != null)
            displayModeDropdown.onValueChanged.RemoveListener(GameSettings.SetDisplayMode);
        if (musicVolumeSlider != null)
            musicVolumeSlider.onValueChanged.RemoveListener(GameSettings.SetMusicVolume);
        if (sfxVolumeSlider != null)
            sfxVolumeSlider.onValueChanged.RemoveListener(GameSettings.SetSfxVolume);
    }

    private void OpenSettings()
    {
        SFXHandler.Instance?.PlayMenuClick();
        menuButtons.SetActive(false);
        settingsPanel.SetActive(true);
        displayModeDropdown.Select();
    }

    private void CloseSettings()
    {
        SFXHandler.Instance?.PlayMenuClick();
        displayModeDropdown.Hide();
        GameSettings.Save();
        settingsPanel.SetActive(false);
        menuButtons.SetActive(true);
        settingsButton.Select();
    }

    private void OpenCredits()
    {
        SFXHandler.Instance?.PlayMenuClick();
        menuButtons.SetActive(false);
        creditsPanel.SetActive(true);
        closeCreditsButton.Select();
    }

    private void CloseCredits()
    {
        SFXHandler.Instance?.PlayMenuClick();
        creditsPanel.SetActive(false);
        menuButtons.SetActive(true);
        creditsButton.Select();
    }

    private void Play()
    {
        GameSettings.Save();
        if (!Application.CanStreamedLevelBeLoaded(gameplaySceneName))
        {
            Debug.LogError($"Add '{gameplaySceneName}' to the build scene list.", this);
            return;
        }

        SFXHandler.Instance?.PlayMenuClick();
        SceneManager.LoadScene(gameplaySceneName);
    }

    private void Quit()
    {
        GameSettings.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) GameSettings.Save();
    }

    private void OnApplicationQuit()
    {
        GameSettings.Save();
    }
}
