using System;
using UnityEngine;

/// <summary>Marks an object that came from Pools: which pool it belongs to and whether it is resting in it.</summary>
public class PooledObject : MonoBehaviour
{
    [NonSerialized] public object owner;   // the pool entry (null = not from a pool)
    [NonSerialized] public bool inPool;
}
