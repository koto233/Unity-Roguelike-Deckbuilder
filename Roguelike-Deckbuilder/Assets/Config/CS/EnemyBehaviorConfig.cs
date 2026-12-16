using System;

/// <summary>
/// 敌人的行动模式配置（手动维护，不属于 excel2json 自动生成的单表类）。
/// Opening 中的阶段按顺序各执行一次；之后 Loop 中的阶段循环执行。
/// 每个阶段内的多个 ActionId 等概率随机选一个；只有一个时就是确定性行动。
/// </summary>
[Serializable]
public class EnemyBehaviorConfig
{
	public EnemyActionPhase[] Opening;
	public EnemyActionPhase[] Loop;
}

[Serializable]
public class EnemyActionPhase
{
	public int[] ActionIds;
}
