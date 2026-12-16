using UnityEngine;

public class VulnerableBuff : BaseBuff
{
    public VulnerableBuff(BuffConfig config, int stacks)
        : base(config, stacks) { }

    public override void OnBeforeTakeDamage(CharacterBase owner, ref int damage)
    {
        float extra = owner.ExtraVulnerableBonus;  // 额外易伤
        // 易伤是 TurnBased：层数只表示剩余回合，数值固定为每层配置的百分比
        float multiplier = 1f + (Config.Value * 0.01f) + extra;
        damage = Mathf.RoundToInt(damage * multiplier);
    }

}

