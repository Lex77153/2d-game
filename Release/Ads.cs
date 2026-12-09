using System;
using System.Collections;
using UnityEngine;

/// <summary>What an ad backend can do. Real AdMob (GoogleAdsBackend) or an on-screen imitation (SimulatedAdsBackend).</summary>
public interface IAdsBackend
{
    void Initialize();
    void ShowBanner();
    void HideBanner();
    bool InterstitialReady { get; }
    void ShowInterstitial(Action onClosed);
    bool RewardedReady { get; }
    /// <summary>onReward is called ONLY from the SDK's user-earned-reward callback. onClosed(earned) when the ad is gone.</summary>
    void ShowRewarded(Action onReward, Action<bool> onClosed);
}

/// <summary>
/// Part A: ads with the rules of the assignment. Game code talks only to this class:
///  * banner — only in menus (GameBootstrap calls OnSceneLoaded: MainMenu → show, any level → hide);
///  * interstitial — only between levels (PortalTransition), at least ReleaseConfig.InterstitialMinSeconds apart;
///  * rewarded — the bonus is given only inside the reward callback (ReleaseUI: +1 heart in the pause menu).
///
/// Backend: if the Google Mobile Ads plugin is imported, the editor script AdsDefineSetter adds the define
/// GOOGLE_MOBILE_ADS and real AdMob test ads are used. Without the plugin the game still compiles and runs,
/// with a clearly marked SIMULATED ad on screen (for the editor only — the proof needs the real plugin).
/// </summary>
public static class Ads
{
    static IAdsBackend backend;
    static float lastInterstitialTime;

    public static bool IsSimulated { get { return backend is SimulatedAdsBackend; } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        backend = null;
        lastInterstitialTime = 0f;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        AdsRunner.Ensure();
#if GOOGLE_MOBILE_ADS
        backend = new GoogleAdsBackend();
#else
        backend = new SimulatedAdsBackend();
        Debug.LogWarning("Ads: Google Mobile Ads plugin not found — using SIMULATED ads. Import the plugin for real test ads (see README).");
#endif
        // the 3-minute rule also counts from app start: no interstitial in the first 3 minutes of play
        lastInterstitialTime = Time.realtimeSinceStartup;
        backend.Initialize();
    }

    static IAdsBackend B
    {
        get
        {
            if (backend == null) Boot();
            return backend;
        }
    }

    // ------------------------------------------------------------ banner: menus only

    public static void OnSceneLoaded(string sceneName)
    {
        if (sceneName == "MainMenu") B.ShowBanner();
        else B.HideBanner();
    }

    public static void HideBanner() { B.HideBanner(); }

    // ------------------------------------------------------------ interstitial: between levels, >= 3 min apart

    public static float SecondsUntilInterstitialAllowed
    {
        get { return Mathf.Max(0f, ReleaseConfig.InterstitialMinSeconds - (Time.realtimeSinceStartup - lastInterstitialTime)); }
    }

    /// <summary>
    /// Called when the player leaves a finished level (portal). Shows an interstitial if 3+ minutes passed since the
    /// last one and an ad is loaded, then calls thenContinue (load the next level). Otherwise continues at once.
    /// </summary>
    public static void ShowInterstitialBetweenLevels(Action thenContinue)
    {
        if (SecondsUntilInterstitialAllowed > 0f || !B.InterstitialReady)
        {
            if (thenContinue != null) thenContinue();
            return;
        }

        lastInterstitialTime = Time.realtimeSinceStartup;
        Time.timeScale = 0f;              // nothing moves behind the ad (the next scene load resets it to 1)
        GameAudio.SetPaused(true);
        bool continued = false;
        B.ShowInterstitial(() =>
        {
            if (continued) return;
            continued = true;
            if (thenContinue != null) thenContinue();
        });
    }

    // ------------------------------------------------------------ rewarded

    public static bool RewardedReady { get { return B.RewardedReady; } }

    public static void ShowRewarded(Action onReward, Action<bool> onClosed)
    {
        if (!B.RewardedReady)
        {
            if (onClosed != null) onClosed(false);
            return;
        }
        B.ShowRewarded(onReward, onClosed);
    }
}
