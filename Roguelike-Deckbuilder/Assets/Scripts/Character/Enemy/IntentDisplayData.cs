using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using LitFramework;
using LitFramework.Asset;
using LitFramework.Config;
using UnityEngine;

/// <summary>
/// 敌人意图的 UI 预览。它不是另一套效果定义：图标、数字和说明都从
/// ActionConfig.Effects 推导，并使用当前双方 Buff 计算实时预览数字。
/// </summary>
public class IntentDisplayData
{
    public string DamageText;
    public string Description;
    public int Value;
    public Sprite Icon;
    public bool IsBuff;

    public static async UniTask<List<IntentDisplayData>> CreateForActionAsync(
        ActionConfig action,
        Enemy attacker,
        Player target)
    {
        var result = new List<IntentDisplayData>();
        if (action?.Effects == null) return result;

        var configService = ServiceLocator.Get<IConfigService>();
        var assetService = ServiceLocator.Get<IAssetService>();

        foreach (var effect in action.Effects)
        {
            if (effect == null) continue;

            switch (effect.Type)
            {
                case EnemyEffectType.Damage:
                {
                    int hits = Math.Max(1, effect.Hits);
                    bool toSelf = effect.Target == ActionEffectTarget.Self;
                    CharacterBase damageTarget = toSelf ? attacker : target;
                    int perHit = EffectExecutor.ApplyDamageModifiers(effect.Amount, attacker, damageTarget);
                    string targetName = toSelf ? "自身" : "玩家";

                    var data = new IntentDisplayData
                    {
                        Value = perHit,
                        IsBuff = false,
                        DamageText = hits > 1 ? $"{hits}X{perHit}" : perHit.ToString(),
                        Description = hits > 1
                            ? $"对{targetName}造成{perHit}X{hits}点伤害"
                            : $"对{targetName}造成{perHit}点伤害"
                    };
                    data.Icon = await LoadIconAsync(assetService, "attack");
                    result.Add(data);
                    break;
                }
                case EnemyEffectType.ApplyBuff:
                {
                    var buffConfig = configService.GetTable<BuffConfig>().Get(effect.BuffId);
                    if (buffConfig == null)
                    {
                        Debug.LogWarning($"Action {action.Id} 引用了不存在的 BuffId：{effect.BuffId}");
                        break;
                    }

                    int stacks = Math.Max(1, effect.Stacks);
                    bool toPlayer = effect.Target == ActionEffectTarget.Player;
                    var data = new IntentDisplayData
                    {
                        Value = stacks,
                        IsBuff = true,
                        Description = $"{(toPlayer ? "对玩家施加" : "自身获得")} {stacks} 层「{buffConfig.Name}」：{BuffDescription.Format(buffConfig, stacks)}"
                    };
                    data.Icon = await LoadIconAsync(assetService, buffConfig.IsDebuff == 1 ? "debuff" : "buff");
                    result.Add(data);
                    break;
                }
                case EnemyEffectType.AddCardToDiscard:
                {
                    int count = Math.Max(1, effect.Count);
                    var cardConfig = configService.GetTable<CardConfig>().Get(effect.CardId);
                    string cardName = cardConfig != null ? cardConfig.Name : $"未知卡牌({effect.CardId})";
                    var data = new IntentDisplayData
                    {
                        Value = count,
                        IsBuff = true,
                        Description = $"往玩家弃牌堆添加 {count} 张「{cardName}」"
                    };
                    data.Icon = await LoadIconAsync(assetService, "status_card");
                    result.Add(data);
                    break;
                }
                case EnemyEffectType.Sleep:
                {
                    var data = new IntentDisplayData
                    {
                        Value = 0,
                        IsBuff = true,
                        Description = "敌人这回合什么都不做。"
                    };
                    data.Icon = await LoadIconAsync(assetService, "sleep");
                    result.Add(data);
                    break;
                }
                default:
                    Debug.LogWarning($"Action {action.Id} 包含未知效果类型：{effect.Type}");
                    break;
            }
        }

        return result;
    }

    private static async UniTask<Sprite> LoadIconAsync(IAssetService assetService, string icon)
    {
        return await assetService.LoadAsync<Sprite>($"Assets/Res/Art/Intents/intent_{icon}.png");
    }
}
