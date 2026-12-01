using System;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    #region Inspector

    [Header("References")]
    [SerializeField] private GameIntroSequence gameIntroSequence;
    [SerializeField] private GameOverSequence gameOverSequence;
    [SerializeField] private ScoreManager scoreManager;

    #endregion

    #region Run State

    public bool IsRunning { get; private set; }
    public bool IsPaused => Time.timeScale == 0f;
    public float ElapsedTime { get; private set; }

    public event Action<float> ElapsedTimeChanged;

    private bool hasStarted;
    private bool hasEnded;

    #endregion

    #region Lifecycle

    private void Awake()
    {
        if (gameIntroSequence == null ||
            gameOverSequence == null ||
            scoreManager == null)
        {
            Debug.LogError(
                "Assign all GameManager references.", this);

            enabled = false;
        }
    }

    private void OnEnable()
    {
        gameIntroSequence.IntroCompleted += StartRun;

        if (gameIntroSequence.IsCompleted)
        {
            StartRun();
        }
    }

    private void OnDisable()
    {
        if (gameIntroSequence != null)
        {
            gameIntroSequence.IntroCompleted -= StartRun;
        }
    }

    private void Update()
    {
        if (!IsRunning || IsPaused) return;

        ElapsedTime += Time.deltaTime;
        ElapsedTimeChanged?.Invoke(ElapsedTime);
    }

    #endregion

    #region Run Control

    public void StartRun()
    {
        if (!isActiveAndEnabled || hasStarted || hasEnded) return;

        hasStarted = true;
        ElapsedTime = 0f;

        scoreManager.ResetScore();

        IsRunning = true;
        ElapsedTimeChanged?.Invoke(ElapsedTime);
    }

    public void LoseGame()
    {
        EndRun(false);
    }

    public void WinGame()
    {
        EndRun(true);
    }

    private void EndRun(bool won)
    {
        if (!IsRunning || hasEnded) return;

        hasEnded = true;
        IsRunning = false;

        BestRecords.RecordRun(scoreManager.Score, ElapsedTime, won);

        gameOverSequence.Play(ElapsedTime, scoreManager.Score, won);
    }

    #endregion
}