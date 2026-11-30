using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

public class CreditsAutoScroll : MonoBehaviour, IBeginDragHandler, IEndDragHandler, IScrollHandler
{
    [SerializeField] private UnityEngine.UI.ScrollRect scrollRect;
    [Min(0f)] [SerializeField] private float scrollSpeed = 70f;
    [Min(0f)] [SerializeField] private float startDelay = 2f;
    [Min(0f)] [SerializeField] private float resumeDelay = 1.25f;

    private bool dragging;
    private bool holdingScrollbar;
    private bool ready;
    private float resumeAt;
    private RectTransform scrollbarRect;
    private Camera uiCamera;

    private void Awake()
    {
        if (scrollRect == null || scrollRect.content == null || scrollRect.viewport == null)
        {
            Debug.LogError("Assign the credits ScrollRect, Content, and Viewport.", this);
            enabled = false;
            return;
        }

        if (scrollRect.verticalScrollbar != null)
            scrollbarRect = scrollRect.verticalScrollbar.transform as RectTransform;

        Canvas canvas = GetComponentInParent<Canvas>();
        uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
    }

    private void OnEnable()
    {
        ready = false;
        dragging = false;
        holdingScrollbar = false;
        StartCoroutine(ResetToTop());
    }

    private IEnumerator ResetToTop()
    {
        // Let the text and its layout components enable before measuring their preferred height.
        yield return null;
        Canvas.ForceUpdateCanvases();
        UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(scrollRect.content);
        scrollRect.StopMovement();
        scrollRect.verticalNormalizedPosition = 1f;
        resumeAt = Time.unscaledTime + startDelay;
        ready = true;
    }

    private void Update()
    {
        if (!ready) return;

        // The scrollbar consumes its own pointer events, so track a held mouse press separately.
        if (!Input.GetMouseButton(0))
            holdingScrollbar = false;
        else if (scrollbarRect != null && RectTransformUtility.RectangleContainsScreenPoint(
            scrollbarRect, Input.mousePosition, uiCamera))
            holdingScrollbar = true;

        if (dragging || holdingScrollbar)
        {
            resumeAt = Time.unscaledTime + resumeDelay;
            return;
        }

        if (Time.unscaledTime < resumeAt) return;

        float scrollDistance = scrollRect.content.rect.height - scrollRect.viewport.rect.height;
        if (scrollDistance <= 0f) return;

        scrollRect.StopMovement();
        scrollRect.verticalNormalizedPosition = Mathf.Max(0f,
            scrollRect.verticalNormalizedPosition - scrollSpeed * Time.unscaledDeltaTime / scrollDistance);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
            dragging = true;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        dragging = false;
        resumeAt = Time.unscaledTime + resumeDelay;
    }

    public void OnScroll(PointerEventData eventData)
    {
        resumeAt = Time.unscaledTime + resumeDelay;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        ready = false;
        dragging = false;
        holdingScrollbar = false;
    }
}
