using System.Collections.Generic;
using System.Linq;
using LitFramework;
using LitFramework.Config;
using LitFramework.EventBus;
using LitFramework.UI.Core.Service;
using UnityEngine;

public class Enemy : CharacterBase
{
    public Enemy(EnemyConfig config, IEnemyAI ai) : base(config.MaxHp)
    {
        Config = config;
        AI = ai;
    }
    public EnemyConfig Config { get; private set; }
    /// <summary>本回合已经选定的 ActionId；-1 表示尚未决定。</summary>
    public int CurrentActionId { get; private set; } = -1;
    public IEnemyAI AI { get; private set; }
    public override EntityType EntityType => EntityType.Enemy;

    public void DetermineAction()
    {
        CurrentActionId = AI.DecideAction(this);
        if (CurrentActionId < 0) return;
        EventBus<IntentEvent>.Publish(new IntentEvent { InstanceId = InstanceId, ActionId = CurrentActionId });
    }

    /// <summary>
    /// 执行本回合选定的 Action。效果来自 ActionConfig.Effects，不再按 Intent 类型分发专用执行类。
    /// </summary>
    public void ExecuteCurrentAction()
    {
        var configService = ServiceLocator.Get<IConfigService>();
        var action = configService.GetTable<ActionConfig>().Get(CurrentActionId);
        if (action == null)
        {
            Debug.LogError($"敌人 {Config.Name} 未找到 ActionConfig：{CurrentActionId}");
            return;
        }

        if (action.Effects == null) return;
        var executor = ServiceLocator.Get<EffectExecutor>();
        foreach (var effect in action.Effects)
        {
            if (effect == null) continue;
            ExecuteEffect(effect, executor, configService);
        }
    }

    private void ExecuteEffect(ActionEffectConfig effect, EffectExecutor executor, IConfigService configService)
    {
        switch (effect.Type)
        {
            case EnemyEffectType.Damage:
            {
                int hits = Mathf.Max(1, effect.Hits);
                for (int i = 0; i < hits; i++)
                {
                    if (effect.Target == ActionEffectTarget.Self)
                        executor.Damage(effect.Amount, this, this);
                    else
                        executor.Damage(effect.Amount, EntityType.Enemy, EntityType.Player, InstanceId);
                }
                break;
            }
            case EnemyEffectType.ApplyBuff:
            {
                var buffConfig = configService.GetTable<BuffConfig>().Get(effect.BuffId);
                if (buffConfig == null)
                {
                    Debug.LogError($"敌人 {Config.Name} 的 Action {CurrentActionId} 引用了不存在的 BuffId：{effect.BuffId}");
                    break;
                }

                CharacterBase target = effect.Target == ActionEffectTarget.Self
                    ? this
                    : ServiceLocator.Get<BattleController>().Context.Player;
                if (target == null) break;

                int stacks = Mathf.Max(1, effect.Stacks);
                target.BuffManager.ApplyBuff(BuffFactory.Create(effect.BuffId, buffConfig, stacks));
                break;
            }
            case EnemyEffectType.AddCardToDiscard:
            {
                int count = Mathf.Max(1, effect.Count);
                for (int i = 0; i < count; i++)
                    executor.AddStatusCardToDiscardPile(effect.CardId);
                break;
            }
            case EnemyEffectType.Sleep:
                break;
            default:
                Debug.LogError($"敌人 {Config.Name} 的 Action {CurrentActionId} 包含未知效果类型：{effect.Type}");
                break;
        }
    }

    protected override void OnDeath()
    {
        // 敌人死亡只负责发出 DiedEvent；胜负界面统一由 BattleController 处理。
        base.OnDeath();
    }
}
