using System;
using System.Collections;
using UnityEngine;

/// <summary>Invisible object that lives all game: coroutines for ad retries and delayed callbacks.</summary>
public class AdsRunner : MonoBehaviour
{
    static AdsRunner instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { instance = null; }

    public static AdsRunner Ensure()
    {
        if (instance != null) return instance;
        GameObject go = new GameObject("AdsRunner");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<AdsRunner>();
        return instance;
    }

    /// <summary>Run an action after a delay in real seconds (works while Time.timeScale = 0).</summary>
    public static void After(float seconds, Action action)
    {
        Ensure().StartCoroutine(instance.AfterRoutine(seconds, action));
    }

    IEnumerator AfterRoutine(float seconds, Action action)
    {
        yield return new WaitForSecondsRealtime(seconds);
        if (action != null) action();
    }
}
