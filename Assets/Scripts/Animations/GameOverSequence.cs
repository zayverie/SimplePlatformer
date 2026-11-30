using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameOverSequence : MonoBehaviour
{
    #region Inspector

    [Header("Canvas Groups")]
    [SerializeField] private CanvasGroup blackScreen;
    [SerializeField] private CanvasGroup titleTxt;
    [SerializeField] private CanvasGroup results;

    [Header("Title")]
    [SerializeField] private RectTransform titleTransform;
    [SerializeField] private Vector2 titleStartPosition = Vector2.zero;
    [SerializeField] private TMP_Text resultTitleText;

    [Header("Buttons")]
    [SerializeField] private Button tryAgainButton;
    [SerializeField] private Button returnToMenuButton;

    [Header("Result Values")]
    [SerializeField] private TMP_Text timeRecordedText;
    [SerializeField] private TMP_Text pointsRecordedText;

    [Header("Hurt Animation")]
    [SerializeField] private HurtSequence hurtSequence;

    [Header("Animation Durations")]
    [Min(0f)]
    [SerializeField] private float blackFadeDuration = 1f;

    [Min(0f)]
    [SerializeField] private float titleFadeDuration = 0.6f;

    [Min(0f)]
    [SerializeField] private float titleMoveDuration = 1.2f;

    [Tooltip("Fraction of the title movement completed before results begin fading.")]
    [Range(0f, 0.99f)]
    [SerializeField] private float resultsFadeStart = 0.65f;

    [Min(0f)]
    [SerializeField] private float countDuration = 1.5f;

    [Header("Debug")]
    [SerializeField] private bool runOnPlay;
    [SerializeField] private bool debugWin;

    [Min(0f)]
    [SerializeField] private float debugTimeSeconds = 155.47f;

    [Min(0)]
    [SerializeField] private int debugScore = 12500;

    #endregion

    #region Runtime State

    private Vector2 titleTargetPosition;
    private Coroutine activeSequence;
    private bool endingStarted;

    #endregion

    #region Lifecycle

    private void Awake()
    {
        if (blackScreen == null ||
            titleTxt == null ||
            results == null ||
            titleTransform == null ||
            resultTitleText == null ||
            timeRecordedText == null ||
            pointsRecordedText == null ||
            hurtSequence == null ||
            tryAgainButton == null ||
            returnToMenuButton == null)
        {
            Debug.LogError(
                "Assign all GameOverSequence UI references.", this);

            enabled = false;
            return;
        }

        titleTargetPosition = titleTransform.anchoredPosition;

        ResetResults();

        blackScreen.alpha = 0f;
        blackScreen.interactable = false;
        blackScreen.blocksRaycasts = false;
    }

    private void OnEnable()
    {
        tryAgainButton.onClick.AddListener(TryAgain);
        returnToMenuButton.onClick.AddListener(ReturnToMenu);
    }

    private void Start()
    {
        if (runOnPlay)
        {
            Play(debugTimeSeconds, debugScore, debugWin);
        }
    }

    private void OnDisable()
    {
        if (tryAgainButton != null)
        {
            tryAgainButton.onClick.RemoveListener(TryAgain);
        }

        if (returnToMenuButton != null)
        {
            returnToMenuButton.onClick.RemoveListener(ReturnToMenu);
        }

        if (activeSequence != null)
        {
            StopCoroutine(activeSequence);
            activeSequence = null;
        }

        endingStarted = false;
    }

    #endregion

    #region Public API

    public void Play(float finalTimeSeconds, int finalScore)
    {
        Play(finalTimeSeconds, finalScore, false);
    }

    public void Play(float finalTimeSeconds, int finalScore, bool won)
    {
        if (!isActiveAndEnabled || endingStarted) return;

        endingStarted = true;

        if (activeSequence != null)
        {
            StopCoroutine(activeSequence);
        }

        ResetResults();

        resultTitleText.text = won ? "YOU WIN!" : "GAME OVER";
        resultTitleText.color = won ? Color.green : Color.white;

        blackScreen.blocksRaycasts = true;

        activeSequence = StartCoroutine(
            RunSequence(
                Mathf.Max(0f, finalTimeSeconds),
                Mathf.Max(0, finalScore),
                won));
    }

    #endregion

    #region Animation Sequence

    private IEnumerator RunSequence(
        float finalTimeSeconds, int finalScore, bool won)
    {
        if (!won)
        {
            yield return hurtSequence.PlayBounce();
        }

        yield return Fade(blackScreen, 1f, blackFadeDuration);
        yield return Fade(titleTxt, 1f, titleFadeDuration);
        yield return MoveTitleAndRevealResults();
        yield return CountResults(finalTimeSeconds, finalScore);

        results.interactable = true;
        results.blocksRaycasts = true;

        activeSequence = null;
    }

    private IEnumerator Fade(
        CanvasGroup group, float targetAlpha, float duration)
    {
        float startAlpha = group.alpha;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float progress = Interpolate.GetLerpTime(
                elapsed, duration);

            float easedProgress = Ease.InOutQuadratic(progress);

            group.alpha = Interpolate.Lerp(
                startAlpha, targetAlpha, easedProgress);

            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }

        group.alpha = targetAlpha;
    }

    private IEnumerator MoveTitleAndRevealResults()
    {
        float elapsed = 0f;

        while (elapsed < titleMoveDuration)
        {
            float progress = Interpolate.GetLerpTime(
                elapsed, titleMoveDuration);

            float movementProgress = Ease.OutCubic(progress);

            titleTransform.anchoredPosition = Vector2.Lerp(
                titleStartPosition,
                titleTargetPosition,
                movementProgress);

            float fadeProgress = Mathf.Clamp01(
                (progress - resultsFadeStart) /
                (1f - resultsFadeStart));

            results.alpha = Ease.InOutQuadratic(fadeProgress);

            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }

        titleTransform.anchoredPosition = titleTargetPosition;
        results.alpha = 1f;
    }

    private IEnumerator CountResults(
        float finalTimeSeconds, int finalScore)
    {
        float elapsed = 0f;

        while (elapsed < countDuration)
        {
            float progress = Interpolate.GetLerpTime(
                elapsed, countDuration);

            float easedProgress = Ease.OutCubic(progress);

            float displayedTime = Interpolate.Lerp(
                0f, finalTimeSeconds, easedProgress);

            int displayedScore = Mathf.RoundToInt(
                Interpolate.Lerp(0f, finalScore, easedProgress));

            DisplayValues(displayedTime, displayedScore);

            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }

        DisplayValues(finalTimeSeconds, finalScore);
    }

    #endregion

    #region Display

    private void ResetResults()
    {
        titleTransform.anchoredPosition = titleStartPosition;

        titleTxt.alpha = 0f;
        titleTxt.interactable = false;
        titleTxt.blocksRaycasts = false;

        results.alpha = 0f;
        results.interactable = false;
        results.blocksRaycasts = false;

        DisplayValues(0f, 0);
    }

    private void DisplayValues(float timeSeconds, int score)
    {
        long totalHundredths =
            (long)System.Math.Floor((double)timeSeconds * 100d);

        long hours = totalHundredths / 360000;
        long minutes = totalHundredths / 6000 % 60;
        long seconds = totalHundredths / 100 % 60;
        long hundredths = totalHundredths % 100;

        timeRecordedText.text =
            $"{hours:00}:{minutes:00}:{seconds:00}.{hundredths:00}";

        pointsRecordedText.text = score.ToString("D9");
    }

    #endregion

    private void TryAgain()
    {
        SFXHandler.Instance?.PlayMenuClick();
        results.interactable = false;

        string scenePath = SceneManager.GetActiveScene().path;

        CollisionManager.Instance.ClearColliders();

    #if UNITY_EDITOR
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
            scenePath,
            new LoadSceneParameters(LoadSceneMode.Single));
    #else
        SceneManager.LoadScene(scenePath, LoadSceneMode.Single);
    #endif
    }

    private void ReturnToMenu()
    {
        SFXHandler.Instance?.PlayMenuClick();
        results.interactable = false;
        CollisionManager.Instance.ClearColliders();
        SceneManager.LoadScene("Main Menu", LoadSceneMode.Single);
    }
}