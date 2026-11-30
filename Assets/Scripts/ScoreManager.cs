using System;
using UnityEngine;

public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance { get; private set; }

    public int Score { get; private set; }
    public event Action<int> ScoreChanged;

    public const int MaxScore = 999_999_999;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void AddScore(int amount)
    {
        if (amount < 0) return;

        Score += Mathf.Min(amount, MaxScore - Score);
        ScoreChanged?.Invoke(Score);
    }

    public void RemoveScore(int amount)
    {
        if (amount < 0) return;

        Score = Mathf.Max(0, Score - amount);
        ScoreChanged?.Invoke(Score);
    }

    public void ResetScore()
    {
        Score = 0;
        ScoreChanged?.Invoke(Score);
    }
}