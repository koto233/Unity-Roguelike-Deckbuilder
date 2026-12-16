using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using LitFramework.Config;
using LitFramework.UI.Core.Service;
using UnityEngine;

public class RestPresenter : BasePresenter<RestView>
{
    private readonly UIService _uiService;
    private readonly RestService _restService;
    private readonly IConfigService _configService;
    private int _selectedId;

    public RestPresenter(
        RestView view,
        UIService uiService,
        RestService restService,
        IConfigService configService) : base(view)
    {
        _uiService = uiService;
        _restService = restService;
        _configService = configService;
    }

    protected override UniTask OnInitAsync()
    {
        SubscribeEvents();
        View.CloseForge();
        return UniTask.CompletedTask;
    }

    private void SubscribeEvents()
    {
        View.OnClickContinue += HandleClickContinue;
        View.OnClickForge += HandleClickForge;
        View.OnClickRest += HandleClickRest;
        View.OnConfirmClicked += OnConfirmUpgrade;
        View.OnCardSelected += OnCardSelected;
    }

    private void UnsubscribeEvents()
    {
        View.OnClickContinue -= HandleClickContinue;
        View.OnClickForge -= HandleClickForge;
        View.OnClickRest -= HandleClickRest;
        View.OnConfirmClicked -= OnConfirmUpgrade;
        View.OnCardSelected -= OnCardSelected;
    }

    private void HandleClickRest()
    {
        _restService.RestoreHp();
        View.ShowContinue();
    }

    private void HandleClickForge()
    {
        InitForge();
        View.OpenForge();
    }

    private void HandleClickContinue()
    {
        _uiService.Close<RestView>();
    }

    public override void Dispose()
    {
        UnsubscribeEvents();
        base.Dispose();
    }

    public void InitForge()
    {
        var upgradeableCards = _restService.GetUpgradeableCards();
        View.CreateUpgradeList(upgradeableCards);
        _selectedId = -1;
    }

    private void OnCardSelected(int id)
    {
        _selectedId = id;
        var config = _configService.GetTable<CardConfig>().Get(id);
        if (config == null) return;

        var targetConfig = _configService.GetTable<CardConfig>().Get(config.UpgradeId);
        if (targetConfig == null) return;

        View.ShowConfirm(CardDisplayData.FromConfig(config), CardDisplayData.FromConfig(targetConfig));
    }

    private void OnConfirmUpgrade()
    {
        if (_selectedId == -1)
        {
            Debug.LogWarning("请先选择一张卡牌");
            return;
        }

        if (!_restService.TryUpgradeCard(_selectedId, out var error))
        {
            Debug.LogWarning(error);
            return;
        }

        View.CloseForge();
        View.ShowContinue();
    }
}
