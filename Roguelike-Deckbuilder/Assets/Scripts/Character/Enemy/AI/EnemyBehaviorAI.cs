using UnityEngine;

/// <summary>
/// 数据驱动的敌人行动模式：
/// - Opening 中的阶段按顺序各执行一次（仅战斗开始的一段“开场”）；
/// - 开场用完后 Loop 中的阶段循环执行；
/// - 每个阶段内有一个或多个 ActionId，多个时等概率随机选一个。
/// </summary>
public class EnemyBehaviorAI : IEnemyAI
{
    private readonly EnemyBehaviorConfig _behavior;
    private int _openingIndex;
    private int _loopIndex;

    public EnemyBehaviorAI(EnemyBehaviorConfig behavior)
    {
        _behavior = behavior;
    }

    public int DecideAction(Enemy enemy)
    {
        EnemyActionPhase phase = null;
        var opening = _behavior?.Opening;
        if (opening != null && _openingIndex < opening.Length)
        {
            phase = opening[_openingIndex++];
        }
        else
        {
            var loop = _behavior?.Loop;
            if (loop != null && loop.Length > 0)
            {
                phase = loop[_loopIndex];
                _loopIndex = (_loopIndex + 1) % loop.Length;
            }
        }

        if (phase?.ActionIds == null || phase.ActionIds.Length == 0)
        {
            Debug.LogError($"敌人 {enemy?.Config?.Name} 的行为配置为空，或某个阶段没有 ActionIds");
            return -1;
        }

        return phase.ActionIds[Random.Range(0, phase.ActionIds.Length)];
    }
}
