using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using LitFramework.Config;
using LitFramework.UI.Core.Service;

public class DeckPresenter : BasePresenter<DeckView>
{
    private readonly UIService _uiService;
    private readonly PlayerDataService _playerData;
    private readonly IConfigService _configService;

    public DeckPresenter(
        DeckView view,
        UIService uiService,
        PlayerDataService playerData,
        IConfigService configService) : base(view)
    {
        _uiService = uiService;
        _playerData = playerData;
        _configService = configService;
    }

    protected override UniTask OnInitAsync()
    {
        SubscribeEvents();

        var cardTable = _configService.GetTable<CardConfig>();
        var cardDisplayDataList = new List<CardDisplayData>();
        foreach (var cardId in _playerData.DeckCardIds)
        {
            var config = cardTable.Get(cardId);
            if (config != null)
                cardDisplayDataList.Add(CardDisplayData.FromConfig(config));
        }
        View.SpawnCardInList(cardDisplayDataList);
        return UniTask.CompletedTask;
    }

    private void SubscribeEvents()
    {
        View.OnClickBack += ClickBack;
    }

    private void UnsubscribeEvents()
    {
        View.OnClickBack -= ClickBack;
    }

    private void ClickBack()
    {
        _uiService.Close<DeckView>();
    }

    public override void Dispose()
    {
        UnsubscribeEvents();
        base.Dispose();
    }
}
