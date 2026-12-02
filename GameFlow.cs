using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Поток игры: старт, пауза, продолжить, рестарт, выход в меню.
/// Пауза = Time.timeScale 0 (физика, анимации и таймеры замирают, а UI продолжает работать).
/// </summary>
public static class GameFlow
{
    public static bool IsPaused { get; private set; }
    public static event Action<bool> PausedChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        IsPaused = false;
        PausedChanged = null;
    }

    /// <summary>Вызывается при загрузке каждой сцены: сбрасываем паузу и ввод.</summary>
    public static void OnSceneLoaded()
    {
        HitStop.Cancel();               // hit stop не должен пережить смену сцены
        CameraShake.Reset();
        IsPaused = false;
        Time.timeScale = 1f;
        TouchInput.Reset();
        GameAudio.SetPaused(false);
        Juice.Apply();                  // эффекты вкл/выкл, пост-обработка сцены, счётчик FPS
    }

    public static void Click() { GameAudio.PlayUI("click", 0.7f); }

    /// <summary>Новая игра с первого уровня (кнопка «PLAY AGAIN» после победы).</summary>
    public static void Play()
    {
        StartLevel(1);
    }

    /// <summary>Запуск уровня по номеру из LevelData (экран выбора уровня).</summary>
    public static void StartLevel(int levelNumber)
    {
        LevelData level = GameData.LevelByNumber(levelNumber);
        if (level == null)
        {
            Debug.LogWarning("GameFlow: нет LevelData с номером " + levelNumber);
            return;
        }
        Click();
        CoinManager.ResetRun();
        LoadScene(level.sceneName);
    }

    public static void Quit()
    {
        Click();
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    public static void Pause()
    {
        if (IsPaused) return;
        SetPaused(true);
    }

    public static void Resume()
    {
        if (!IsPaused) return;
        SetPaused(false);
    }

    public static void TogglePause()
    {
        if (IsPaused) Resume();
        else Pause();
    }

    public static void Restart()
    {
        Click();
        LoadScene(SceneManager.GetActiveScene().name);
    }

    public static void ToMenu()
    {
        Click();
        CoinManager.ResetRun();
        LoadScene("MainMenu");
    }

    static void SetPaused(bool paused)
    {
        IsPaused = paused;
        Time.timeScale = paused ? 0f : 1f;
        TouchInput.Reset();
        GameAudio.SetPaused(paused);
        if (PausedChanged != null) PausedChanged(paused);
    }

    static void LoadScene(string sceneName)
    {
        IsPaused = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }
}
