using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;


public class WeakBuff : BaseBuff
{
    public WeakBuff(BuffConfig config, int stacks) : base(config, stacks)
    {
    }
    public override void OnBeforeDealDamage(CharacterBase owner, ref int damage)
    {
        if (Stacks <= 0) return;
        // 虚弱是 TurnBased：层数只表示剩余回合，减伤固定为 Config.Value。
        // 用整数运算避免 0.75f 这类浮点精度让 4 点伤害被 floor 成 3。
        int reductionPercent = Math.Clamp(Config.Value, 0, 100);
        damage = damage * (100 - reductionPercent) / 100;
        base.OnBeforeDealDamage(owner, ref damage);
    }
}
