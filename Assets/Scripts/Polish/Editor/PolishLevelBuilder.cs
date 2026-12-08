using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// POLISH (level variety + world reaction), editor only.
///
/// Tools > Polish > Build Level Variety
///   Makes four new level chunks in Assets/Prefabs/Polish Chunks. Each one is a Prefab Variant of
///   "LevelChunk2 Variant" (the chunk the game already uses) with a different floor layout, enemy
///   and coin placement. Then it gives them to the LevelGenerator in the Gameplay scene, so a random
///   design is picked for every new chunk. Running it again rebuilds the chunks from scratch.
///
/// Tools > Polish > Add Moving Sky
///   Replaces the sky picture that was glued to the cat with a CloudLayer: the same Sunny Land sky,
///   repeated endlessly, drifting slowly and moving with a little parallax. The old SKY object is only
///   switched off, not deleted.
/// </summary>
public static class PolishLevelBuilder
{
    private const string BasePath = "Assets/Prefabs/LevelChunk2 Variant.prefab";
    private const string OutFolder = "Assets/Prefabs/Polish Chunks";
    private const string ScenePath = "Assets/Scenes/Gameplay.unity";
    private const string ReportPath = "Temp/PolishBuild.txt";

    // A floor cell's centre, in the chunk's own space: the Floor tilemap sits 0.69 left of the chunk root.
    private static float CellX(float cell) => cell + 0.5f - 0.69f;

    private const float GroundCoinY = -0.15f;
    private const float TreeY = -0.5f;
    private const float ZombieY = -0.43f;

    private class Design
    {
        public string name;
        public string description;
        public (int from, int to)[] floor;                  // ground row (y = -2)
        public (int from, int to)[] raised = new (int, int)[0];   // one tile higher (y = -1), only inside pits
        public float[] trees = new float[0];                // cell x
        public float[] zombies = new float[0];              // cell x
        public Vector2[] birds = new Vector2[0];            // (cell x, height)
        public Vector2[] coins = new Vector2[0];            // (cell x, height)
    }

    private static readonly Design[] Designs =
    {
        new Design
        {
            name = "Chunk_LongJump",
            description = "one wide 5-tile gap with a coin arc over it, a zombie in the middle, two trees at the end",
            floor = new[] { (-22, -10), (-4, 8), (12, 23) },
            trees = new[] { 15f, 20f },
            zombies = new[] { 3f },
            birds = new[] { new Vector2(-14f, 2.16f) },
            coins = new[] { new Vector2(-8.5f, 0.3f), new Vector2(-7f, 1.1f), new Vector2(-5.5f, 0.3f), new Vector2(10f, 0.6f) },
        },
        new Design
        {
            name = "Chunk_IslandHop",
            description = "two small gaps around a tiny island, then a wide gap with a raised island in the middle",
            floor = new[] { (-22, -14), (-10, -8), (-4, 5), (13, 23) },
            raised = new[] { (8, 10) },
            trees = new[] { 0f, 21f },
            zombies = new[] { 16f },
            birds = new[] { new Vector2(2f, 2.16f) },
            coins = new[] { new Vector2(-9f, GroundCoinY), new Vector2(8.5f, 0.85f), new Vector2(9.5f, 0.85f) },
        },
        new Design
        {
            name = "Chunk_TreeRhythm",
            description = "almost no gaps, but six trees in a row to jump in rhythm, a coin above each tree",
            floor = new[] { (-22, -1), (3, 23) },
            trees = new[] { -17f, -12f, -6f, 8f, 13f, 19f },
            coins = new[] { new Vector2(-17f, 1.3f), new Vector2(-12f, 1.3f), new Vector2(-6f, 1.3f), new Vector2(8f, 1.3f), new Vector2(13f, 1.3f), new Vector2(19f, 1.3f) },
        },
        new Design
        {
            name = "Chunk_ZombiePatrol",
            description = "two zombies patrolling one platform, a low bird you must not jump into, a row of ground coins",
            floor = new[] { (-22, -12), (-7, 9), (13, 23) },
            trees = new[] { 21f },
            zombies = new[] { -4f, 6f },
            birds = new[] { new Vector2(-17f, 0.7f), new Vector2(3f, 2.16f) },
            coins = new[] { new Vector2(-9.5f, 0.9f), new Vector2(14f, GroundCoinY), new Vector2(15f, GroundCoinY), new Vector2(16f, GroundCoinY), new Vector2(17f, GroundCoinY) },
        },
    };

