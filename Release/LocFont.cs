using UnityEngine;
using TMPro;

/// <summary>
/// Part C: the font must contain the Kazakh letters ә ғ қ ң ө ұ ү һ і.
/// The game uses TextMeshPro's default font Liberation Sans: the static atlas has Latin, the dynamic fallback
/// "LiberationSans SDF - Fallback" is built from LiberationSans.ttf, which contains full Cyrillic + Kazakh.
/// At start we add every character of the translations to the dynamic atlas (no hitch when a new word appears)
/// and check that each Kazakh letter can be drawn. A missing letter is reported loudly in the log.
/// The editor menu Samurai > Release > Check Release Readiness runs the same check.
/// </summary>
public static class LocFont
{
    static bool done;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { done = false; }

    public static void Prewarm()
    {
        if (done) return;
        done = true;
        string missing = Check(true);
        if (missing.Length == 0) Debug.Log("LocFont: Kazakh letters OK (" + Loc.KazakhLetters + ")");
        else Debug.LogError("LocFont: the font cannot draw these letters: " + missing + " — add a font with Kazakh Cyrillic as a TMP fallback.");
    }

    /// <summary>Returns the Kazakh letters that the default TMP font (with fallbacks) cannot draw. Empty = all good.</summary>
    public static string Check(bool prewarmAll)
    {
        TMP_FontAsset main = TMP_Settings.defaultFontAsset;
        if (main == null) return Loc.KazakhLetters;

        if (prewarmAll && main.fallbackFontAssetTable != null)
        {
            string chars = Loc.AllCharacters();
            for (int i = 0; i < main.fallbackFontAssetTable.Count; i++)
            {
                TMP_FontAsset fb = main.fallbackFontAssetTable[i];
                if (fb != null && fb.atlasPopulationMode == AtlasPopulationMode.Dynamic)
                {
                    string notAdded;
                    fb.TryAddCharacters(chars, out notAdded);
                }
            }
        }

        string missing = "";
        foreach (char c in Loc.KazakhLetters)
            if (!main.HasCharacter(c, true, true)) missing += c;
        return missing;
    }
}
