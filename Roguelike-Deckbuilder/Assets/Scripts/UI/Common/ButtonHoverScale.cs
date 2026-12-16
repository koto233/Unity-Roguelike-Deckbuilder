using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 按钮悬停放大效果：鼠标移入放大，移出恢复。使用 DOTween 做平滑过渡。
/// 挂在 Button 物体上即可（缩放不影响布局组件）。
/// </summary>
public class ButtonHoverScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private float hoverScale = 1.08f;
    [SerializeField] private float duration = 0.12f;
    [SerializeField] private Ease ease = Ease.OutCubic;

    private Vector3 _normalScale;
    private bool _initialized;

    private void Awake()
    {
        CaptureNormalScale();
    }

    private void OnEnable()
    {
        CaptureNormalScale();
        transform.DOKill();
        transform.localScale = _normalScale;
    }

    private void OnDisable()
    {
        transform.DOKill();
        if (_initialized)
            transform.localScale = _normalScale;
    }

    private void CaptureNormalScale()
    {
        if (_initialized) return;
        _normalScale = transform.localScale;
        _initialized = true;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        CaptureNormalScale();
        transform.DOKill();
        transform.DOScale(_normalScale * hoverScale, duration)
            .SetEase(ease)
            .SetUpdate(true)
            .SetTarget(transform);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        transform.DOKill();
        transform.DOScale(_normalScale, duration)
            .SetEase(ease)
            .SetUpdate(true)
            .SetTarget(transform);
    }
}
