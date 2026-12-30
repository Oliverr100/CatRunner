using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// POLISH helper (editor only, read-only): writes a plain-text description of the level chunks,
/// the player physics and the sky into Temp/PolishReport.txt. Used to plan the level-variety and
/// cloud polish. It changes nothing in the project.
/// </summary>
public static class PolishInspector
{
    [MenuItem("Tools/Polish/Write Level Report")]
    public static void WriteReport()
    {
        var sb = new StringBuilder();

        // ---------------------------------------------------------------- chunk prefabs
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!Path.GetFileName(path).StartsWith("LevelChunk")) continue;
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                sb.AppendLine("=== PREFAB " + path + "  guid " + guid);
                DescribeTree(root.transform, "", sb);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ---------------------------------------------------------------- gameplay scene (opened additively, never saved)
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/Gameplay.unity", OpenSceneMode.Additive);
        try
        {
            sb.AppendLine("=== SCENE Gameplay");
            sb.AppendLine("Physics2D.gravity " + Physics2D.gravity);
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                sb.AppendLine("ROOT " + go.name + " active=" + go.activeSelf + " pos=" + go.transform.position + " scale=" + go.transform.localScale
                              + " comps=" + string.Join(",", go.GetComponents<Component>().Where(c => c != null).Select(c => c.GetType().Name)));
            }
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                foreach (var pm in go.GetComponentsInChildren<PlayerMovement>(true))
                {
                    var rb = pm.GetComponent<Rigidbody2D>();
                    sb.AppendLine("PLAYER " + pm.name + " pos=" + pm.transform.position + " moveSpeed=" + pm.moveSpeed + " jumpForce=" + pm.jumpForce
                                  + " gravityScale=" + (rb ? rb.gravityScale.ToString() : "-") + " colliders=" + string.Join(",", pm.GetComponents<Collider2D>().Select(c => c.GetType().Name + c.bounds.size)));
                }
                foreach (var lg in go.GetComponentsInChildren<LevelGenerator>(true))
                    sb.AppendLine("LEVELGEN " + lg.name + " prefab=" + (lg.levelChunkPrefab ? lg.levelChunkPrefab.name : "-") + " width=" + lg.chunkWidth + " lookAhead=" + lg.spawnLookAheadDistance);
                foreach (var cam in go.GetComponentsInChildren<Camera>(true))
                    sb.AppendLine("CAMERA " + cam.name + " ortho=" + cam.orthographic + " size=" + cam.orthographicSize + " pos=" + cam.transform.position + " bg=" + cam.backgroundColor);
                foreach (var pb in go.GetComponentsInChildren<ParallaxBackground>(true))
                {
                    sb.AppendLine("PARALLAX on " + pb.name);
                    DescribeTree(pb.transform, "  ", sb);
                }
                foreach (var sr in go.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (sr.sortingOrder > -5 && !sr.name.ToLower().Contains("sky") && !sr.name.ToLower().Contains("background")) continue;
                    sb.AppendLine("BACKSPRITE " + PathOf(sr.transform) + " sprite=" + (sr.sprite ? AssetDatabase.GetAssetPath(sr.sprite) + ":" + sr.sprite.name : "-")
                                  + " order=" + sr.sortingOrder + " layer=" + sr.sortingLayerName + " bounds=" + sr.bounds + " color=" + sr.color);
                }
            }
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
        }

        // ---------------------------------------------------------------- cloud sprites available
        const string cloudFolder = "Assets/free-sky-with-clouds-background-pixel-art-set/Clouds";   // optional pack, not in the repo
        string[] cloudGuids = AssetDatabase.IsValidFolder(cloudFolder) ? AssetDatabase.FindAssets("t:Sprite", new[] { cloudFolder }) : new string[0];
        foreach (string guid in cloudGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.Contains("__MACOSX")) continue;
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sp != null) sb.AppendLine("CLOUDSPRITE " + path + " size=" + sp.bounds.size + " ppu=" + sp.pixelsPerUnit + " pivot=" + sp.pivot);
        }

        Directory.CreateDirectory("Temp");
        File.WriteAllText("Temp/PolishReport.txt", sb.ToString());
        Debug.Log("[Polish] Level report written to Temp/PolishReport.txt (" + sb.Length + " characters).");
    }

    private static void DescribeTree(Transform t, string indent, StringBuilder sb)
    {
        var comps = t.GetComponents<Component>().Where(c => c != null && !(c is Transform)).Select(c => c.GetType().Name);
        sb.AppendLine(indent + t.name + " tag=" + t.tag + " active=" + t.gameObject.activeSelf + " lpos=" + t.localPosition + " lscale=" + t.localScale + " [" + string.Join(",", comps) + "]");

        var sr = t.GetComponent<SpriteRenderer>();
        if (sr != null && sr.sprite != null)
            sb.AppendLine(indent + "  sprite=" + AssetDatabase.GetAssetPath(sr.sprite) + ":" + sr.sprite.name + " size=" + sr.sprite.bounds.size + " order=" + sr.sortingOrder);

        foreach (var col in t.GetComponents<Collider2D>())
        {
            string extra = col is BoxCollider2D b ? " size=" + b.size + " offset=" + b.offset : (col is CircleCollider2D c ? " r=" + c.radius : "");
            sb.AppendLine(indent + "  collider " + col.GetType().Name + " trigger=" + col.isTrigger + extra);
        }

        var tm = t.GetComponent<Tilemap>();
        if (tm != null)
        {
            tm.CompressBounds();
            sb.AppendLine(indent + "  TILEMAP bounds=" + tm.cellBounds + " cellSize=" + tm.layoutGrid.cellSize);
            foreach (var p in tm.cellBounds.allPositionsWithin)
            {
                TileBase tile = tm.GetTile(p);
                if (tile == null) continue;
                sb.AppendLine(indent + "  cell " + p.x + "," + p.y + " " + tile.name);
            }
        }

        foreach (Transform child in t) DescribeTree(child, indent + "  ", sb);
    }

    private static string PathOf(Transform t)
    {
        return t.parent == null ? t.name : PathOf(t.parent) + "/" + t.name;
    }
}
