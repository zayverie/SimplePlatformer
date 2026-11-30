using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Menu Music")]
    [InspectorName("Menu Music")]
    [SerializeField] private AudioClip musicClip;
    [SerializeField] private string menuSceneName = "Main Menu";

    [Header("Gameplay Music")]
    [SerializeField] private AudioClip[] gameplayPlaylist = new AudioClip[0];

    [Header("Sources")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource sfxSource;

    private bool hasStarted;
    private bool playingMenuMusic;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        if (musicSource == null || sfxSource == null)
        {
            Debug.LogError("Assign both AudioManager audio sources.", this);
            enabled = false;
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        musicSource.loop = false;
        musicSource.playOnAwake = false;
        musicSource.spatialBlend = 0f;
        sfxSource.loop = false;
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;
    }

    private void OnEnable()
    {
        if (Instance != this) return;

        SceneManager.activeSceneChanged += OnActiveSceneChanged;
        if (hasStarted)
            PlayMusicForScene(SceneManager.GetActiveScene());
    }

    private void Start()
    {
        if (Instance != this) return;

        hasStarted = true;
        PlayMusicForScene(SceneManager.GetActiveScene());
    }

    private void Update()
    {
        if (!playingMenuMusic && musicSource.clip != null &&
            !musicSource.isPlaying && !AudioListener.pause)
        {
            PlayRandomGameplayTrack();
        }
    }

    private void OnActiveSceneChanged(Scene previous, Scene current)
    {
        if (hasStarted)
            PlayMusicForScene(current);
    }

    private void PlayMusicForScene(Scene scene)
    {
        bool isMenu = scene.name == menuSceneName;
        if (isMenu == playingMenuMusic && musicSource.isPlaying) return;

        playingMenuMusic = isMenu;
        musicSource.Stop();
        musicSource.clip = null;
        musicSource.loop = isMenu;

        if (!isMenu)
        {
            PlayRandomGameplayTrack();
            return;
        }

        if (musicClip == null)
        {
            Debug.LogWarning("Assign Menu Music on the AudioManager prefab.", this);
            return;
        }

        musicSource.clip = musicClip;
        musicSource.Play();
    }

    private void PlayRandomGameplayTrack()
    {
        List<AudioClip> availableTracks = new List<AudioClip>();
        foreach (AudioClip clip in gameplayPlaylist)
        {
            if (clip != null && clip != musicSource.clip)
                availableTracks.Add(clip);
        }

        // A one-track playlist repeats when there is no alternative.
        if (availableTracks.Count == 0)
        {
            foreach (AudioClip clip in gameplayPlaylist)
            {
                if (clip != null)
                    availableTracks.Add(clip);
            }
        }

        if (availableTracks.Count == 0)
        {
            Debug.LogWarning("Assign at least one Gameplay Playlist track on the AudioManager prefab.", this);
            musicSource.clip = null;
            return;
        }

        musicSource.clip = availableTracks[Random.Range(0, availableTracks.Count)];
        musicSource.Play();
    }

    /// <summary>Plays an overlapping 2D sound using the saved SFX volume.</summary>
    public void PlaySfx(AudioClip clip, float volume = 1f)
    {
        if (clip == null) return;

        sfxSource.PlayOneShot(clip, Mathf.Clamp01(volume));
    }

    private void OnDisable()
    {
        SceneManager.activeSceneChanged -= OnActiveSceneChanged;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
