using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// Part B: object pooling on top of UnityEngine.Pool.ObjectPool.
/// Pooled now: boss fireballs (each one = 4 GameObjects + a ParticleSystem), Shinobi shurikens,
/// falling bombs (Level 2), coins dropped by enemies. Particles (Fx) already used ring pools from Assignment 13.
///
/// How it works:
///  * Spawn: take a resting object (or create one), put it at the position, then move it out of the inactive
///    holder object — at that moment Unity calls OnEnable, so the object "starts again" (Bomb, Coin, BossFireball reset there).
///  * Despawn: put it back under the inactive holder (OnDisable). Objects that did not come from a pool are destroyed.
///  * Pools belong to a scene: on scene load (GameBootstrap) ResetForScene forgets them — the old objects died with the scene.
///  * POOLING ON/OFF in Settings switches back to Instantiate/Destroy — so the Profiler (GC Alloc) can show "before / after"
///    on the same build. The FPS overlay (SHOW FPS) also prints GC KB per frame and pool counters.
/// </summary>
public static class Pools
{
    sealed class Entry
    {
        public string name;
        public GameObject prefab;                       // either a prefab...
        public Func<Transform, GameObject> builder;     // ...or code that builds the object under the given parent
        public ObjectPool<GameObject> pool;
        public int created;
        public int taken;
    }

    static readonly Dictionary<object, Entry> entries = new Dictionary<object, Entry>();
    static readonly List<GameObject> prewarmBuffer = new List<GameObject>(32);
    static Transform holder;
    static bool holderMade;

    public static int Created { get; private set; }
    public static int Reused { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        entries.Clear();
        holder = null;
        holderMade = false;
        Created = 0;
        Reused = 0;
    }

    public static bool Enabled { get { return SaveSystem.Data.poolingOn; } }

    public static void SetEnabled(bool on)
    {
        SaveSystem.Data.poolingOn = on;
        SaveSystem.Save();
    }

    /// <summary>GameBootstrap: a new scene was loaded — pooled objects of the old scene are already destroyed.</summary>
    public static void ResetForScene()
    {
        entries.Clear();
        holder = null;
        holderMade = false;
        Created = 0;
        Reused = 0;
    }

    static Transform Holder()
    {
        if (holder == null)
        {
            GameObject go = new GameObject("[Pools]");
            go.SetActive(false);            // children of an inactive object are inactive: resting objects sleep here
            holder = go.transform;
            holderMade = true;
        }
        return holder;
    }

    static Entry GetEntry(object key, string name, GameObject prefab, Func<Transform, GameObject> builder, int maxSize)
    {
        // the holder was destroyed together with its scene → every pool is stale
        if (holderMade && holder == null) ResetForScene();

        Entry e;
        if (entries.TryGetValue(key, out e)) return e;

        e = new Entry();
        e.name = name;
        e.prefab = prefab;
        e.builder = builder;
        Entry captured = e;
        e.pool = new ObjectPool<GameObject>(
            () => CreateFor(captured),
            null,
            go => { if (go != null) go.transform.SetParent(Holder(), false); },
            go => { if (go != null) UnityEngine.Object.Destroy(go); },
            false, 8, Mathf.Max(8, maxSize));
        entries.Add(key, e);
        return e;
    }

    static GameObject CreateFor(Entry e)
    {
        Transform parent = Holder();
        // created under the inactive holder: Awake / OnEnable wait until the object is really spawned
        GameObject go = e.prefab != null ? UnityEngine.Object.Instantiate(e.prefab, parent) : e.builder(parent);
        PooledObject po = go.GetComponent<PooledObject>();
        if (po == null) po = go.AddComponent<PooledObject>();
        po.owner = e;
        po.inPool = true;
        e.created++;
        Created++;
        return go;
    }

    static GameObject Take(Entry e, Vector3 pos, Quaternion rot)
    {
        bool isNew = e.pool.CountInactive == 0;
        GameObject go = e.pool.Get();
        if (!isNew) Reused++;
        e.taken++;
        PooledObject po = go.GetComponent<PooledObject>();
        po.inPool = false;
        go.transform.SetPositionAndRotation(pos, rot);
        go.transform.SetParent(null, true);     // leaves the inactive holder → OnEnable
        return go;
    }

    // ------------------------------------------------------------ public API

    /// <summary>Instance of a prefab (pooled, or plain Instantiate when pooling is OFF).</summary>
    public static GameObject Spawn(GameObject prefab, Vector3 pos, Quaternion rot, int maxSize = 64)
    {
        if (prefab == null) return null;
        if (!Enabled) return UnityEngine.Object.Instantiate(prefab, pos, rot);
        return Take(GetEntry(prefab, prefab.name, prefab, null, maxSize), pos, rot);
    }

    /// <summary>
    /// Object built by code. key: a constant string; builder: a CACHED delegate (static readonly field),
    /// so that calling Spawn allocates nothing. With pooling OFF the builder runs every time (the old way).
    /// </summary>
    public static GameObject Spawn(string key, Func<Transform, GameObject> builder, Vector3 pos, Quaternion rot, int maxSize = 64)
    {
        if (!Enabled)
        {
            GameObject go = builder(null);
            go.transform.SetPositionAndRotation(pos, rot);
            return go;
        }
        return Take(GetEntry(key, key, null, builder, maxSize), pos, rot);
    }

    /// <summary>Return to the pool (or Destroy, if the object did not come from a pool).</summary>
    public static void Despawn(GameObject go)
    {
        if (go == null) return;
        PooledObject po = go.GetComponent<PooledObject>();
        Entry e = po != null ? po.owner as Entry : null;
        if (e == null || holder == null || !entries.ContainsValue(e))
        {
            UnityEngine.Object.Destroy(go);
            return;
        }
        if (po.inPool) return;              // already returned (two hits in one frame)
        po.inPool = true;
        e.pool.Release(go);
    }

    /// <summary>Create objects in advance (at scene start), so the first boss attack does not allocate.</summary>
    public static void Prewarm(GameObject prefab, int count, int maxSize = 64)
    {
        if (prefab == null || !Enabled) return;
        PrewarmEntry(GetEntry(prefab, prefab.name, prefab, null, maxSize), count);
    }

    public static void Prewarm(string key, Func<Transform, GameObject> builder, int count, int maxSize = 64)
    {
        if (!Enabled) return;
        PrewarmEntry(GetEntry(key, key, null, builder, maxSize), count);
    }

    static void PrewarmEntry(Entry e, int count)
    {
        int need = count - e.pool.CountInactive;
        prewarmBuffer.Clear();
        for (int i = 0; i < need; i++) prewarmBuffer.Add(e.pool.Get());   // new objects stay under the holder
        for (int i = 0; i < prewarmBuffer.Count; i++)
        {
            prewarmBuffer[i].GetComponent<PooledObject>().inPool = true;
            e.pool.Release(prewarmBuffer[i]);
        }
        prewarmBuffer.Clear();
    }

    /// <summary>Short line for the FPS overlay: are we creating new objects during play or reusing them?</summary>
    public static string Summary()
    {
        if (!Enabled) return "POOLING OFF (Instantiate/Destroy)";
        int active = 0, resting = 0;
        foreach (KeyValuePair<object, Entry> kv in entries)
        {
            active += kv.Value.pool.CountActive;
            resting += kv.Value.pool.CountInactive;
        }
        return "POOLING ON  created " + Created + "  reused " + Reused + "  active " + active + "  resting " + resting;
    }
}
