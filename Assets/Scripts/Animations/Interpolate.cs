using UnityEngine;

public static class Interpolate
{
    public static float GetLerpTime(float elapsed, float duration)
    {
        if (duration <= 0f) return 1f;

        return Mathf.Clamp01(elapsed / duration);
    }

    public static float Lerp(float start, float target, float progress)
    {
        return start + (target - start) * Mathf.Clamp01(progress);
    }
}