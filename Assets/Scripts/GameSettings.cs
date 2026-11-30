using System;
using UnityEngine;

public static class GameSettings
{
    private const string DisplayModeKey = "Settings.DisplayMode";
    private const string MusicVolumeKey = "Settings.MusicVolume";
    private const string SfxVolumeKey = "Settings.SfxVolume";

    private static readonly FullScreenMode[] DisplayModes =
    {
        FullScreenMode.ExclusiveFullScreen,
        FullScreenMode.FullScreenWindow,
        FullScreenMode.Windowed
    };

    public static event Action VolumeChanged;

    public static float MusicVolume => Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumeKey, 1f));
    public static float SfxVolume => Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolumeKey, 1f));

    public static int DisplayModeIndex => Mathf.Clamp(
        PlayerPrefs.GetInt(DisplayModeKey, CurrentDisplayModeIndex()), 0, DisplayModes.Length - 1);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetEvents()
    {
        VolumeChanged = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplySavedDisplayMode()
    {
        if (PlayerPrefs.HasKey(DisplayModeKey))
            Screen.fullScreenMode = DisplayModes[DisplayModeIndex];
    }

    private static int CurrentDisplayModeIndex()
    {
        if (Screen.fullScreenMode == FullScreenMode.ExclusiveFullScreen) return 0;
        if (Screen.fullScreenMode == FullScreenMode.Windowed) return 2;
        return 1;
    }

    public static void SetDisplayMode(int index)
    {
        index = Mathf.Clamp(index, 0, DisplayModes.Length - 1);
        PlayerPrefs.SetInt(DisplayModeKey, index);
        Screen.fullScreenMode = DisplayModes[index];
    }

    public static void SetMusicVolume(float volume)
    {
        PlayerPrefs.SetFloat(MusicVolumeKey, Mathf.Clamp01(volume));
        VolumeChanged?.Invoke();
    }

    public static void SetSfxVolume(float volume)
    {
        PlayerPrefs.SetFloat(SfxVolumeKey, Mathf.Clamp01(volume));
        VolumeChanged?.Invoke();
    }

    public static void Save()
    {
        PlayerPrefs.Save();
    }
}
