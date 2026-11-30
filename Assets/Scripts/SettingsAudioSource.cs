using UnityEngine;

/// <summary>Applies a saved category volume while preserving the source's initial volume.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(AudioSource))]
public class SettingsAudioSource : MonoBehaviour
{
    public enum AudioCategory { Music, Sfx }

    [SerializeField] private AudioCategory category = AudioCategory.Sfx;

    private AudioSource audioSource;
    private float initialVolume;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        initialVolume = audioSource.volume;
        ApplyVolume();
    }

    private void OnEnable()
    {
        GameSettings.VolumeChanged += ApplyVolume;
        ApplyVolume();
    }

    private void OnDisable()
    {
        GameSettings.VolumeChanged -= ApplyVolume;
    }

    private void ApplyVolume()
    {
        audioSource.volume = initialVolume *
            (category == AudioCategory.Music ? GameSettings.MusicVolume : GameSettings.SfxVolume);
    }
}
