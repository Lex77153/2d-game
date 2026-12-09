using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using TMPro;

public enum Lang { En = 0, Ru = 1, Kk = 2 }

/// <summary>
/// Part C: the whole UI in Kazakh, Russian and English.
///
/// The key of every phrase is its English text (the game was written in English, so the key is easy to read in code).
///  * Loc.Tr("PLAY")                       → "ОЙНАУ" (kk) / "ИГРАТЬ" (ru) / "PLAY" (en)
///  * Loc.F("BEST SCORE: {0}", 120)        → phrases with numbers
///  * Loc.Bind(text, "PLAY")               → sets the text and remembers the key (LocalizedText), so it re-translates on language change
///  * Loc.ApplyAll()                       → after a scene is built: finds every TextMeshPro text whose text is a known phrase
///                                           (also texts baked into scenes: PLAY, PAUSED, RESUME…) and translates it.
/// The language is saved in save.json (SaveData.language). First start: Russian system language → ru, otherwise en.
/// Font: Liberation Sans (TMP default, dynamic fallback) contains ә ғ қ ң ө ұ ү һ і — LocFont checks it at start.
/// </summary>
public static class Loc
{
    public static event Action Changed;

    static Lang current = Lang.En;
    static bool loaded;
    static Dictionary<string, string[]> table;      // English key → { ru, kk }
    static Dictionary<string, string> reverse;      // any translation → English key

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Changed = null;
        loaded = false;
    }

    public static Lang Current
    {
        get
        {
            EnsureLoaded();
            return current;
        }
    }

    public static string Code(Lang l) { return l == Lang.Ru ? "ru" : (l == Lang.Kk ? "kk" : "en"); }

    /// <summary>Name of a language in that language — buttons in Settings are never translated.</summary>
    public static string NativeName(Lang l) { return l == Lang.Ru ? "РУССКИЙ" : (l == Lang.Kk ? "ҚАЗАҚША" : "ENGLISH"); }

    static void EnsureLoaded()
    {
        if (loaded) return;
        loaded = true;
        BuildTable();
        string saved = SaveSystem.Data.language;
        if (saved == "ru") current = Lang.Ru;
        else if (saved == "kk") current = Lang.Kk;
        else if (saved == "en") current = Lang.En;
        else current = Application.systemLanguage == SystemLanguage.Russian ? Lang.Ru : Lang.En;
    }

    /// <summary>Switch language: save, re-translate everything on screen, notify listeners.</summary>
    public static void Set(Lang l)
    {
        EnsureLoaded();
        current = l;
        SaveSystem.Data.language = Code(l);
        SaveSystem.Save();
        ApplyAll();
        if (Changed != null) Changed();
    }

    public static bool Has(string key)
    {
        EnsureLoaded();
        return key != null && table.ContainsKey(key);
    }

    /// <summary>Translation of an English phrase (unknown phrases are returned as they are).</summary>
    public static string Tr(string key)
    {
        EnsureLoaded();
        if (string.IsNullOrEmpty(key) || current == Lang.En) return key;
        string[] t;
        if (table.TryGetValue(key, out t)) return current == Lang.Ru ? t[0] : t[1];
        return key;
    }

    public static string F(string key, params object[] args)
    {
        return string.Format(Tr(key), args);
    }

    /// <summary>Set a translated text and remember its key, so ApplyAll can re-translate it later.</summary>
    public static void Bind(TMP_Text text, string key)
    {
        if (text == null) return;
        text.text = Tr(key);
        if (!Has(key)) return;
        LocalizedText lt = text.GetComponent<LocalizedText>();
        if (lt == null) lt = text.gameObject.AddComponent<LocalizedText>();
        lt.key = key;
    }

    /// <summary>English key for a text on screen (also when it is already translated), or null if it is not a phrase.</summary>
    public static string KeyFor(string text)
    {
        EnsureLoaded();
        if (string.IsNullOrEmpty(text)) return null;
        if (table.ContainsKey(text)) return text;
        string key;
        if (reverse.TryGetValue(text, out key)) return key;
        if (text.StartsWith("DEFEATED")) return DefeatedKey;   // baked multi-line text in the level scenes
        return null;
    }

    /// <summary>Translate every TextMeshPro text in the loaded scenes (inactive ones too).</summary>
    public static void ApplyAll()
    {
        EnsureLoaded();
        TMP_Text[] all = UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++) Apply(all[i]);
    }

    public static void ApplyTo(GameObject root)
    {
        if (root == null) return;
        TMP_Text[] all = root.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < all.Length; i++) Apply(all[i]);
    }

    static void Apply(TMP_Text t)
    {
        if (t == null) return;
        // the key is taken from what is on screen NOW: if code has replaced the text since the last time
        // ("ENEMIES LEFT: 3", "PORTAL OPEN!"), we follow the new text instead of restoring an old phrase
        string key = KeyFor(t.text);
        if (key == null) return;                            // numbers, scores, live counters: their owner updates them
        LocalizedText lt = t.GetComponent<LocalizedText>();
        if (lt == null) lt = t.gameObject.AddComponent<LocalizedText>();
        lt.key = key;
        t.text = Tr(key);
    }

    /// <summary>All characters used by the translations — LocFont adds them to the font atlas at start.</summary>
    public static string AllCharacters()
    {
        EnsureLoaded();
        HashSet<char> set = new HashSet<char>();
        foreach (KeyValuePair<string, string[]> kv in table)
        {
            foreach (char c in kv.Key) set.Add(c);
            foreach (string s in kv.Value) foreach (char c in s) set.Add(c);
        }
        foreach (char c in NativeName(Lang.Ru) + NativeName(Lang.Kk) + KazakhLetters + "0123456789:/-+%()!?.,") set.Add(c);
        StringBuilder sb = new StringBuilder(set.Count);
        foreach (char c in set) if (!char.IsControl(c)) sb.Append(c);
        return sb.ToString();
    }

    /// <summary>The 9 Kazakh letters that are not in Russian (lower + upper case).</summary>
    public const string KazakhLetters = "әғқңөұүһіӘҒҚҢӨҰҮҺІ";

    public const string DefeatedKey = "DEFEATED\n<size=40%>Restarting...</size>";

    // ================================================================ phrases: English → { Russian, Kazakh }

    static void Add(string en, string ru, string kk) { table[en] = new[] { ru, kk }; }

    static void BuildTable()
    {
        table = new Dictionary<string, string[]>();

        // main menu
        Add("SAMURAI", "САМУРАЙ", "САМУРАЙ");
        Add("DEMON GATE", "ВРАТА ДЕМОНА", "ЖЫН ҚАҚПАСЫ");
        Add("PLAY", "ИГРАТЬ", "ОЙНАУ");
        Add("SETTINGS", "НАСТРОЙКИ", "БАПТАУЛАР");
        Add("QUIT", "ВЫХОД", "ШЫҒУ");
        Add("BEST SCORE: {0}", "РЕКОРД: {0}", "ҮЗДІК НӘТИЖЕ: {0}");

        // level select
        Add("SELECT LEVEL", "ВЫБОР УРОВНЯ", "ДЕҢГЕЙДІ ТАҢДА");
        Add("BACK", "НАЗАД", "АРТҚА");
        Add("BOSS", "БОСС", "БОСС");
        Add("LOCKED", "ЗАКРЫТО", "ЖАБЫҚ");
        Add("NEW", "НОВЫЙ", "ЖАҢА");
        Add("BEST {0}", "РЕКОРД {0}", "ҮЗДІК {0}");
        Add("VILLAGE ROAD", "ДЕРЕВЕНСКАЯ ДОРОГА", "АУЫЛ ЖОЛЫ");
        Add("BOMB RAIN", "ДОЖДЬ ИЗ БОМБ", "БОМБА ЖАҢБЫРЫ");
        Add("THE GAUNTLET", "ИСПЫТАНИЕ", "СЫНАҚ ЖОЛЫ");
        Add("DEMON LORD", "ПОВЕЛИТЕЛЬ ДЕМОНОВ", "ЖЫНДАР ӘМІРШІСІ");

        // settings
        Add("MASTER", "ОБЩАЯ", "ЖАЛПЫ");
        Add("MUSIC", "МУЗЫКА", "МУЗЫКА");
        Add("SOUND", "ЗВУКИ", "ДЫБЫС");
        Add("EFFECTS: {0}", "ЭФФЕКТЫ: {0}", "ЭФФЕКТТЕР: {0}");
        Add("SHOW FPS: {0}", "ПОКАЗ FPS: {0}", "FPS КӨРСЕТУ: {0}");
        Add("POOLING: {0}", "ПУЛ ОБЪЕКТОВ: {0}", "НЫСАН ПУЛЫ: {0}");
        Add("ON", "ВКЛ", "ҚОСУЛЫ");
        Add("OFF", "ВЫКЛ", "ӨШІРУЛІ");
        Add("RESET PROGRESS", "СБРОСИТЬ ПРОГРЕСС", "ПРОГРЕСТІ ӨШІРУ");
        Add("PRIVACY POLICY", "КОНФИДЕНЦИАЛЬНОСТЬ", "ҚҰПИЯЛЫЛЫҚ САЯСАТЫ");
        Add("RESET PROGRESS?", "СБРОСИТЬ ПРОГРЕСС?", "ПРОГРЕСТІ ӨШІРЕСІЗ БЕ?");
        Add("Best score and unlocked levels\nwill be erased.", "Рекорд и открытые уровни\nбудут удалены.", "Үздік нәтиже мен ашылған деңгейлер\nөшіріледі.");
        Add("YES, RESET", "ДА, СБРОСИТЬ", "ИӘ, ӨШІРУ");
        Add("NO", "НЕТ", "ЖОҚ");
        Add("PROGRESS RESET", "ПРОГРЕСС СБРОШЕН", "ПРОГРЕСС ӨШІРІЛДІ");
        Add("SAVE FILE WAS DAMAGED - STARTING FRESH", "ФАЙЛ СОХРАНЕНИЯ ПОВРЕЖДЁН - НАЧИНАЕМ ЗАНОВО", "САҚТАУ ФАЙЛЫ БҮЛІНГЕН - ЖАҢАДАН БАСТАЙМЫЗ");
        Add("SET THE PRIVACY POLICY URL IN ReleaseConfig", "УКАЖИТЕ АДРЕС ПОЛИТИКИ В ReleaseConfig", "ReleaseConfig ІШІНДЕ САЯСАТ СІЛТЕМЕСІН КӨРСЕТІҢІЗ");

        // HUD
        Add("SCORE", "СЧЁТ", "ҰПАЙ");
        Add("LEVEL 1", "УРОВЕНЬ 1", "1-ДЕҢГЕЙ");
        Add("LEVEL 2", "УРОВЕНЬ 2", "2-ДЕҢГЕЙ");
        Add("LEVEL 3", "УРОВЕНЬ 3", "3-ДЕҢГЕЙ");
        Add("BOSS FIGHT", "БИТВА С БОССОМ", "БОССПЕН ШАЙҚАС");
        Add("ENEMIES LEFT: {0}", "ВРАГОВ ОСТАЛОСЬ: {0}", "ҚАЛҒАН ЖАУ: {0}");
        Add("PORTAL OPEN!", "ПОРТАЛ ОТКРЫТ!", "ПОРТАЛ АШЫЛДЫ!");
        Add("SURVIVE", "ВЫЖИВИ", "ТІРІ ҚАЛ");
        Add("SURVIVE  {0}s", "ВЫЖИВИ  {0} с", "ТІРІ ҚАЛ  {0} с");
        Add("DEFEAT ALL ENEMIES FIRST!  ({0} left)", "СНАЧАЛА ПОБЕДИ ВСЕХ ВРАГОВ!  (осталось {0})", "АЛДЫМЕН БАРЛЫҚ ЖАУДЫ ЖЕҢ!  ({0} қалды)");
        Add("DEMON  {0} / {1}", "ДЕМОН  {0} / {1}", "ЖЫН  {0} / {1}");
        Add("  (ENRAGED)", "  (В ЯРОСТИ)", "  (ҚАҺАРЛЫ)");
        Add(DefeatedKey, "ПОРАЖЕНИЕ\n<size=40%>Перезапуск...</size>", "ЖЕҢІЛДІҢ\n<size=40%>Қайта басталуда...</size>");
        Add("YOU WIN!", "ПОБЕДА!", "ЖЕҢІС!");

        // pause
        Add("PAUSED", "ПАУЗА", "ҮЗІЛІС");
        Add("RESUME", "ПРОДОЛЖИТЬ", "ЖАЛҒАСТЫРУ");
        Add("RESTART", "ЗАНОВО", "ҚАЙТА БАСТАУ");
        Add("MAIN MENU", "ГЛАВНОЕ МЕНЮ", "БАСТЫ МӘЗІР");

        // win screen
        Add("The demon is defeated!\nSCORE: {0}    BEST: {1}", "Демон повержен!\nСЧЁТ: {0}    РЕКОРД: {1}", "Жын жеңілді!\nҰПАЙ: {0}    ҮЗДІК: {1}");
        Add("PLAY AGAIN", "ИГРАТЬ СНОВА", "ҚАЙТА ОЙНАУ");

        // level intros and hint signs (texts from LevelData assets)
        Add("LEVEL 1 - VILLAGE ROAD", "УРОВЕНЬ 1 - ДЕРЕВЕНСКАЯ ДОРОГА", "1-ДЕҢГЕЙ - АУЫЛ ЖОЛЫ");
        Add("LEVEL 2 - BOMB RAIN", "УРОВЕНЬ 2 - ДОЖДЬ ИЗ БОМБ", "2-ДЕҢГЕЙ - БОМБА ЖАҢБЫРЫ");
        Add("LEVEL 3 - THE GAUNTLET", "УРОВЕНЬ 3 - ИСПЫТАНИЕ", "3-ДЕҢГЕЙ - СЫНАҚ ЖОЛЫ");
        Add("BOSS FIGHT - THE DEMON LORD", "БИТВА С БОССОМ - ПОВЕЛИТЕЛЬ ДЕМОНОВ", "БОССПЕН ШАЙҚАС - ЖЫНДАР ӘМІРШІСІ");
        Add("CLIMB THE LEDGES", "ЗАБИРАЙСЯ ПО УСТУПАМ", "ЖАРТАСТАРҒА ӨРМЕЛЕ");
        Add("DEFEAT ALL ENEMIES TO OPEN THE PORTAL", "ПОБЕДИ ВСЕХ ВРАГОВ, ЧТОБЫ ОТКРЫТЬ ПОРТАЛ", "ПОРТАЛДЫ АШУ ҮШІН БАРЛЫҚ ЖАУДЫ ЖЕҢ");
        Add("SKY ROUTE: BONUS COINS", "НЕБЕСНЫЙ ПУТЬ: БОНУСНЫЕ МОНЕТЫ", "АСПАН ЖОЛЫ: БОНУС ТИЫНДАР");
        Add("RIDE THE PLATFORM", "ПРОКАТИСЬ НА ПЛАТФОРМЕ", "ПЛАТФОРМАҒА МІН");
        Add("PORTAL AHEAD", "ВПЕРЕДИ ПОРТАЛ", "АЛДА ПОРТАЛ");
        Add("SURVIVE THE BOMB RAIN!", "ПЕРЕЖИВИ ДОЖДЬ ИЗ БОМБ!", "БОМБА ЖАҢБЫРЫНАН АМАН ҚАЛ!");

        // rewarded ad in the pause menu
        Add("+1 HEART (AD)", "+1 СЕРДЦЕ (РЕКЛАМА)", "+1 ЖҮРЕК (ЖАРНАМА)");
        Add("BONUS RECEIVED", "БОНУС ПОЛУЧЕН", "БОНУС АЛЫНДЫ");
        Add("+1 HEART!", "+1 СЕРДЦЕ!", "+1 ЖҮРЕК!");
        Add("AD IS NOT READY YET - TRY AGAIN SOON", "РЕКЛАМА ЕЩЁ НЕ ЗАГРУЖЕНА - ПОПРОБУЙ ПОЗЖЕ", "ЖАРНАМА ӘЛІ ЖҮКТЕЛМЕДІ - СӘЛДЕН КЕЙІН КӨРІҢІЗ");
        Add("NO REWARD - THE AD WAS CLOSED EARLY", "НАГРАДЫ НЕТ - РЕКЛАМА ЗАКРЫТА РАНО", "СЫЙЛЫҚ ЖОҚ - ЖАРНАМА ЕРТЕ ЖАБЫЛДЫ");

        reverse = new Dictionary<string, string>();
        foreach (KeyValuePair<string, string[]> kv in table)
        {
            for (int i = 0; i < kv.Value.Length; i++)
                if (!reverse.ContainsKey(kv.Value[i])) reverse.Add(kv.Value[i], kv.Key);
        }
    }
}
