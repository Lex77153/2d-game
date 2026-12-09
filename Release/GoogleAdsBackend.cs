#if GOOGLE_MOBILE_ADS
using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using UnityEngine;

/// <summary>
/// Real AdMob through the Google Mobile Ads Unity plugin (compiled only when the define GOOGLE_MOBILE_ADS exists;
/// the editor script AdsDefineSetter adds it automatically when the plugin is imported).
/// Only Google TEST ad unit IDs from ReleaseConfig are used.
///
/// Important details:
///  * the SDK raises events on a background thread → every callback is moved to the Unity main thread with
///    MobileAdsEventExecutor.ExecuteInUpdate (Google's recommended way since plugin v10.7), so we may touch GameObjects / UI;
///  * the rewarded bonus is given ONLY in the user-earned-reward callback passed to RewardedAd.Show,
///    never in "ad closed" (closing early must not give a reward);
///  * every full-screen ad is used once: after it closes we Destroy() it and load the next one.
/// </summary>
public sealed class GoogleAdsBackend : IAdsBackend
{
    bool initialized;
    bool bannerWanted;
    BannerView banner;
    InterstitialAd interstitial;
    RewardedAd rewarded;
    bool interstitialLoading;
    bool rewardedLoading;

    /// <summary>SDK callbacks arrive on a background thread: run the action on the Unity main thread.</summary>
    static void OnMain(Action action)
    {
        MobileAdsEventExecutor.ExecuteInUpdate(action);
    }

    public void Initialize()
    {
        // must be called on the main thread (Ads.Boot runs there)
        MobileAds.Initialize(status => OnMain(() =>
        {
            initialized = true;
            Debug.Log("Ads: Google Mobile Ads initialized (TEST ad units).");
            LoadInterstitial();
            LoadRewarded();
            if (bannerWanted) CreateBanner();
        }));
    }

    // ------------------------------------------------------------ banner (menus only)

    public void ShowBanner()
    {
        bannerWanted = true;
        if (!initialized) return;          // will be created right after initialization
        if (banner == null) CreateBanner();
        else banner.Show();
    }

    public void HideBanner()
    {
        bannerWanted = false;
        if (banner != null) banner.Hide();
    }

    void CreateBanner()
    {
        if (banner != null) return;
        banner = new BannerView(ReleaseConfig.BannerId, AdSize.Banner, AdPosition.Bottom);
        banner.OnBannerAdLoaded += () => OnMain(() =>
        {
            // a banner shows itself when loaded — if the player already left the menu, hide it again
            if (!bannerWanted && banner != null) banner.Hide();
        });
        banner.OnBannerAdLoadFailed += (LoadAdError error) => OnMain(() =>
        {
            Debug.LogWarning("Ads: banner failed to load: " + error.GetMessage());
            if (banner != null) banner.Destroy();
            banner = null;
            AdsRunner.After(ReleaseConfig.AdRetrySeconds, () => { if (bannerWanted && initialized) CreateBanner(); });
        });
        banner.LoadAd(new AdRequest());
        if (!bannerWanted) banner.Hide();
    }

    // ------------------------------------------------------------ interstitial

    public bool InterstitialReady { get { return interstitial != null && interstitial.CanShowAd(); } }

    void LoadInterstitial()
    {
        if (interstitialLoading || interstitial != null) return;
        interstitialLoading = true;
        InterstitialAd.Load(ReleaseConfig.InterstitialId, new AdRequest(), (InterstitialAd ad, LoadAdError error) => OnMain(() =>
        {
            interstitialLoading = false;
            if (error != null || ad == null)
            {
                Debug.LogWarning("Ads: interstitial failed to load: " + (error != null ? error.GetMessage() : "null ad"));
                AdsRunner.After(ReleaseConfig.AdRetrySeconds, LoadInterstitial);
                return;
            }
            interstitial = ad;
        }));
    }

    public void ShowInterstitial(Action onClosed)
    {
        InterstitialAd ad = interstitial;
        interstitial = null;
        if (ad == null || !ad.CanShowAd())
        {
            LoadInterstitial();
            if (onClosed != null) onClosed();
            return;
        }

        bool done = false;
        Action finish = () =>
        {
            if (done) return;
            done = true;
            ad.Destroy();
            LoadInterstitial();
            if (onClosed != null) onClosed();
        };
        ad.OnAdFullScreenContentClosed += () => OnMain(finish);
        ad.OnAdFullScreenContentFailed += (AdError error) => OnMain(() =>
        {
            Debug.LogWarning("Ads: interstitial failed to show: " + error.GetMessage());
            finish();
        });
        ad.Show();
    }

    // ------------------------------------------------------------ rewarded

    public bool RewardedReady { get { return rewarded != null && rewarded.CanShowAd(); } }

    void LoadRewarded()
    {
        if (rewardedLoading || rewarded != null) return;
        rewardedLoading = true;
        RewardedAd.Load(ReleaseConfig.RewardedId, new AdRequest(), (RewardedAd ad, LoadAdError error) => OnMain(() =>
        {
            rewardedLoading = false;
            if (error != null || ad == null)
            {
                Debug.LogWarning("Ads: rewarded failed to load: " + (error != null ? error.GetMessage() : "null ad"));
                AdsRunner.After(ReleaseConfig.AdRetrySeconds, LoadRewarded);
                return;
            }
            rewarded = ad;
        }));
    }

    public void ShowRewarded(Action onReward, Action<bool> onClosed)
    {
        RewardedAd ad = rewarded;
        rewarded = null;
        if (ad == null || !ad.CanShowAd())
        {
            LoadRewarded();
            if (onClosed != null) onClosed(false);
            return;
        }

        bool earned = false;
        bool done = false;
        Action finish = () =>
        {
            if (done) return;
            done = true;
            ad.Destroy();
            LoadRewarded();
            // the reward event can arrive a moment after "closed" — wait a little before telling "no reward"
            AdsRunner.After(0.3f, () => { if (onClosed != null) onClosed(earned); });
        };
        ad.OnAdFullScreenContentClosed += () => OnMain(finish);
        ad.OnAdFullScreenContentFailed += (AdError error) => OnMain(() =>
        {
            Debug.LogWarning("Ads: rewarded failed to show: " + error.GetMessage());
            finish();
        });

        ad.Show((Reward reward) => OnMain(() =>
        {
            // THE ONLY PLACE WHERE THE BONUS IS GIVEN: the user watched the ad to the end
            if (earned) return;
            earned = true;
            Debug.Log("Ads: user earned reward (" + reward.Amount + " " + reward.Type + ")");
            if (onReward != null) onReward();
        }));
    }
}
#endif