    [MenuItem("Tools/Polish/Build Level Variety")]
    public static void BuildLevelVariety()
    {
        var report = new StringBuilder();
        var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BasePath);
        if (basePrefab == null) { Debug.LogError("[Polish] Base chunk not found: " + BasePath); return; }

        if (!AssetDatabase.IsValidFolder(OutFolder)) AssetDatabase.CreateFolder("Assets/Prefabs", "Polish Chunks");

        var built = new List<GameObject>();
        foreach (Design d in Designs)
        {
            string path = OutFolder + "/" + d.name + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) AssetDatabase.DeleteAsset(path);

            Scene preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab, preview);
                inst.name = d.name;
                Apply(inst, d, report);
                var saved = PrefabUtility.SaveAsPrefabAsset(inst, path, out bool ok);
                if (!ok || saved == null) { Debug.LogError("[Polish] Could not save " + path); continue; }
                built.Add(saved);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }
        AssetDatabase.SaveAssets();

        // give them to the LevelGenerator in the Gameplay scene
        Scene scene = OpenGameplay(out bool wasOpen);
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (var lg in root.GetComponentsInChildren<LevelGenerator>(true))
            {
                var so = new SerializedObject(lg);
                var arr = so.FindProperty("chunkVariants");
                arr.arraySize = built.Count;
                for (int i = 0; i < built.Count; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = built[i];
                so.FindProperty("familiarStartChunks").intValue = 1;
                so.ApplyModifiedPropertiesWithoutUndo();
                report.AppendLine("LevelGenerator on " + lg.name + " now has " + built.Count + " chunk variants + " + (lg.levelChunkPrefab ? lg.levelChunkPrefab.name : "-"));
            }
        }
        SaveAndClose(scene, wasOpen);

        Directory.CreateDirectory("Temp");
        File.WriteAllText(ReportPath, report.ToString());
        Debug.Log("[Polish] Built " + built.Count + " level chunks in " + OutFolder + " and assigned them in Gameplay. Details: " + ReportPath);
    }

    private static void Apply(GameObject inst, Design d, StringBuilder report)
    {
        Transform t = inst.transform;
        report.AppendLine("=== " + d.name + " : " + d.description);

        // ---- floor
        var floor = t.Find("Floor");
        var tm = floor.GetComponent<Tilemap>();
        TileBase tileA = tm.GetTile(new Vector3Int(-22, -2, 0));   // the two grass tiles the chunk already uses
        TileBase tileB = tm.GetTile(new Vector3Int(-4, -2, 0));
        if (tileA == null) tileA = tileB;
        if (tileB == null) tileB = tileA;
        tm.ClearAllTiles();
        foreach (var r in d.floor)
            for (int x = r.from; x <= r.to; x++)
                tm.SetTile(new Vector3Int(x, -2, 0), (x <= -5 || (x >= 11 && x <= 19)) ? tileA : tileB);   // same pattern as the original
        foreach (var r in d.raised)
            for (int x = r.from; x <= r.to; x++)
                tm.SetTile(new Vector3Int(x, -1, 0), tileA);
        tm.CompressBounds();

        // make the colliders match the new tiles before saving
        var tc = floor.GetComponent<TilemapCollider2D>();
        var process = typeof(TilemapCollider2D).GetMethod("ProcessTilemapChanges");
        if (tc != null && process != null) process.Invoke(tc, null);
        var composite = floor.GetComponent<CompositeCollider2D>();
        if (composite != null) composite.GenerateGeometry();

        var row = new StringBuilder();
        for (int x = -22; x <= 23; x++) row.Append(tm.GetTile(new Vector3Int(x, -1, 0)) != null ? '^' : tm.GetTile(new Vector3Int(x, -2, 0)) != null ? '#' : '.');
        report.AppendLine("floor -22..23  " + row);
        if (composite != null)
        {
            report.Append("composite paths:");
            for (int p = 0; p < composite.pathCount; p++)
            {
                var pts = new Vector2[composite.GetPathPointCount(p)];
                composite.GetPath(p, pts);
                float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
                foreach (var v in pts) { minX = Mathf.Min(minX, v.x); maxX = Mathf.Max(maxX, v.x); minY = Mathf.Min(minY, v.y); maxY = Mathf.Max(maxY, v.y); }
                report.Append(" [x " + minX.ToString("0.0") + ".." + maxX.ToString("0.0") + ", y " + minY.ToString("0.0") + ".." + maxY.ToString("0.0") + "]");
            }
            report.AppendLine();
        }

        // ---- trees, zombies, birds, coins: reuse the chunk's own objects, add copies when more are needed
        Place(t, FindAll(t, "Tree"), d.trees, x => new Vector3(CellX(x), TreeY, 0f), report, "tree");
        Place(t, FindAll(t, "ZombieCatMeow"), d.zombies, x => new Vector3(CellX(x), ZombieY, 0f), report, "zombie");
        Place(t, FindAll(t, "Enemy bird"), Xs(d.birds), i => new Vector3(CellX(d.birds[(int)i].x), d.birds[(int)i].y, 0f), report, "bird", true);
        Place(t, FindAll(t, "Coins"), Xs(d.coins), i => new Vector3(CellX(d.coins[(int)i].x), d.coins[(int)i].y, 0.14f), report, "coin", true);
    }

    private static float[] Xs(Vector2[] v)
    {
        var r = new float[v.Length];
        for (int i = 0; i < v.Length; i++) r[i] = i;     // index; the position function reads the vector
        return r;
    }

    private static List<Transform> FindAll(Transform root, string prefix)
    {
        var list = new List<Transform>();
        foreach (Transform c in root) if (c.name.StartsWith(prefix)) list.Add(c);
        return list;
    }

    private static void Place(Transform root, List<Transform> existing, float[] items, System.Func<float, Vector3> pos, StringBuilder report, string label, bool byIndex = false)
    {
        if (existing.Count == 0) { report.AppendLine("  (no " + label + " to copy)"); return; }
        Transform template = existing[0];
        for (int i = 0; i < Mathf.Max(items.Length, existing.Count); i++)
        {
            if (i >= items.Length) { existing[i].gameObject.SetActive(false); continue; }   // not needed in this design
            Transform obj;
            if (i < existing.Count) obj = existing[i];
            else
            {
                obj = Object.Instantiate(template.gameObject, root).transform;
                obj.name = System.Text.RegularExpressions.Regex.Replace(template.name, @"\s*\d+$", "") + " " + (i + 1);
            }
            obj.gameObject.SetActive(true);
            obj.localPosition = pos(byIndex ? i : items[i]);
            report.AppendLine("  " + label + " " + obj.name + " at " + obj.localPosition);
        }
    }

    [MenuItem("Tools/Polish/Add Moving Sky")]
    public static void AddMovingSky()
    {
        Scene scene = OpenGameplay(out bool wasOpen);
        GameObject oldSky = null;
        GameObject existing = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == "Moving Sky") existing = root;
            foreach (var pb in root.GetComponentsInChildren<ParallaxBackground>(true))
                if (pb.name == "SKY") oldSky = pb.gameObject;
        }
        if (oldSky == null) { Debug.LogError("[Polish] SKY object not found in Gameplay."); SaveAndClose(scene, wasOpen); return; }

        var srOld = oldSky.GetComponent<SpriteRenderer>();
        GameObject go = existing != null ? existing : new GameObject("Moving Sky");
        if (existing == null) SceneManager.MoveGameObjectToScene(go, scene);
        go.transform.position = new Vector3(0f, 0f, 10f);

        var layer = go.GetComponent<CloudLayer>();
        if (layer == null) layer = go.AddComponent<CloudLayer>();
        layer.sprite = srOld.sprite;
        layer.scale = new Vector2(oldSky.transform.lossyScale.x, oldSky.transform.lossyScale.y);
        layer.parallax = 0.92f;
        layer.driftSpeed = 0.35f;
        layer.gap = 0f;
        layer.verticalFollow = 0f;
        layer.tint = srOld.color;
        layer.sortingLayerName = srOld.sortingLayerName;
        layer.sortingOrder = srOld.sortingOrder;
        EditorUtility.SetDirty(layer);

        oldSky.SetActive(false);
        SaveAndClose(scene, wasOpen);
        Debug.Log("[Polish] Moving Sky added to Gameplay (old SKY switched off, not deleted).");
    }

    private static Scene OpenGameplay(out bool wasOpen)
    {
        Scene s = SceneManager.GetSceneByPath(ScenePath);
        wasOpen = s.IsValid() && s.isLoaded;
        return wasOpen ? s : EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
    }

    private static void SaveAndClose(Scene scene, bool wasOpen)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
    }
}
