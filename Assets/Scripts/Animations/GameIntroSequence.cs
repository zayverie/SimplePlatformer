using System;
using System.Collections;
using UnityEngine;

public class GameIntroSequence : MonoBehaviour
{
    [Header("Intro")]
    [SerializeField] private CanvasGroup blackScreen;

    [Min(0f)]
    [SerializeField] private float fadeDuration = 1f;

    public bool IsCompleted { get; private set; }

    public event Action IntroCompleted;

    private void Awake()
    {
        if (blackScreen == null)
        {
            Debug.LogError(
                "Assign the intro black screen Canvas Group.", this);

            enabled = false;
            return;
        }

        blackScreen.alpha = 1f;
        blackScreen.interactable = false;
        blackScreen.blocksRaycasts = true;
    }

    private IEnumerator Start()
    {
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            float progress = Interpolate.GetLerpTime(
                elapsed, fadeDuration);

            float easedProgress = Ease.InOutQuadratic(progress);

            blackScreen.alpha = Interpolate.Lerp(
                1f, 0f, easedProgress);

            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }

        blackScreen.alpha = 0f;
        blackScreen.blocksRaycasts = false;

        IsCompleted = true;
        IntroCompleted?.Invoke();
    }
}