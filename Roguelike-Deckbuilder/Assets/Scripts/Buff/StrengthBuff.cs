using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

public class StrengthBuff : BaseBuff
{
    public StrengthBuff(BuffConfig config, int stacks) : base(config, stacks)
    {

    }

    public override void OnBeforeDealDamage(CharacterBase owner, ref int damage)
    {
        // 力量是 Permanent：层数累加强度，每层增加 Config.Value（当前为 1）
        damage += Stacks * Config.Value;
        base.OnBeforeDealDamage(owner, ref damage);
    }
}