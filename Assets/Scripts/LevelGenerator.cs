using System.Collections.Generic;
using UnityEngine;

public class LevelGenerator : MonoBehaviour
{
    public Transform player;
    public GameObject levelChunkPrefab;

    public float chunkWidth = 20f;
    public float spawnLookAheadDistance = 30f;

    [Tooltip("POLISH: chunks further than this behind the player are destroyed. Keeps memory and physics cost flat (important for WebGL).")]
    public float despawnDistance = 120f;

    [Header("Level variety (polish)")]
    [Tooltip("POLISH: other chunk designs. Each new chunk is picked at random from Level Chunk Prefab + these, never the same one twice in a row. Leave empty to always use Level Chunk Prefab.")]
    public GameObject[] chunkVariants;

    [Tooltip("POLISH: how many chunks at the start always use Level Chunk Prefab, so every run begins the same, familiar way.")]
    public int familiarStartChunks = 1;

    private float nextSpawnX;
    private readonly List<GameObject> spawnedChunks = new List<GameObject>();
    private readonly List<GameObject> pool = new List<GameObject>();
    private GameObject lastPicked;
    private int spawnedCount;

    void Start()
    {
        // POLISH: the main chunk plus every variant that is actually assigned
        pool.Clear();
        if (levelChunkPrefab != null) pool.Add(levelChunkPrefab);
        if (chunkVariants != null)
        {
            foreach (var v in chunkVariants)
            {
                if (v != null && !pool.Contains(v)) pool.Add(v);
            }
        }

        nextSpawnX = chunkWidth;
        ChunkLoader();
    }

    // POLISH: random chunk, but never the same design twice in a row
    GameObject PickChunk()
    {
        if (pool.Count <= 1 || spawnedCount < familiarStartChunks) return levelChunkPrefab;

        GameObject pick;
        int guard = 0;
        do
        {
            pick = pool[Random.Range(0, pool.Count)];
        }
        while (pick == lastPicked && ++guard < 10);
        return pick;
    }

    void ChunkLoader()
    {
        GameObject prefab = PickChunk();
        spawnedChunks.Add(Instantiate(prefab, new Vector3(nextSpawnX, 0, 0), Quaternion.identity));
        lastPicked = prefab;
        spawnedCount++;

        nextSpawnX += chunkWidth;
    }

    void Update()
    {
        if (player == null)
        {
            return;
        }

        // POLISH: removed the per-frame Debug.Log calls (they spammed the Console and slowed the game down)
        if (player.position.x > nextSpawnX - spawnLookAheadDistance)
        {
            ChunkLoader();
        }

        // POLISH: throw away chunks the player has long left behind
        while (spawnedChunks.Count > 0)
        {
            GameObject oldest = spawnedChunks[0];
            if (oldest == null) { spawnedChunks.RemoveAt(0); continue; }
            if (oldest.transform.position.x < player.position.x - despawnDistance)
            {
                Destroy(oldest);
                spawnedChunks.RemoveAt(0);
            }
            else break;
        }
    }
}
