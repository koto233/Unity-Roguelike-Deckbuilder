using System;

/// <summary>
/// 敌人一次行动中的单个效果（手动维护，不属于 excel2json 自动生成的单表类）。
/// 参数按 Type 填写：
/// Damage：Amount=每段基础伤害，Hits=段数，Target=Player/Self
/// ApplyBuff：BuffId=BuffConfig.Id，Stacks=层数，Target=Player/Self
/// AddCardToDiscard：CardId=CardConfig.Id，Count=张数
/// Sleep：无参数，仅用于意图显示，执行时不做事
/// </summary>
[Serializable]
public class ActionEffectConfig
{
	public EnemyEffectType Type;
	public ActionEffectTarget Target;
	public int Amount;
	public int Hits = 1;
	public int BuffId;
	public int Stacks = 1;
	public int CardId;
	public int Count = 1;
}

public enum EnemyEffectType
{
	Damage,
	ApplyBuff,
	AddCardToDiscard,
	Sleep
}

public enum ActionEffectTarget
{
	Player,
	Self
}
