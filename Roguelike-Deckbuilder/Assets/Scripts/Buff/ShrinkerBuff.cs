using System;
using UnityEngine;

public class ShrinkerBuff : BaseBuff
{

    // private EnemyView _enemyView;
    // private Vector3 _originalScale;

    public ShrinkerBuff(BuffConfig config, int stacks) : base(config, stacks)
    {
        // _enemyView = enemyView;
        // if (_enemyView != null)
        // {
        //     _originalScale = _enemyView.transform.localScale;
        //     ApplyVisualEffect();
        // }
        ApplyVisualEffect();
    }
    public override void OnBeforeDealDamage(CharacterBase owner, ref int damage)
    {
        if (Stacks <= 0) return;
        // 缩小是 Permanent：层数累加强度，每层减少 Config.Value。
        // 用整数运算避免浮点精度误差（例如 10 点伤害减 60% 应为 4，不应被 floor 成 3）。
        int reductionPercent = Math.Min(100, Stacks * Config.Value);
        damage = damage * (100 - reductionPercent) / 100;
        Debug.Log($"ShrinkerBuff: 减少 {reductionPercent}% 伤害，当前伤害为 {damage}");
        base.OnBeforeDealDamage(owner, ref damage);
    }


    private void ApplyVisualEffect()
    {
        // float scale = 1f - 0.15f * Stacks;
        // _enemyView.transform.localScale = _originalScale * Mathf.Max(0.5f, scale);
    }

}