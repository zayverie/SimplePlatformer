using System;
using System.Collections;
using TMPro;
using UnityEngine;

public class HurtSequence : MonoBehaviour
{
    #region Inspector

    [Header("UI")]
    [SerializeField] private CanvasGroup blackScreen;
    [SerializeField] private CanvasGroup livesGroup;
    [SerializeField] private TMP_Text livesRemainingText;

    [Header("Durations")]
    [Min(0f)]
    [SerializeField] private float bounceDuration = 0.3f;

    [Min(0f)]
    [SerializeField] private float blackFadeDuration = 0.4f;

    [Min(0f)]
    [SerializeField] private float textFadeDuration = 0.3f;

    [Min(0f)]
    [SerializeField] private float holdDuration = 0.6f;

    [Min(0f)]
    [SerializeField] private float fadeOutDuration = 0.4f;

    #endregion

    #region Events And State

    public bool IsPlaying { get; private set; }

    public event Action<float> BounceUpdated;
    public event Action RespawnRequested;
    public event Action Completed;

    #endregion

    #region Lifecycle

    private void Awake()
    {
        if (blackScreen == null ||
            livesGroup == null ||
            livesRemainingText == null)
        {
            Debug.LogError(
                "Assign all HurtSequence UI references.", this);

            enabled = false;
            return;
        }

        blackScreen.alpha = 0f;
        blackScreen.interactable = false;
        blackScreen.blocksRaycasts = false;

        livesGroup.alpha = 0f;
        livesGroup.interactable = false;
        livesGroup.blocksRaycasts = false;
    }

    #endregion

    #region Public API

    public void Play(int livesRemaining)
    {
        if (!isActiveAndEnabled || IsPlaying) return;

        IsPlaying = true;

        livesRemainingText.text = livesRemaining == 1
            ? "1 LIFE REMAINING"
            : $"{livesRemaining} LIVES REMAINING";

        blackScreen.alpha = 0f;
        livesGroup.alpha = 0f;
        blackScreen.blocksRaycasts = true;

        StartCoroutine(RunSequence());
    }

    #endregion

    #region Sequence

    private IEnumerator RunSequence()
    {
        yield return PlayBounce();

        yield return FadeIn(blackScreen, blackFadeDuration);
        yield return FadeIn(livesGroup, textFadeDuration);

        float elapsed = 0f;

        while (elapsed < holdDuration)
        {
            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }

        RespawnRequested?.Invoke();

        yield return FadeOutBoth();

        blackScreen.blocksRaycasts = false;
        IsPlaying = false;

        Completed?.Invoke();
    }

    private IEnumerator FadeIn(CanvasGroup group, float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float progress = Interpolate.GetLerpTime(
                elapsed, duration);

            group.alpha = Ease.InOutQuadratic(progress);

            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }

        group.alpha = 1f;
    }

    private IEnumerator FadeOutBoth()
    {
        float elapsed = 0f;

        while (elapsed < fadeOutDuration)
        {
            float progress = Interpolate.GetLerpTime(
                elapsed, fadeOutDuration);

            float alpha = Interpolate.Lerp(
                1f, 0f, Ease.InOutQuadratic(progress));

            blackScreen.alpha = alpha;
            livesGroup.alpha = alpha;

            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }

        blackScreen.alpha = 0f;
        livesGroup.alpha = 0f;
    }

    public IEnumerator PlayBounce()
    {
        float elapsed = 0f;

        while (elapsed < bounceDuration)
        {
            float step = Mathf.Min(
                Time.unscaledDeltaTime, bounceDuration - elapsed);

            BounceUpdated?.Invoke(step);

            elapsed += step;
            yield return null;
        }
    }

    #endregion
}