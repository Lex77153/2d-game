using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// Аудио-менеджер игры. Весь звук идёт через микшер Resources/Audio/GameMix:
///
///   Master
///    |- Music
///    |   `- Tracks   (две музыкальные AudioSource из MusicManager; на этой группе фильтр Lowpass Simple)
///    |- SFX          (эффекты геймплея: прыжок, удары, монеты, предупреждения врагов...)
///    `- UI           (звук кнопок; подчиняется только Master)
///
/// Параметры громкости MasterVol / MusicVol / SFXVol вынесены наружу (exposed). Ползунок 0..1 переводится в
/// децибелы формулой Log10(v) * 20 (человек слышит громкость логарифмически: линейный ползунок "сжимается"
/// в одном конце). Значения хранятся в save.json (SaveData.masterVol / musicVol / sfxVol) и применяются при запуске.
///
/// Снапшоты Normal и Paused: на паузе музыка тише на 6 дБ и "глухая" (Lowpass 800 Гц), эффекты и кнопки слышны.
/// Микшер работает по UnscaledTime, поэтому переход идёт, пока Time.timeScale = 0.
///
/// Остальной код игры ничего не знает про микшер: он вызывает GameAudio.Play / PlayVaried / PlayUI / PlayMusic.
/// Клипы лежат в Assets/Resources/Audio и грузятся по имени файла.
/// </summary>
public class GameAudio : MonoBehaviour
{
    const string MixerPath = "Audio/GameMix";
    const string ParamMaster = "MasterVol";
    const string ParamMusic = "MusicVol";
    const string ParamSfx = "SFXVol";

    const int VariedSources = 4;        // небольшой пул, чтобы смена высоты звука не задевала соседние звуки
    const float PitchSpread = 0.08f;    // высота случайно меняется на +-8 %
    const float PauseFade = 0.3f;       // секунд на переход Normal <-> Paused
    const float MusicFade = 1f;         // секунд на кроссфейд музыки

    static GameAudio inst;

    AudioMixer mixer;
    AudioMixerSnapshot snapNormal, snapPaused;
    AudioSource sfxSrc, uiSrc;
    AudioSource[] variedSrc;
    int variedNext;
    bool paused;
    readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
    readonly Dictionary<string, int> lastVariant = new Dictionary<string, int>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { inst = null; }

    static GameAudio Get()
    {
        if (inst == null)
        {
            GameObject go = new GameObject("GameAudio");
            DontDestroyOnLoad(go);
            inst = go.AddComponent<GameAudio>();   // Awake собирает микшер и источники
        }
        return inst;
    }

    // ------------------------------------------------------------ сборка

    void Awake()
    {
        mixer = Resources.Load<AudioMixer>(MixerPath);
        AudioMixerGroup tracks = null, sfx = null, ui = null;
        if (mixer != null)
        {
            tracks = FindGroup("Master/Music/Tracks");
            sfx = FindGroup("Master/SFX");
            ui = FindGroup("Master/UI");
            snapNormal = mixer.FindSnapshot("Normal");
            snapPaused = mixer.FindSnapshot("Paused");
            mixer.updateMode = AudioMixerUpdateMode.UnscaledTime;   // переходы снапшотов идут и при timeScale = 0
        }
        else
        {
            Debug.LogWarning("GameAudio: нет микшера Resources/" + MixerPath + " - звук играет без группы и без регулировки громкости.");
        }

        sfxSrc = MakeSource("SFX", sfx);
        uiSrc = MakeSource("UI", ui);
        variedSrc = new AudioSource[VariedSources];
        for (int i = 0; i < variedSrc.Length; i++) variedSrc[i] = MakeSource("SFX", sfx);

        MusicManager.Create(tracks);
        Apply();   // может не сработать в Awake (снапшот ещё не готов) - поэтому ещё раз в Start и через кадр
    }

    IEnumerator Start()
    {
        Apply();
        yield return null;   // AudioMixer.SetFloat надёжно работает со второго кадра
        Apply();
        ApplySnapshot(0f);
    }

    AudioMixerGroup FindGroup(string path)
    {
        AudioMixerGroup[] found = mixer.FindMatchingGroups(path);
        if (found == null || found.Length == 0)
        {
            Debug.LogWarning("GameAudio: в микшере нет группы " + path);
            return null;
        }
        return found[0];
    }

    AudioSource MakeSource(string label, AudioMixerGroup output)
    {
        AudioSource s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.spatialBlend = 0f;   // игра 2D
        s.outputAudioMixerGroup = output;
        return s;
    }

    // ------------------------------------------------------------ громкость и пауза

