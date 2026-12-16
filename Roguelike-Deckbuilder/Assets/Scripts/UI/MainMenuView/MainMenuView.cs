using LitFramework;
using LitFramework.Asset;
using LitFramework.FSM.Procedure;
using LitFramework.UI.Core.Service;
using LitFramework.UI.Core.Window;
using UnityEngine;

public partial class MainMenuView : UIWindow
{
    public event System.Action OnClickNewGame;
    public event System.Action OnClickContinue;

    void OnEnable()
    {
        SubscribeEvents();
        SetupButtonHoverEffects();
    }
    void OnDisable()
    {
        UnsubscribeEvents();
    }

    private void SetupButtonHoverEffects()
    {
        AddHoverEffect(b_NewGameButton);
        AddHoverEffect(b_ContinueButton);
        AddHoverEffect(b_SettingButton);
        AddHoverEffect(b_QuitButton);
    }

    private static void AddHoverEffect(UnityEngine.UI.Button button)
    {
        if (button == null) return;
        if (button.GetComponent<ButtonHoverScale>() == null)
            button.gameObject.AddComponent<ButtonHoverScale>();
    }
    private void SubscribeEvents()
    {
        b_NewGameButton.onClick.AddListener(() => OnClickNewGame?.Invoke());
        b_ContinueButton.onClick.AddListener(() => OnClickContinue?.Invoke());
    }
    private void UnsubscribeEvents()
    {
        b_NewGameButton.onClick.RemoveAllListeners();
        b_ContinueButton.onClick.RemoveAllListeners();
    }

    public void ShowContinue(bool show)
    {
        b_ContinueButton.gameObject.SetActive(show);
    }
}
