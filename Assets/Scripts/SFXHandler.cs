using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(AudioManager))]
public class SFXHandler : MonoBehaviour
{
    public static SFXHandler Instance { get; private set; }

    [SerializeField] private AudioManager audioManager;

    [Header("Movement")]
    [SerializeField] private AudioClip footstep;
    [SerializeField] private AudioClip jump;
    [SerializeField] private AudioClip landing;

    [Header("Combat and Pickups")]
    [SerializeField] private AudioClip enemySquash;
    [SerializeField] private AudioClip death;
    [SerializeField] private AudioClip powerUpPickup;
    [SerializeField] private AudioClip fireball;
    [SerializeField] private AudioClip shieldBreak;

    [Header("Menu")]
    [SerializeField] private AudioClip menuClick;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        if (audioManager == null)
        {
            Debug.LogError("Assign AudioManager on SFXHandler.", this);
            enabled = false;
            return;
        }

        Instance = this;
    }

    public void PlayFootstep() => audioManager.PlaySfx(footstep);
    public void PlayJump() => audioManager.PlaySfx(jump);
    public void PlayLanding() => audioManager.PlaySfx(landing);
    public void PlaySquash() => audioManager.PlaySfx(enemySquash);
    public void PlayDeath() => audioManager.PlaySfx(death);
    public void PlayPowerUp() => audioManager.PlaySfx(powerUpPickup);
    public void PlayFireball() => audioManager.PlaySfx(fireball);
    public void PlayShieldBreak() => audioManager.PlaySfx(shieldBreak);
    public void PlayMenuClick() => audioManager.PlaySfx(menuClick);

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
