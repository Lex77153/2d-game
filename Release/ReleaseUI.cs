using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Release additions to the existing UI (built at runtime on top of the baked MobileUI, like MenuScreens does):
///  * pause menu: button "SETTINGS" (the same settings window as in the main menu: volume, language, effects…);
///  * pause menu: button "+1 HEART (AD)" — rewarded ad; the bonus is given only in the reward callback, once per level;
///  * privacy policy: opens ReleaseConfig.PrivacyPolicyUrl (button in Settings, see MenuScreens).
/// </summary>
public static class ReleaseUI
{
    static readonly Vector2 C = new Vector2(0.5f, 0.5f);

    static bool bonusUsedThisLevel;
    static Button rewardButton;
    static TextMeshProUGUI rewardLabel;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        bonusUsedThisLevel = false;
        rewardButton = null;
        rewardLabel = null;
    }

    /// <summary>GameBootstrap: every scene load (restart included) gives a new chance for the bonus.</summary>
    public static void OnSceneLoaded()
    {
        bonusUsedThisLevel = false;
        rewardButton = null;
        rewardLabel = null;
    }

    // ================================================================ pause menu: rewarded ad

    /// <summary>
    /// Pause window (PauseOverlay/Window, baked in every level): PAUSED, RESUME, SETTINGS, RESTART, MAIN MENU, +1 HEART (AD).
    /// </summary>
    public static void InstallPauseMenu()
    {
        MobileUIRoot ui = Object.FindFirstObjectByType<MobileUIRoot>();
        if (ui == null) return;
        Transform pause = UIKit.FindDeep(ui.transform, "PauseOverlay");
        if (pause == null) return;
        RectTransform window = UIKit.FindDeep(pause, "Window") as RectTransform;
        if (window == null || UIKit.FindDeep(window, "RewardButton") != null) return;

        // taller window: title + 5 buttons (sizes in Canvas units 1920x1080, buttons stay >= 120 high)
        window.sizeDelta = new Vector2(780f, 1010f);
        Move(window, "Title", new Vector2(0f, 420f), new Vector2(700f, 120f));
        Move(window, "ResumeButton", new Vector2(0f, 275f), new Vector2(580f, 130f));
        Move(window, "RestartButton", new Vector2(0f, -15f), new Vector2(580f, 130f));
        Move(window, "MenuButton", new Vector2(0f, -160f), new Vector2(580f, 130f));

        // SETTINGS: открывает то же окно настроек, что и в главном меню (поверх паузы)
        RectTransform sr = UIKit.NewRect("SettingsButton", window);
        UIKit.Place(sr, C, C, new Vector2(0f, 130f), new Vector2(580f, 130f));
        UIKit.AddButton(sr, "btn_dark", "btn_dark_down", true);
        sr.gameObject.AddComponent<UIAction>().kind = UIAction.Kind.Settings;
        RectTransform st = UIKit.NewRect("Label", sr);
        UIKit.Stretch(st);
        TextMeshProUGUI stText = UIKit.AddText(st, "SETTINGS", 72f, UIKit.Cream, TextAlignmentOptions.Center);
        Loc.Bind(stText, "SETTINGS");
        stText.enableAutoSizing = true;
        stText.fontSizeMin = 30f;
        stText.fontSizeMax = 72f;

        RectTransform r = UIKit.NewRect("RewardButton", window);
        UIKit.Place(r, C, C, new Vector2(0f, -320f), new Vector2(620f, 140f));
        rewardButton = UIKit.AddButton(r, "btn_orange", "btn_orange_down", true);
        rewardButton.onClick.AddListener(OnRewardClicked);

        RectTransform icon = UIKit.NewRect("Icon", r);
        UIKit.Place(icon, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(90f, 86f));
        UIKit.AddImage(icon, UIKit.Spr("heart_full"), Color.white, false, false);

        RectTransform t = UIKit.NewRect("Label", r);
        UIKit.Stretch(t);
        t.offsetMin = new Vector2(120f, 10f);
        t.offsetMax = new Vector2(-20f, -10f);
        rewardLabel = UIKit.AddText(t, "", 54f, UIKit.Cream, TextAlignmentOptions.Center);
        rewardLabel.enableAutoSizing = true;
        rewardLabel.fontSizeMin = 26f;
        rewardLabel.fontSizeMax = 54f;
        RefreshRewardButton();
    }

    static void Move(RectTransform window, string name, Vector2 pos, Vector2 size)
    {
        RectTransform r = UIKit.FindDeep(window, name) as RectTransform;
        if (r == null) return;
        r.anchoredPosition = pos;
        r.sizeDelta = size;
    }

    static void RefreshRewardButton()
    {
        if (rewardLabel != null) Loc.Bind(rewardLabel, bonusUsedThisLevel ? "BONUS RECEIVED" : "+1 HEART (AD)");
        if (rewardButton != null)
        {
            rewardButton.interactable = !bonusUsedThisLevel;
            Image img = rewardButton.GetComponent<Image>();
            if (img != null) img.color = bonusUsedThisLevel ? new Color(0.6f, 0.6f, 0.66f, 1f) : Color.white;
        }
    }

    static void OnRewardClicked()
    {
        GameFlow.Click();
        if (bonusUsedThisLevel) return;

        PlayerController player = FindPlayer();
        if (player == null || player.IsDead) return;

        if (!Ads.RewardedReady)
        {
            MenuScreens.ShowNotice("AD IS NOT READY YET - TRY AGAIN SOON", 2.5f);
            return;
        }

        Ads.ShowRewarded(
            () =>
            {
                // reward callback: the user watched the ad to the end — only here the bonus is given
                bonusUsedThisLevel = true;
                PlayerController p = FindPlayer();
                if (p != null) p.GrantBonusHearts(ReleaseConfig.RewardedBonusHearts);
                RefreshRewardButton();
                MenuScreens.ShowNotice("+1 HEART!", 2f);
            },
            earned =>
            {
                if (!earned) MenuScreens.ShowNotice("NO REWARD - THE AD WAS CLOSED EARLY", 2.5f);
            });
    }

    static PlayerController FindPlayer()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        return p != null ? p.GetComponent<PlayerController>() : null;
    }

    // ================================================================ privacy policy

    public static bool PrivacyUrlIsSet
    {
        get { return !ReleaseConfig.PrivacyPolicyUrl.Contains("YOUR-"); }
    }

    public static void OpenPrivacyPolicy()
    {
        if (!PrivacyUrlIsSet)
        {
            MenuScreens.ShowNotice("SET THE PRIVACY POLICY URL IN ReleaseConfig", 3f);
            Debug.LogWarning("ReleaseUI: ReleaseConfig.PrivacyPolicyUrl is still a placeholder.");
            return;
        }
        Application.OpenURL(ReleaseConfig.PrivacyPolicyUrl);
    }
}
