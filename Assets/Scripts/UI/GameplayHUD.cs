using TMPro;
using UnityEngine;

public class GameplayHUD : MonoBehaviour
{
    #region Inspector

    [Header("Gameplay")]
    [SerializeField] private EnhancedMeshGenerator meshGenerator;
    [SerializeField] private GameManager gameManager;
    [SerializeField] private ScoreManager scoreManager;

    [Header("Text")]
    [SerializeField] private TMP_Text livesTxt;
    [SerializeField] private TMP_Text timerTxt;
    [SerializeField] private TMP_Text scoreTxt;

    #endregion

    #region Lifecycle

    private void Awake()
    {
        if (meshGenerator == null ||
            gameManager == null ||
            livesTxt == null ||
            timerTxt == null)
        {
            Debug.LogError(
                "Assign all GameplayHUD references.", this);

            enabled = false;
        }
    }

    private void OnEnable()
    {
        gameManager.ElapsedTimeChanged += UpdateTimeText;

        UpdateTimeText(gameManager.ElapsedTime);

        if (scoreManager != null && scoreTxt != null)
        {
            scoreManager.ScoreChanged += UpdateScoreText;
            UpdateScoreText(scoreManager.Score);
        }
    }

    private void OnDisable()
    {
        if (scoreManager != null)
            scoreManager.ScoreChanged -= UpdateScoreText;

        if (gameManager != null)
        {
            gameManager.ElapsedTimeChanged -= UpdateTimeText;
        }
    }

    private void LateUpdate()
    {
        if (meshGenerator.Player != null)
        {
            livesTxt.text =
                $"LIVES: {meshGenerator.Player.Health:000}";
        }
    }

    #endregion

    #region Display

    private void UpdateScoreText(int score)
    {
        scoreTxt.text = $"SCORE: {score:000000000}";
    }

    private void UpdateTimeText(float timeSeconds)
    {
        long totalHundredths =
            (long)System.Math.Floor((double)timeSeconds * 100d);

        long hours = totalHundredths / 360000;
        long minutes = totalHundredths / 6000 % 60;
        long seconds = totalHundredths / 100 % 60;
        long hundredths = totalHundredths % 100;

        timerTxt.text =
            $"TIME: {hours:00}:{minutes:00}:{seconds:00}.{hundredths:00}";
    }

    #endregion
}