    /// <summary>Ползунок 0..1 -> децибелы. Нижняя граница 0.0001 даёт -80 дБ (Log10(0) не существует).</summary>
    public static float ToDb(float slider)
    {
        return Mathf.Log10(Mathf.Max(slider, 0.0001f)) * 20f;
    }

    /// <summary>Применить громкость из save.json (вызывается после смены ползунков в настройках).</summary>
    public static void ApplyVolumes()
    {
        if (inst != null) inst.Apply();
    }

    void Apply()
    {
        if (mixer == null) return;
        SaveData d = SaveSystem.Data;
        mixer.SetFloat(ParamMaster, ToDb(d.masterVol));
        mixer.SetFloat(ParamMusic, ToDb(d.musicVol));
        mixer.SetFloat(ParamSfx, ToDb(d.sfxVol));
    }

    /// <summary>Пауза: снапшот Paused (музыка тише и "глухая"); возобновление: снапшот Normal.</summary>
    public static void SetPaused(bool value)
    {
        GameAudio g = Get();
        g.paused = value;
        g.ApplySnapshot(PauseFade);
    }

    void ApplySnapshot(float seconds)
    {
        AudioMixerSnapshot s = paused ? snapPaused : snapNormal;
        if (s != null) s.TransitionTo(seconds);
    }

    // ------------------------------------------------------------ клипы

    public static AudioClip Load(string name)
    {
        GameAudio a = Get();
        AudioClip c;
        if (!a.cache.TryGetValue(name, out c))
        {
            c = Resources.Load<AudioClip>("Audio/" + name);
            a.cache[name] = c;
            if (c == null) Debug.LogWarning("GameAudio: нет клипа Resources/Audio/" + name);
        }
        return c;
    }

    // ------------------------------------------------------------ эффекты (группа SFX)

    public static void Play(string name, float volume = 1f)
    {
        Play(Load(name), volume);
    }

    public static void Play(AudioClip clip, float volume = 1f)
    {
        if (clip == null) return;
        Get().sfxSrc.PlayOneShot(clip, Mathf.Clamp01(volume));
    }

    /// <summary>Клип из инспектора, а если он не назначен - клип по имени из Resources.</summary>
    public static void Play(AudioClip clip, string fallbackName, float volume = 1f)
    {
        Play(clip != null ? clip : Load(fallbackName), volume);
    }

    /// <summary>
    /// Частый повторяющийся звук (удар, монета): тот же клип, но высота каждый раз чуть другая (+-8 %).
    /// </summary>
    public static void PlayPitched(string name, float volume = 1f)
    {
        PlayClipPitched(Load(name), volume);
    }

    public static void PlayPitched(AudioClip clip, string fallbackName, float volume = 1f)
    {
        PlayClipPitched(clip != null ? clip : Load(fallbackName), volume);
    }

    static void PlayClipPitched(AudioClip clip, float volume)
    {
        if (clip == null) return;
        Get().PlayOnVaried(clip, volume);
    }

    /// <summary>
    /// Удар с вариантами: клипы baseName_1 ... baseName_count; выбирается случайный, но не тот же, что в прошлый раз,
    /// плюс случайная высота +-8 %. Так серия ударов не звучит как "пулемёт" из одного звука.
    /// </summary>
    public static void PlayVaried(string baseName, int count, float volume = 1f)
    {
        GameAudio g = Get();
        int last;
        g.lastVariant.TryGetValue(baseName, out last);
        int pick = Random.Range(1, count + 1);
        if (count > 1 && pick == last) pick = pick % count + 1;   // два одинаковых подряд не бывает
        g.lastVariant[baseName] = pick;

        AudioClip c = Load(baseName + "_" + pick);
        if (c == null) return;
        g.PlayOnVaried(c, volume);
    }

    void PlayOnVaried(AudioClip clip, float volume)
    {
        AudioSource s = variedSrc[variedNext];
        variedNext = (variedNext + 1) % variedSrc.Length;
        s.pitch = 1f + Random.Range(-PitchSpread, PitchSpread);
        s.PlayOneShot(clip, Mathf.Clamp01(volume));
    }

    // ------------------------------------------------------------ интерфейс (группа UI)

    public static void PlayUI(string name, float volume = 1f)
    {
        AudioClip c = Load(name);
        if (c == null) return;
        Get().uiSrc.PlayOneShot(c, Mathf.Clamp01(volume));
    }

    // ------------------------------------------------------------ музыка (группа Music/Tracks)

    public static void PlayMusic(string name)
    {
        AudioClip c = Load(name);
        if (c == null) return;
        Get();   // создаёт GameAudio и MusicManager, если их ещё нет
        MusicManager.Instance.Play(c, MusicFade);
    }

    public static void StopMusic()
    {
        Get();
        MusicManager.Instance.Stop(0.6f);
    }
}
