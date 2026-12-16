using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BattleInteractionService
{
    public bool IsDragging { get; private set; } = false;
    public HandCard DraggingCard { get; private set; } = null;
    public bool IsInteractionEnabled { get; private set; } = true;

    public void StartDrag(HandCard card)
    {
        if (!IsInteractionEnabled) return;
        IsDragging = true;
        DraggingCard = card;
    }

    public void EndDrag()
    {
        IsDragging = false;
        DraggingCard = null;
    }

    /// <summary>
    /// 玩家回合可以操作手牌；敌人回合、加载或结算时锁住，避免拖牌/出牌。
    /// </summary>
    public void SetInteractionEnabled(bool enabled)
    {
        IsInteractionEnabled = enabled;
        if (!enabled)
        {
            IsDragging = false;
            DraggingCard = null;
        }
    }

    public bool CanInteract()
    {
        return IsInteractionEnabled && !IsDragging;
    }
}
