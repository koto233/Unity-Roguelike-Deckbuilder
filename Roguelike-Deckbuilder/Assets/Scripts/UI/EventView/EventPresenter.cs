using Cysharp.Threading.Tasks;

public class EventPresenter : BasePresenter<EventView>
{
    public EventPresenter(EventView view) : base(view)
    {
    }

    protected override UniTask OnInitAsync()
    {
        SubscribeEvents();
        return UniTask.CompletedTask;
    }

    private void SubscribeEvents()
    {
    }

    private void UnsubscribeEvents()
    {
    }

    public override void Dispose()
    {
        UnsubscribeEvents();
        base.Dispose();
    }
}
