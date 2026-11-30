using TMPro;
using UnityEngine;

public class BestRecordDisplay : MonoBehaviour
{
    [SerializeField] private GameObject bestRecord;
    [SerializeField] private TMP_Text bestScoreTxt;
    [SerializeField] private TMP_Text bestTimeTxt;

    private void Awake()
    {
        if (bestRecord == null || bestScoreTxt == null || bestTimeTxt == null)
        {
            Debug.LogError("Assign all BestRecordDisplay references.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        bestRecord.SetActive(BestRecords.HasAnyRecord);
        if (!BestRecords.HasAnyRecord) return;

        bestScoreTxt.text = BestRecords.HasBestScore
            ? $"BEST SCORE: {BestRecords.BestScore:000000000}" : "BEST SCORE: ---------";

        if (!BestRecords.HasBestTime)
        {
            bestTimeTxt.text = "BEST TIME: --:--:--.--";
            return;
        }

        long totalHundredths = (long)System.Math.Floor((double)BestRecords.BestTime * 100d);
        long hours = totalHundredths / 360000;
        long minutes = totalHundredths / 6000 % 60;
        long seconds = totalHundredths / 100 % 60;
        long hundredths = totalHundredths % 100;
        bestTimeTxt.text = $"BEST TIME: {hours:00}:{minutes:00}:{seconds:00}.{hundredths:00}";
    }
}
