using LitFramework.EventBus;

/// <summary>
/// 敌人选定本回合的 Action 后发布。Intent 的显示内容由 BattlePresenter 根据
/// ActionConfig.Effects 和双方当前 Buff 实时生成，事件本身不再携带预览数据。
/// </summary>
public struct IntentEvent : IEvent
{
    public int InstanceId;
    public int ActionId;
}
