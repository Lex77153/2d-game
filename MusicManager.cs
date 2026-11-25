using System.Collections;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// Музыка между сценами: ОДИН объект на всю игру (DontDestroyOnLoad) с двумя AudioSource.
/// Новый трек включается на втором источнике, пока первый затухает, - кроссфейд без щелчка.
/// Тот же самый трек повторно не перезапускается (перезагрузка уровня не обрывает музыку).
///
/// Оба источника выведены в группу Tracks микшера GameMix (Master / Music / Tracks):
/// ползунок музыки меняет MusicVol, а пауза через снапшот Paused приглушает и "глушит" именно Tracks.
/// Затухание считается по Time.unscaledDeltaTime, поэтому работает и когда Time.timeScale = 0.
///
/// Создаётся из GameAudio (GameAudio.PlayMusic / StopMusic), вручную в сцену ставить не нужно.
/// </summary>
public class MusicManager : MonoBehaviour
{
    public static MusicManager Instance { get; private set; }

    AudioSource a, b;
    AudioSource active;
    Coroutine fade;
    bool stopping;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Instance = null; }

    /// <summary>Создаёт менеджер (один раз). output - группа Tracks микшера (может быть null, если микшер не найден).</summary>
    public static MusicManager Create(AudioMixerGroup output)
    {
        if (Instance != null) return Instance;
        GameObject go = new GameObject("MusicManager");
        DontDestroyOnLoad(go);
        MusicManager m = go.AddComponent<MusicManager>();   // Awake записывает Instance
        m.Init(output);
        return m;
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);   // второй менеджер не нужен
            return;
        }
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Init(AudioMixerGroup output)
    {
        a = MakeSource("MusicA", output);
        b = MakeSource("MusicB", output);
        active = a;
    }

    AudioSource MakeSource(string label, AudioMixerGroup output)
    {
        AudioSource s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = true;                 // музыка всегда зациклена
        s.spatialBlend = 0f;           // игра 2D: звук не зависит от расстояния до камеры
        s.volume = 0f;
        s.outputAudioMixerGroup = output;
        return s;
    }

    /// <summary>Включить трек с плавным переходом. Тот же трек, что уже играет, - ничего не делает.</summary>
    public void Play(AudioClip clip, float fadeSeconds = 1f)
    {
        if (clip == null || active == null) return;
        if (!stopping && active.clip == clip && active.isPlaying) return;

        FinishFade();   // предыдущий переход (если был) завершаем сразу

        AudioSource from = active;
        AudioSource to = (active == a) ? b : a;
        to.clip = clip;
        to.volume = 0f;
        to.Play();
        active = to;
        stopping = false;
        fade = StartCoroutine(Crossfade(from, to, fadeSeconds));
    }

    /// <summary>Плавно остановить музыку.</summary>
    public void Stop(float fadeSeconds = 0.6f)
    {
        if (active == null) return;
        FinishFade();
        stopping = true;
        fade = StartCoroutine(FadeOut(active, fadeSeconds));
    }

    // доводим текущий переход до конца мгновенно: тихий источник останавливаем, активный - на полную
    void FinishFade()
    {
        if (fade != null)
        {
            StopCoroutine(fade);
            fade = null;
        }
        AudioSource other = (active == a) ? b : a;
        if (other != null)
        {
            other.Stop();
            other.volume = 0f;
        }
        if (active != null && !stopping) active.volume = 1f;
        if (stopping && active != null)
        {
            active.Stop();
            active.volume = 0f;
        }
        stopping = false;
    }

    IEnumerator Crossfade(AudioSource from, AudioSource to, float seconds)
    {
        float startFrom = from != null ? from.volume : 0f;
        float t = 0f;
        while (t < seconds)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / seconds);
            if (from != null) from.volume = startFrom * (1f - k);
            to.volume = k;
            yield return null;
        }
        if (from != null)
        {
            from.Stop();
            from.volume = 0f;
        }
        to.volume = 1f;
        fade = null;
    }

    IEnumerator FadeOut(AudioSource src, float seconds)
    {
        float start = src.volume;
        float t = 0f;
        while (t < seconds)
        {
            t += Time.unscaledDeltaTime;
            src.volume = start * (1f - Mathf.Clamp01(t / seconds));
            yield return null;
        }
        src.Stop();
        src.volume = 0f;
        stopping = false;
        fade = null;
    }
}
