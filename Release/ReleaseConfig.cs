/// <summary>
/// Release settings in one place (Assignment 14-15).
///
/// AD UNIT IDs: these are Google's official TEST IDs. Using real ad unit IDs for testing is forbidden
/// (AdMob can ban the account, and the assignment says "Not accepted"). Real IDs go here only after review,
/// right before publishing — and never while testing.
/// https://developers.google.com/admob/android/test-ads
///
/// The ADMOB APP ID (test: ca-app-pub-3940256099942544~3347511713) goes in the editor:
/// Assets > Google Mobile Ads > Settings (or the menu Samurai > Release > Set AdMob TEST App ID).
/// </summary>
public static class ReleaseConfig
{
    // ---------------------------------------------------------------- store / build

    /// <summary>Package name in Google Play. CHANGE "yourname" to your own (latin letters, no spaces). It cannot be changed after publishing.</summary>
    public const string ApplicationId = "com.lex77153.samuraidemongate";

    public const string ProductName = "Samurai Demon Gate";

    /// <summary>Public privacy policy page (docs/privacy-policy.html on GitHub Pages). CHANGE to your URL.</summary>
    public const string PrivacyPolicyUrl = "https://lex77153.github.io/Privacy-Policy/";

    // ---------------------------------------------------------------- ads (Google TEST IDs)

    public const string AdMobAppIdAndroidTest = "ca-app-pub-3940256099942544~3347511713";
    public const string AdMobAppIdIosTest = "ca-app-pub-3940256099942544~1458002511";

#if UNITY_IOS
    public const string BannerId = "ca-app-pub-3940256099942544/2934735716";
    public const string InterstitialId = "ca-app-pub-3940256099942544/4411468910";
    public const string RewardedId = "ca-app-pub-3940256099942544/1712485313";
#else
    public const string BannerId = "ca-app-pub-3940256099942544/6300978111";
    public const string InterstitialId = "ca-app-pub-3940256099942544/1033173712";
    public const string RewardedId = "ca-app-pub-3940256099942544/5224354917";
#endif

    /// <summary>Prefix of every Google test ID: the readiness check uses it to make sure no real ID slipped in.</summary>
    public const string GoogleTestPublisher = "ca-app-pub-3940256099942544";

    /// <summary>Interstitials: only between levels and at least this many seconds apart (also after app start).</summary>
    public const float InterstitialMinSeconds = 180f;

    /// <summary>Rewarded ad in the pause menu: this many extra hearts for the current level (once per level).</summary>
    public const int RewardedBonusHearts = 1;

    /// <summary>If an ad fails to load, try again after this many seconds.</summary>
    public const float AdRetrySeconds = 30f;
}
