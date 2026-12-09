using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Imitation of ads for the editor (or a build without the Google Mobile Ads plugin): the same flow as AdMob
/// — banner bar, interstitial with a close button, rewarded with a countdown — so the game logic can be tested
/// without a phone. Every screen is clearly marked SIMULATED. For the real proof import the plugin (README).
/// </summary>
public sealed class SimulatedAdsBackend : IAdsBackend
{
    GameObject bannerRoot;
    bool bannerWanted;
    bool showing;

    public void Initialize() { }

    // ------------------------------------------------------------ banner

    public void ShowBanner()
    {
        bannerWanted = true;
        if (bannerRoot == null) bannerRoot = BuildBanner();
        bannerRoot.SetActive(true);
    }

    public void HideBanner()
    {
        bannerWanted = false;
        if (bannerRoot != null) bannerRoot.SetActive(false);
    }

    GameObject BuildBanner()
    {
        RectTransform canvas = CreateCanvas("SimBannerCanvas", 115, false);
        UnityEngine.Object.DontDestroyOnLoad(canvas.gameObject);
        RectTransform bar = UIKit.NewRect("Banner", canvas);
        UIKit.Place(bar, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(900f, 130f));
        UIKit.AddImage(bar, UIKit.Spr("white"), new Color(0.95f, 0.95f, 0.95f, 0.95f), false, false);
        RectTransform t = UIKit.NewRect("Text", bar);
        UIKit.Stretch(t);
        UIKit.AddText(t, "Test Ad - banner (SIMULATED)", 40f, new Color(0.15f, 0.15f, 0.15f, 1f), TextAlignmentOptions.Center);
        canvas.gameObject.SetActive(bannerWanted);
        return canvas.gameObject;
    }

    // ------------------------------------------------------------ interstitial

    public bool InterstitialReady { get { return !showing; } }

    public void ShowInterstitial(Action onClosed)
    {
        showing = true;
        bool bannerWasOn = bannerRoot != null && bannerRoot.activeSelf;
        if (bannerRoot != null) bannerRoot.SetActive(false);

        RectTransform canvas = CreateCanvas("SimInterstitial", 130, true);
        Label(canvas, "TEST INTERSTITIAL\n<size=50%>(SIMULATED - import Google Mobile Ads for a real test ad)</size>", 90f, new Vector2(0f, 120f));
        Button close = CloseButton(canvas, "CLOSE  X");
        close.gameObject.SetActive(false);
        AdsRunner.After(1.5f, () => { if (close != null) close.gameObject.SetActive(true); });
        close.onClick.AddListener(() =>
        {
            UnityEngine.Object.Destroy(canvas.gameObject);
            showing = false;
            if (bannerWasOn && bannerWanted && bannerRoot != null) bannerRoot.SetActive(true);
            if (onClosed != null) onClosed();
        });
    }

    // ------------------------------------------------------------ rewarded

    public bool RewardedReady { get { return !showing; } }

    public void ShowRewarded(Action onReward, Action<bool> onClosed)
    {
        showing = true;
        RectTransform canvas = CreateCanvas("SimRewarded", 130, true);
        TextMeshProUGUI text = Label(canvas, "", 80f, new Vector2(0f, 120f));
        Button close = CloseButton(canvas, "X");
        bool earned = false;
        bool closed = false;

        AdsRunner.Ensure().StartCoroutine(Countdown(text, () => closed, () =>
        {
            // the same moment as the SDK's user-earned-reward callback
            earned = true;
            if (onReward != null) onReward();
        }));

        close.onClick.AddListener(() =>
        {
            if (closed) return;
            closed = true;
            UnityEngine.Object.Destroy(canvas.gameObject);
            showing = false;
            AdsRunner.After(0.3f, () => { if (onClosed != null) onClosed(earned); });
        });
    }

    IEnumerator Countdown(TextMeshProUGUI text, Func<bool> isClosed, Action reward)
    {
        const float duration = 5f;
        float left = duration;
        while (left > 0f)
        {
            if (isClosed()) yield break;                    // closed early: no reward
            if (text != null) text.text = "TEST REWARDED AD\n<size=50%>(SIMULATED) reward in " + Mathf.CeilToInt(left) + " s</size>";
            left -= Time.unscaledDeltaTime;
            yield return null;
        }
        if (isClosed()) yield break;
        if (text != null) text.text = "TEST REWARDED AD\n<size=50%>(SIMULATED) reward earned - close the ad</size>";
        reward();
    }

    // ------------------------------------------------------------ helpers

    static RectTransform CreateCanvas(string name, int order, bool fullscreen)
    {
        UIKit.EnsureEventSystem();
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.layer = LayerMask.NameToLayer("UI");
        Canvas c = go.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = order;
        CanvasScaler s = go.GetComponent<CanvasScaler>();
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution = new Vector2(1920f, 1080f);
        s.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        s.matchWidthOrHeight = 1f;
        if (fullscreen)
        {
            UnityEngine.Object.DontDestroyOnLoad(go);   // survives the scene load that follows an interstitial
            RectTransform bg = UIKit.NewRect("Background", go.transform);
            UIKit.Stretch(bg);
            UIKit.AddImage(bg, UIKit.Spr("white"), new Color(0.1f, 0.1f, 0.12f, 1f), false, true);
        }
        return go.GetComponent<RectTransform>();
    }

    static TextMeshProUGUI Label(RectTransform parent, string text, float size, Vector2 pos)
    {
        RectTransform r = UIKit.NewRect("Text", parent);
        UIKit.Place(r, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(1700f, 500f));
        return UIKit.AddText(r, text, size, Color.white, TextAlignmentOptions.Center);
    }

    static Button CloseButton(RectTransform parent, string label)
    {
        RectTransform r = UIKit.NewRect("Close", parent);
        UIKit.Place(r, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -40f), new Vector2(label.Length > 2 ? 420f : 160f, 140f));
        Button b = UIKit.AddButton(r, "btn_dark", "btn_dark_down", true);
        RectTransform t = UIKit.NewRect("Label", r);
        UIKit.Stretch(t);
        UIKit.AddText(t, label, 60f, UIKit.Cream, TextAlignmentOptions.Center);
        return b;
    }
}
