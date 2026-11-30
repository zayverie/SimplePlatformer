using TMPro;
using UnityEngine;

public class FloatingScoreText : MonoBehaviour
{
    private const float Duration = 0.9f;
    private const float Rise = 1f;
    private TextMeshPro label;
    private Camera viewingCamera;
    private Vector3 startPosition;
    private float elapsed;

    public static void Show(int points, Vector3 position, TMP_FontAsset font,
        Camera camera, Transform parent)
    {
        GameObject popup = new GameObject("ScorePopup");
        popup.transform.SetParent(parent, true);
        FloatingScoreText animation = popup.AddComponent<FloatingScoreText>();
        animation.viewingCamera = camera;
        animation.startPosition = position + Vector3.up * 0.35f - camera.transform.forward * 0.25f;
        popup.transform.SetPositionAndRotation(animation.startPosition, camera.transform.rotation);

        animation.label = popup.AddComponent<TextMeshPro>();
        animation.label.font = font;
        animation.label.text = $"+{points}";
        animation.label.fontSize = 6f;
        animation.label.alignment = TextAlignmentOptions.Center;
        animation.label.textWrappingMode = TextWrappingModes.NoWrap;
        animation.label.rectTransform.sizeDelta = new Vector2(8f, 2f);
        animation.label.color = Color.white;
    }

    private void LateUpdate()
    {
        elapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(elapsed / Duration);
        float riseProgress = 1f - Mathf.Pow(1f - progress, 3f);
        transform.position = startPosition + Vector3.up * (Rise * riseProgress);
        if (viewingCamera != null)
            transform.rotation = viewingCamera.transform.rotation;

        label.alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, progress));
        if (progress >= 1f)
            Destroy(gameObject);
    }
}
