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
    private AudioClip pendingMusicClip;
    private readonly List<AudioClip> availableTracks = new List<AudioClip>();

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
        if (pendingMusicClip != null)
        {
            if (pendingMusicClip.loadState == AudioDataLoadState.Loaded && !AudioListener.pause)
            {
                musicSource.Play();
                pendingMusicClip = null;
            }
            else if (pendingMusicClip.loadState == AudioDataLoadState.Failed)
            {
                Debug.LogError($"Unable to load music track '{pendingMusicClip.name}'.", this);
                pendingMusicClip = null;
                musicSource.clip = null;
            }
            return;
        }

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
        if (isMenu == playingMenuMusic && (musicSource.isPlaying || pendingMusicClip != null)) return;

        playingMenuMusic = isMenu;
        pendingMusicClip = null;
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

        PlayMusicClip(musicClip);
    }

    private void PlayRandomGameplayTrack()
    {
        availableTracks.Clear();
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

        PlayMusicClip(availableTracks[Random.Range(0, availableTracks.Count)]);
    }

    private void PlayMusicClip(AudioClip clip)
    {
        musicSource.clip = clip;
        if (clip.loadState == AudioDataLoadState.Loaded)
        {
            musicSource.Play();
            return;
        }

        pendingMusicClip = clip;
        if (clip.loadState == AudioDataLoadState.Unloaded)
            clip.LoadAudioData();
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
        pendingMusicClip = null;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
