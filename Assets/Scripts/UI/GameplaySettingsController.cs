using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameplaySettingsController : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private EnhancedMeshGenerator meshGenerator;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private UnityEngine.UI.Button closeButton;
    [SerializeField] private UnityEngine.UI.Button restartButton;
    [SerializeField] private UnityEngine.UI.Button resumeButton;
    [SerializeField] private UnityEngine.UI.Button returnToMenuButton;
    [SerializeField] private TMP_Dropdown displayModeDropdown;
    [SerializeField] private UnityEngine.UI.Slider musicVolumeSlider;
    [SerializeField] private UnityEngine.UI.Slider sfxVolumeSlider;

    private bool isOpen;
    private float previousTimeScale;

    private void Awake()
    {
        if (gameManager == null || meshGenerator == null || settingsPanel == null ||
            closeButton == null || restartButton == null || resumeButton == null ||
            returnToMenuButton == null || displayModeDropdown == null ||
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
        restartButton.onClick.AddListener(Restart);
        resumeButton.onClick.AddListener(CloseSettings);
        returnToMenuButton.onClick.AddListener(ReturnToMenu);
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
        resumeButton.Select();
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

    private void Restart()
    {
        string scenePath = gameObject.scene.path;
        CloseSettings();
        CollisionManager.Instance.ClearColliders();
#if UNITY_EDITOR
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
            scenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
        SceneManager.LoadScene(scenePath, LoadSceneMode.Single);
#endif
    }

    private void ReturnToMenu()
    {
        CloseSettings();
        CollisionManager.Instance.ClearColliders();
        SceneManager.LoadScene("Main Menu", LoadSceneMode.Single);
    }

    private void OnDisable()
    {
        CloseSettings();
        if (closeButton != null) closeButton.onClick.RemoveListener(CloseSettings);
        if (restartButton != null) restartButton.onClick.RemoveListener(Restart);
        if (resumeButton != null) resumeButton.onClick.RemoveListener(CloseSettings);
        if (returnToMenuButton != null) returnToMenuButton.onClick.RemoveListener(ReturnToMenu);
        if (displayModeDropdown != null)
            displayModeDropdown.onValueChanged.RemoveListener(GameSettings.SetDisplayMode);
        if (musicVolumeSlider != null)
            musicVolumeSlider.onValueChanged.RemoveListener(GameSettings.SetMusicVolume);
        if (sfxVolumeSlider != null)
            sfxVolumeSlider.onValueChanged.RemoveListener(GameSettings.SetSfxVolume);
    }
}
