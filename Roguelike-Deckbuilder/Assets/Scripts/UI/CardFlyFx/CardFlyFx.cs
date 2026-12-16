#define UNITASK_DOTWEEN_SUPPORT
using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using LitFramework;
using LitFramework.ObjectPool;
using UnityEngine;

public class CardFlyFx : MonoBehaviour
{
    private Tween _flyTween;
    private Tween _scaleTween;
    private Tween _fadeTween;

    /// <summary>
    /// 飞向目标（弧线轨迹、自动回收）
    /// </summary> 
    public async UniTask FlyToTarget(
        Vector3 startWorldPos,
        Vector3 targetPos,
        Transform flightContainer,  // TopLayerCanvas
        CancellationToken token,
        float duration = 0.4f)
    {
        _flyTween?.Kill();

        transform.SetParent(flightContainer, worldPositionStays: true);
        transform.position = startWorldPos;

        Vector3 delta = targetPos - startWorldPos;
        float arcHeight = Mathf.Min(120f, delta.magnitude * 0.15f);
        Vector3 control = startWorldPos + delta * 0.5f + Vector3.up * arcHeight;

        _flyTween = DOTween.To(t =>
            {
                float u = 1f - t;
                transform.position = u * u * startWorldPos + 2f * u * t * control + t * t * targetPos;
            }, 0f, 1f, duration)
            .SetEase(Ease.InOutQuad);

        try
        {
            await _flyTween.ToUniTask(cancellationToken: token);
            transform.gameObject.SetActive(false);
        }
        finally
        {
            _flyTween?.Kill();
            _flyTween = null;
        }
    }


    private void OnDestroy()
    {
        _flyTween?.Kill();
        _scaleTween?.Kill();
        _fadeTween?.Kill();
    }
}
