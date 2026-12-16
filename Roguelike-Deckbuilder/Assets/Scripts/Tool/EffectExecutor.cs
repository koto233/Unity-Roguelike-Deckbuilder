using System;
using System.Linq;
using LitFramework;
using LitFramework.Config;
using LitFramework.EventBus;

public class EffectExecutor
{
    private PlayerDataService _player;
    private BattleController _battleController;

    public EffectExecutor()
    {
        _player = ServiceLocator.Get<PlayerDataService>();
        _battleController = ServiceLocator.Get<BattleController>();
    }

    public void Heal(int amount, CharacterBase target)
    {
        if (target == null || amount <= 0) return;
        target.BuffManager?.OnBeforeHeal(ref amount);
        target.CurrentHp += amount;
    }
    public void Heal(int amount, EntityType type, int targetId = 0)
    {
        switch (type)
        {
            case EntityType.Player:
                var target = _battleController.Context.Player;
                Heal(amount, target);
                break;
            case EntityType.Enemy:
                Enemy targetEnemy = _battleController.GetEnemy(targetId);
                Heal(amount, targetEnemy);
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
    }
    public void HealGlobalPlayer(int amount)
    {
        _player.CurrentHp += amount;
    }
    public void Damage(int amount, EntityType attackerType, EntityType targetType, int attackerId, int targetId = 0)
    {
        if (amount <= 0) return;
        switch (targetType)
        {
            case EntityType.Player:
                var target = _battleController.Context.Player;
                var attacker = _battleController.GetEnemy(attackerId);
                Damage(amount, attacker, target);
                break;
            case EntityType.Enemy:
                Enemy targetEnemy = _battleController.GetEnemy(targetId);
                var attacker2 = _battleController.Context.Player;
                Damage(amount, attacker2, targetEnemy);
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
    }

    /// <summary>
    /// 只计算攻击方/受击方 Buff 对伤害的修正（力量、虚弱、缩小、易伤等），
    /// 不扣格挡、不改变任何状态，供意图预览和实际伤害共用，保证显示与结算一致。
    /// </summary>
    public static int ApplyDamageModifiers(int amount, CharacterBase attacker, CharacterBase target)
    {
        if (amount <= 0) return 0;
        attacker?.BuffManager.OnBeforeDealDamage(ref amount);
        target?.BuffManager.OnBeforeTakeDamage(ref amount);
        return Math.Max(0, amount);
    }

    public void Damage(int amount, CharacterBase attacker, CharacterBase target)
    {
        if (target == null || amount <= 0) return;
        amount = ApplyDamageModifiers(amount, attacker, target);
        // 计算护盾
        int blockAbsorb = Math.Min(target.Block, amount);
        if (blockAbsorb > 0)
        {
            target.Block -= blockAbsorb;
            amount -= blockAbsorb;
        }
        // 计算伤害
        if (amount > 0)
        {
            target.CurrentHp -= amount;
            UnityEngine.Debug.Log($"{target.EntityType} {target.CurrentHp} take damage {amount}");
        }
        EventBus<FloatingTextEvent>.Publish(new FloatingTextEvent
        {
            Text = amount.ToString(),
            EntityType = target.EntityType,
            EntityId = target.InstanceId
        });
    }
    public void DamageAllEnemies(int amount)
    {
        // 用快照遍历：伤害可能击杀敌人并从 Context.Enemies 中移除
        foreach (var enemy in _battleController.Context.Enemies.ToList())
        {
            if (enemy.CurrentHp <= 0) continue;
            Damage(amount, _battleController.Context.Player, enemy);
        }
    }
    public void DrawCards(int count)
    {
        _battleController.Context.Player.DrawCards(count);
    }
    public void AddStatusCardToDiscardPile(int cardId)
    {
        var config = ServiceLocator.Get<IConfigService>().GetTable<CardConfig>().Get(cardId);
        _battleController.Context.Player.AddCardToDiscardPile(new Card(config));
    }

}