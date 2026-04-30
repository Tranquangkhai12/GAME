using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// A lightweight, static object pool for frequently spawned items 
/// like EXP Orbs and Mystery Potions. Prevents GC spikes.
/// </summary>
public static class SimpleObjectPool
{
    private static Dictionary<string, Queue<GameObject>> pools = new Dictionary<string, Queue<GameObject>>();

    /// <summary>
    /// Gets an object from the pool, or creates a new one if the pool is empty.
    /// </summary>
    /// <param name="poolId">Unique identifier for the pool (e.g., "EXPOrb")</param>
    /// <param name="createFunc">Function to run if a new object needs to be instantiated</param>
    public static GameObject Get(string poolId, System.Func<GameObject> createFunc)
    {
        if (!pools.ContainsKey(poolId))
        {
            pools[poolId] = new Queue<GameObject>();
        }

        while (pools[poolId].Count > 0)
        {
            GameObject obj = pools[poolId].Dequeue();
            if (obj != null)
            {
                obj.SetActive(true);
                return obj;
            }
        }

        // Pool is empty or all stored objects were destroyed (e.g., scene load)
        GameObject newObj = createFunc();
        // Don't auto-set active here, let the caller handle it.
        return newObj;
    }

    /// <summary>
    /// Returns an object to the pool, turning it off.
    /// </summary>
    public static void Return(string poolId, GameObject obj)
    {
        if (obj == null) return;
        
        obj.SetActive(false);
        obj.transform.SetParent(null); // Detach from any parents
        
        if (!pools.ContainsKey(poolId))
        {
            pools[poolId] = new Queue<GameObject>();
        }
        
        // Prevent double-returning
        if (!pools[poolId].Contains(obj))
        {
            pools[poolId].Enqueue(obj);
        }
    }

    /// <summary>
    /// Clears all pools. Useful when switching major acts or fully resetting.
    /// </summary>
    public static void Clear()
    {
        pools.Clear();
    }
}
