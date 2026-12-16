/// <summary>
/// 敌人行动选择器。实现类只负责决定“本回合用哪个 ActionId”，
/// 伤害、Buff、塞牌等效果由 Enemy 根据 ActionConfig.Effects 统一执行。
/// </summary>
public interface IEnemyAI
{
    int DecideAction(Enemy enemy);
}
