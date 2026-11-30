using UnityEngine;

public static class BestRecords
{
    private const string BestScoreKey = "Records.BestScore";
    private const string BestTimeKey = "Records.BestTimeSeconds";

    public static bool HasBestScore => PlayerPrefs.HasKey(BestScoreKey);
    public static bool HasBestTime => PlayerPrefs.HasKey(BestTimeKey);
    public static bool HasAnyRecord => HasBestScore || HasBestTime;
    public static int BestScore => PlayerPrefs.GetInt(BestScoreKey, 0);
    public static float BestTime => PlayerPrefs.GetFloat(BestTimeKey, 0f);

    /// <summary>Records the highest finished-run score and fastest winning time independently.</summary>
    public static void RecordRun(int score, float timeSeconds, bool won)
    {
        bool changed = false;
        score = Mathf.Max(0, score);

        if (!HasBestScore || score > BestScore)
        {
            PlayerPrefs.SetInt(BestScoreKey, score);
            changed = true;
        }

        if (won && (!HasBestTime || timeSeconds < BestTime))
        {
            PlayerPrefs.SetFloat(BestTimeKey, timeSeconds);
            changed = true;
        }

        if (changed)
            PlayerPrefs.Save();
    }
}
