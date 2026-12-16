using System.Collections;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using LitFramework;
using LitFramework.Asset;
using LitFramework.EventBus;
using LitFramework.UI.Core.Window;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public partial class BuffItem : UIBase, ITooltipDataProvider
{
    private Image _icon;
    private IBuff _buff;
    protected override void Awake()
    {
        base.Awake();
        _icon = GetComponent<Image>();
    }
    public TooltipData GetTooltipData()
    {
        // Tooltip.Show 会用 Value 填充 Description 里的 {0}，这里必须传模板而不是先格式化。
        return new TooltipData
        {
            Description = _buff.Config.Description,
            Value = BuffDescription.GetDisplayValue(_buff.Config, _buff.Stacks)
        };
    }

    public void Init(IBuff buff)
    {
        _buff = buff;
        SetIcon().Forget();
    }
    private async UniTask SetIcon()
    {
        _icon.sprite = await ServiceLocator.Get<IAssetService>().LoadAsync<Sprite>($"Assets/Res/Art/Powers/{_buff.Config.Key}.png");
    }

    public void SetStacks(int stacks)
    {
        b_StackText.SetText(stacks.ToString());
        b_StackText.gameObject.SetActive(stacks > 1);
    }
}
