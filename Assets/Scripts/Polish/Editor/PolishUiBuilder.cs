using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

/// <summary>
/// POLISH (UI redesign), editor only.
///
/// Tools > Polish > Build New UI
///   Builds the "cute pixel cat" UI with the CatUIFree kit and the Jersey 15 pixel font:
///   main menu, in-game score and the Game Over card. The old UI is NOT deleted, only switched off,
///   and the buttons / score keep using the same game code. Running it again rebuilds the new UI.
///
/// Tools > Polish > Use Old UI  /  Use New UI
///   Switches between the two at any time (both scenes are updated and saved).
/// </summary>
public static class PolishUiBuilder
{
    private const string SheetPath = "Assets/Polish/UI/CatRunnerUI.png";
    private const string TtfPath = "Assets/Polish/UI/Fonts/Jersey15-Regular.ttf";
    private const string FontPath = "Assets/Polish/Resources/PolishUiFont.asset";
    private const string OutlinePath = "Assets/Polish/Resources/PolishUiFontOutline.mat";
    private const string PinkOutlinePath = "Assets/Polish/Resources/PolishUiFontPinkOutline.mat";
    private const string MenuScenePath = "Assets/Scenes/MainMenu.unity";
    private const string GameScenePath = "Assets/Scenes/Gameplay.unity";
    private const string SkyPath = "Assets/Sunny Land Collection Files/Sunny Land Collection Files/Assets/Environments/SunnyLand/Layers/back.png";
    private const string RunPath = "Assets/XmasCatFree/XmasCatFree/Run.png";
    private const string BoxPath = "Assets/CatPackFree/CatPackFree/Box3.png";
    private const string TilesPath = "Assets/MorningAdventuresV2/MorningAdventuresV2/MorningSheet.png";

    private const string MenuRoot = "NewUI_Menu";
    private const string HudRoot = "NewUI_HUD";
    private const string GameOverRoot = "NewUI_GameOver";
    private const string OldCanvas = "Canvas";

    private const float PanelPx = 6f;   // one kit pixel = 6 UI pixels on panels
    private const float IconPx = 5f;    // and 5 on icons

    private static readonly Color Brown = Rgb(110, 78, 64);
    private static readonly Color Dark = Rgb(74, 50, 40);
    private static readonly Color Cream = Rgb(255, 246, 240);
    private static readonly Color PinkLine = Rgb(132, 105, 96);

    private static Color Rgb(int r, int g, int b, int a = 255) => new Color(r / 255f, g / 255f, b / 255f, a / 255f);

    // ------------------------------------------------------------------ assets

    private static SpriteMetaData Meta(string name, int x, int y, int w, int h, int l, int b, int r, int t)
    {
        return new SpriteMetaData
        {
            name = name,
            rect = new Rect(x, y, w, h),
            border = new Vector4(l, b, r, t),
            alignment = (int)SpriteAlignment.Center,
            pivot = new Vector2(0.5f, 0.5f),
        };
    }

    private static Dictionary<string, Sprite> ImportSheet()
    {
        var ti = (TextureImporter)AssetImporter.GetAtPath(SheetPath);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Multiple;
        ti.spritePixelsPerUnit = 100;
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
#pragma warning disable 618
        ti.spritesheet = new[]
        {
            Meta("panel_cream", 0, 50, 14, 14, 3, 4, 3, 3),
            Meta("panel_pink", 16, 50, 14, 14, 3, 4, 3, 3),
            Meta("panel_tan", 32, 50, 14, 14, 3, 4, 3, 3),
            Meta("panel_beige", 48, 50, 14, 14, 3, 4, 3, 3),
            Meta("icon_play", 64, 50, 14, 14, 0, 0, 0, 0),
            Meta("icon_x", 80, 50, 14, 14, 0, 0, 0, 0),
            Meta("icon_paw", 96, 50, 15, 14, 0, 0, 0, 0),
            Meta("icon_catface", 0, 30, 21, 18, 0, 0, 0, 0),
            Meta("cat_sleeping", 24, 16, 43, 32, 0, 0, 0, 0),
        };
#pragma warning restore 618
        ti.SaveAndReimport();
        return Sprites(SheetPath);
    }

    private static Dictionary<string, Sprite> Sprites(string path)
    {
        var d = new Dictionary<string, Sprite>();
        foreach (var s in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()) d[s.name] = s;
        return d;
    }

    private static Sprite[] Frames(string path, string prefix)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
            .Where(s => s.name.StartsWith(prefix))
            .OrderBy(s => int.TryParse(s.name.Substring(prefix.Length), out int n) ? n : 0)
            .ToArray();
    }

    private static TMP_FontAsset EnsureFont()
    {
        var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (fa != null) return fa;

        var font = AssetDatabase.LoadAssetAtPath<Font>(TtfPath);
        fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false);
        fa.name = "PolishUiFont";
        string chars = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~";
        fa.TryAddCharacters(chars, out string missing);
        if (!string.IsNullOrEmpty(missing)) Debug.LogWarning("[Polish] Font is missing: " + missing);
        fa.atlasPopulationMode = AtlasPopulationMode.Static;

        AssetDatabase.CreateAsset(fa, FontPath);
        fa.atlasTexture.name = "PolishUiFont Atlas";
        AssetDatabase.AddObjectToAsset(fa.atlasTexture, fa);
        fa.material.name = "PolishUiFont Material";
        AssetDatabase.AddObjectToAsset(fa.material, fa);
        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(FontPath);
        return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
    }

    private static Material EnsureOutline(string path, TMP_FontAsset fa, Color line, float width)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool isNew = m == null;
        if (isNew) m = new Material(fa.material);
        m.shader = fa.material.shader;
        m.SetTexture("_MainTex", fa.atlasTexture);
        m.SetFloat("_OutlineWidth", width);
        m.SetColor("_OutlineColor", line);
        m.SetFloat("_FaceDilate", width * 0.5f);
        m.EnableKeyword("OUTLINE_ON");
        m.EnableKeyword("UNDERLAY_ON");
        m.SetColor("_UnderlayColor", line);
        m.SetFloat("_UnderlayOffsetX", 0f);
        m.SetFloat("_UnderlayOffsetY", -0.8f);
        m.SetFloat("_UnderlayDilate", width * 1.5f);
        m.SetFloat("_UnderlaySoftness", 0f);
        if (isNew) AssetDatabase.CreateAsset(m, path);
        else EditorUtility.SetDirty(m);
        return m;
    }

    // ------------------------------------------------------------------ small UI helpers

    private static RectTransform Node(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    private static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    private static RectTransform Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    private static Image Img(RectTransform rt, Sprite s, bool sliced = false, bool raycast = false)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = s;
        img.raycastTarget = raycast;
        if (sliced)
        {
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f / PanelPx;
        }
        else img.preserveAspect = true;
        return img;
    }

    private static TextMeshProUGUI Txt(RectTransform rt, string text, float size, Color color, TMP_FontAsset font, Material mat, TextAlignmentOptions align)
    {
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font;
        if (mat != null) t.fontSharedMaterial = mat;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.enableWordWrapping = false;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        return t;
    }

    private static Vector2 IconSize(Sprite s, float px) => new Vector2(s.rect.width * px, s.rect.height * px);

    private static Canvas NewCanvas(string name, Scene scene, int order)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        SceneManager.MoveGameObjectToScene(go, scene);
        go.layer = LayerMask.NameToLayer("UI");
        var c = go.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = order;
        var cs = go.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        cs.matchWidthOrHeight = 0.5f;
        return c;
    }

    private static Button MakeButton(Transform parent, string name, Sprite panel, Sprite icon, string label, Vector2 size, float fontSize, TMP_FontAsset font)
    {
        var rt = Node(name, parent);
        rt.sizeDelta = size;
        var img = Img(rt, panel, true, true);
        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        var colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = Color.white;
        colors.selectedColor = Color.white;
        colors.pressedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
        colors.fadeDuration = 0.08f;
        btn.colors = colors;
        var nav = btn.navigation;
        nav.mode = Navigation.Mode.None;
        btn.navigation = nav;
        var sfx = rt.gameObject.AddComponent<UiButtonSfx>();
        sfx.animateScale = true;
        var le = rt.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = size.x;
        le.preferredHeight = size.y;

        var ic = Node("Icon", rt);
        Place(ic, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(30f, 6f), IconSize(icon, IconPx));
        Img(ic, icon);

        var lb = Stretch(Node("Label", rt));
        lb.offsetMin = new Vector2(30f + icon.rect.width * IconPx, 12f);
        lb.offsetMax = new Vector2(-16f, 0f);
        Txt(lb, label, fontSize, Brown, font, null, TextAlignmentOptions.Center);
        return btn;
    }

    // ------------------------------------------------------------------ scenes

    private static Scene Open(string path, out bool wasOpen)
    {
        Scene s = SceneManager.GetSceneByPath(path);
        wasOpen = s.IsValid() && s.isLoaded;
        return wasOpen ? s : EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
    }

    private static void SaveClose(Scene s, bool wasOpen)
    {
        EditorSceneManager.MarkSceneDirty(s);
        EditorSceneManager.SaveScene(s);
        if (!wasOpen) EditorSceneManager.CloseScene(s, true);
    }

    private static GameObject Root(Scene s, string name) => s.GetRootGameObjects().FirstOrDefault(g => g.name == name);

    private static T Find<T>(Scene s) where T : Component =>
        s.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true)).FirstOrDefault();

    private static void Remove(Scene s, string name)
    {
        foreach (var g in s.GetRootGameObjects().Where(g => g.name == name).ToList()) Object.DestroyImmediate(g);
    }

    private static Component Child(GameObject root, string name)
    {
        if (root == null) return null;
        var t = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == name);
        return t;
    }

    // ------------------------------------------------------------------ build

    [MenuItem("Tools/Polish/Build New UI")]
    public static void BuildNewUi()
    {
        var kit = ImportSheet();
        var font = EnsureFont();
        var outline = EnsureOutline(OutlinePath, font, Dark, 0.32f);
        var pinkOutline = EnsureOutline(PinkOutlinePath, font, PinkLine, 0.22f);
        AssetDatabase.SaveAssets();

        var sky = AssetDatabase.LoadAllAssetsAtPath(SkyPath).OfType<Sprite>().FirstOrDefault();
        var tiles = Sprites(TilesPath);
        var run = Frames(RunPath, "Run_");
        var box = Frames(BoxPath, "Box3_");

        BuildMenu(kit, font, outline, sky, tiles, run, box);
        BuildGameplay(kit, font, outline, pinkOutline, tiles);
        Debug.Log("[Polish] New UI built (old UI kept but switched off). Tools > Polish > Use Old UI switches back.");
    }

    private static void BuildMenu(Dictionary<string, Sprite> kit, TMP_FontAsset font, Material outline, Sprite sky,
                                  Dictionary<string, Sprite> tiles, Sprite[] run, Sprite[] box)
    {
        Scene s = Open(MenuScenePath, out bool wasOpen);
        Remove(s, MenuRoot);
        var canvas = NewCanvas(MenuRoot, s, 0);
        var root = (RectTransform)canvas.transform;

        // drifting sky, the same picture as in the game
        var skyRt = Stretch(Node("Sky", root));
        var strip = skyRt.gameObject.AddComponent<UiScrollStrip>();
        strip.sprite = sky;
        strip.speed = 18f;

        // ground strip
        var ground = Node("Ground", root);
        ground.anchorMin = new Vector2(0f, 0f);
        ground.anchorMax = new Vector2(1f, 0f);
        ground.pivot = new Vector2(0.5f, 0f);
        ground.anchoredPosition = new Vector2(0f, 124f);
        ground.sizeDelta = new Vector2(0f, 96f);
        for (int i = 0; i < 32; i++)
        {
            var tile = Place(Node("Tile " + i, ground), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(-480f + i * 96f, 0f), new Vector2(96f, 96f));
            Img(tile, (i / 4) % 2 == 1 ? tiles["MorningSheet_7"] : tiles["MorningSheet_4"]).preserveAspect = false;
        }

        // running cat, coins, sleeping cat
        var cat = Place(Node("Running Cat", root), new Vector2(0f, 0f), new Vector2(0.5f, 0f), new Vector2(330f, 220f), new Vector2(189f, 182f));
        Img(cat, run.Length > 0 ? run[0] : null);
        cat.gameObject.AddComponent<UiFlipbook>().frames = run;
        cat.GetComponent<UiFlipbook>().fps = 12f;

        Vector2[] coins = { new Vector2(450f, 380f), new Vector2(520f, 430f), new Vector2(590f, 380f) };
        for (int i = 0; i < coins.Length; i++)
        {
            var c = Place(Node("Coin " + (i + 1), root), new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), coins[i], new Vector2(80f, 80f));
            Img(c, tiles["MorningSheet_30"]);
            var f = c.gameObject.AddComponent<UiFloat>();
            f.height = 10f;
            f.speed = 3f;
            f.phase = i * 0.9f;
        }

        var nap = Place(Node("Sleeping Cat", root), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(-360f, 212f), IconSize(kit["cat_sleeping"], 5f));
        Img(nap, kit["cat_sleeping"]);

        // title + cat in a box
        var title = Place(Node("Title", root), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-40f, 340f), new Vector2(1400f, 260f));
        Txt(title, "CAT RUNNER", 245f, Cream, font, outline, TextAlignmentOptions.Center);
        var tf = title.gameObject.AddComponent<UiFloat>();
        tf.height = 6f;
        tf.speed = 1.6f;

        var boxCat = Place(Node("Cat In Box", root), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(560f, 420f), new Vector2(160f, 160f));
        Img(boxCat, box.Length > 0 ? box[0] : null);
        boxCat.gameObject.AddComponent<UiFlipbook>().frames = box;
        boxCat.GetComponent<UiFlipbook>().fps = 4f;

        // button card (shrinks automatically when Exit is hidden in the WebGL build)
        var panel = Place(Node("Button Card", root), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(620f, 380f));
        Img(panel, kit["panel_cream"], true);
        var vlg = panel.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(70, 70, 60, 54);
        vlg.spacing = 23f;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = vlg.childControlHeight = true;
        vlg.childForceExpandWidth = vlg.childForceExpandHeight = false;
        var fit = panel.gameObject.AddComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var play = MakeButton(panel, "Play Button", kit["panel_pink"], kit["icon_play"], "PLAY", new Vector2(480f, 132f), 99f, font);
        var exit = MakeButton(panel, "Exit Button", kit["panel_beige"], kit["icon_x"], "EXIT", new Vector2(480f, 112f), 78f, font);
        var exitScript = exit.gameObject.AddComponent<ExitScript>();
        UnityEventTools.AddPersistentListener(exit.onClick, new UnityAction(exitScript.OnExitClick));

        // best score badge
        var badge = Place(Node("Best Badge", root), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -275f), new Vector2(330f, 90f));
        Img(badge, kit["panel_tan"], true);
        var paw = Place(Node("Icon", badge), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, 4f), IconSize(kit["icon_paw"], 4f));
        Img(paw, kit["icon_paw"]);
        var best = Place(Node("Best Text", badge), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(34f, 8f), new Vector2(240f, 80f));
        Txt(best, "BEST  0", 65f, Cream, font, outline, TextAlignmentOptions.Center);
        best.gameObject.AddComponent<UiBestScore>();

        // the game's Menu script now uses the new buttons; the old canvas is switched off
        var menu = Find<Menu>(s);
        if (menu != null)
        {
            var so = new SerializedObject(menu);
            so.FindProperty("playButton").objectReferenceValue = play;
            so.FindProperty("exitButton").objectReferenceValue = exit;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        var old = Root(s, OldCanvas);
        if (old != null) old.SetActive(false);
        SaveClose(s, wasOpen);
    }

    private static void BuildGameplay(Dictionary<string, Sprite> kit, TMP_FontAsset font, Material outline, Material pinkOutline,
                                      Dictionary<string, Sprite> tiles)
    {
        Scene s = Open(GameScenePath, out bool wasOpen);
        Remove(s, HudRoot);
        Remove(s, GameOverRoot);
        Sprite coin = tiles["MorningSheet_30"];

        // ---------------- in-game score
        var hud = (RectTransform)NewCanvas(HudRoot, s, 5).transform;

        var scorePanel = Place(Node("Score Panel", hud), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -36f), new Vector2(380f, 130f));
        Img(scorePanel, kit["panel_cream"], true);
        Img(Place(Node("Coin", scorePanel), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -16f), new Vector2(96f, 96f)), coin);
        Txt(Place(Node("Label", scorePanel), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(142f, -34f), new Vector2(220f, 44f)),
            "SCORE", 46f, Brown, font, null, TextAlignmentOptions.Left);
        var scoreValue = Txt(Place(Node("Score Value", scorePanel), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(142f, -86f), new Vector2(220f, 80f)),
            "0", 100f, Brown, font, null, TextAlignmentOptions.Left);

        var bestPanel = Place(Node("Best Panel", hud), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -44f), new Vector2(330f, 104f));
        Img(bestPanel, kit["panel_tan"], true);
        Img(Place(Node("Cat Face", bestPanel), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(20f, 4f), IconSize(kit["icon_catface"], 4f)), kit["icon_catface"]);
        var bestValue = Txt(Place(Node("Best Value", bestPanel), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(118f, 8f), new Vector2(200f, 70f)),
            "BEST 0", 62f, Cream, font, outline, TextAlignmentOptions.Left);

        // ---------------- Game Over card
        var goCanvas = NewCanvas(GameOverRoot, s, 20);
        var go = (RectTransform)goCanvas.transform;
        var ui = goCanvas.gameObject.AddComponent<CatGameOverUI>();

        var shade = Stretch(Node("Shade", go));
        var shadeImg = shade.gameObject.AddComponent<Image>();
        shadeImg.color = Rgb(50, 32, 26, 150);
        shadeImg.raycastTarget = true;

        var card = Place(Node("Card", go), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -15f), new Vector2(760f, 650f));
        Img(card, kit["panel_cream"], true);
        Img(Place(Node("Sleeping Cat", card), new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, -26f), IconSize(kit["cat_sleeping"], 5f)), kit["cat_sleeping"]);
        Txt(Place(Node("Title", card), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -95f), new Vector2(700f, 140f)),
            "GAME OVER", 130f, Brown, font, null, TextAlignmentOptions.Center);

        var ribbon = Place(Node("New Best Ribbon", card), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -183f), new Vector2(300f, 66f));
        Img(ribbon, kit["panel_pink"], true);
        Txt(Place(Node("Text", ribbon), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(300f, 60f)),
            "NEW BEST!", 52f, Cream, font, pinkOutline, TextAlignmentOptions.Center);

        RectTransform Row(string name, float y, Sprite icon, Vector2 iconSize, string label, out TextMeshProUGUI value)
        {
            var row = Place(Node(name, card), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(620f, 84f));
            Img(row, kit["panel_beige"], true);
            Img(Place(Node("Icon", row), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(28f, 5f), iconSize), icon);
            Txt(Place(Node("Label", row), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(140f, 6f), new Vector2(260f, 70f)),
                label, 57f, Brown, font, null, TextAlignmentOptions.Left);
            value = Txt(Place(Node("Value", row), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-40f, 6f), new Vector2(220f, 70f)),
                "0", 73f, Brown, font, null, TextAlignmentOptions.Right);
            return row;
        }

        var row1 = Row("Score Row", -277f, coin, new Vector2(80f, 80f), "SCORE", out var cardScore);
        var row2 = Row("Best Row", -377f, kit["icon_catface"], IconSize(kit["icon_catface"], 4f), "BEST", out var cardBest);

        var retry = MakeButton(card, "Retry Button", kit["panel_pink"], kit["icon_play"], "RETRY", new Vector2(300f, 112f), 70f, font);
        Place((RectTransform)retry.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-160f, -546f), new Vector2(300f, 112f));
        var menuBtn = MakeButton(card, "Menu Button", kit["panel_beige"], kit["icon_paw"], "MENU", new Vector2(300f, 112f), 70f, font);
        Place((RectTransform)menuBtn.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(160f, -546f), new Vector2(300f, 112f));

        ui.shade = shadeImg;
        ui.card = card;
        ui.scoreValue = cardScore;
        ui.bestValue = cardBest;
        ui.newBestRibbon = ribbon.gameObject;
        ui.retryButton = retry;
        ui.menuButton = menuBtn;
        ui.popIn = new[] { ribbon, row1, row2, (RectTransform)retry.transform, (RectTransform)menuBtn.transform };
        goCanvas.gameObject.SetActive(false);

        // ---------------- the game code now talks to the new UI
        var gm = Find<GameManager>(s);
        if (gm != null)
        {
            var so = new SerializedObject(gm);
            so.FindProperty("scoreText").objectReferenceValue = scoreValue;
            so.FindProperty("highScoreText").objectReferenceValue = bestValue;
            so.FindProperty("scoreFormat").stringValue = "{0}";
            so.FindProperty("bestFormat").stringValue = "BEST {0}";
            so.FindProperty("gameOverCard").objectReferenceValue = ui;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        var old = Root(s, OldCanvas);
        if (old != null) old.SetActive(false);
        SaveClose(s, wasOpen);
    }

    // ------------------------------------------------------------------ switch old / new

    [MenuItem("Tools/Polish/Use Old UI")]
    public static void UseOldUi() => Switch(false);

    [MenuItem("Tools/Polish/Use New UI")]
    public static void UseNewUi() => Switch(true);

    private static void Switch(bool useNew)
    {
        // main menu
        Scene m = Open(MenuScenePath, out bool menuOpen);
        var newMenu = Root(m, MenuRoot);
        var oldMenu = Root(m, OldCanvas);
        if (useNew && newMenu == null) { Debug.LogError("[Polish] Build the new UI first (Tools > Polish > Build New UI)."); SaveClose(m, menuOpen); return; }
        if (newMenu != null) newMenu.SetActive(useNew);
        if (oldMenu != null) oldMenu.SetActive(!useNew);
        var menu = Find<Menu>(m);
        if (menu != null)
        {
            var so = new SerializedObject(menu);
            GameObject src = useNew ? newMenu : oldMenu;
            var play = Child(src, useNew ? "Play Button" : "Play");
            var exit = Child(src, useNew ? "Exit Button" : "Exit");
            if (play != null) so.FindProperty("playButton").objectReferenceValue = play.GetComponent<Button>();
            if (exit != null) so.FindProperty("exitButton").objectReferenceValue = exit.GetComponent<Button>();
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        SaveClose(m, menuOpen);

        // gameplay
        Scene g = Open(GameScenePath, out bool gameOpen);
        var newHud = Root(g, HudRoot);
        var newGo = Root(g, GameOverRoot);
        var oldHud = Root(g, OldCanvas);
        if (newHud != null) newHud.SetActive(useNew);
        if (newGo != null) newGo.SetActive(false);
        if (oldHud != null) oldHud.SetActive(!useNew);
        var gm = Find<GameManager>(g);
        if (gm != null)
        {
            var so = new SerializedObject(gm);
            GameObject src = useNew ? newHud : oldHud;
            var score = Child(src, useNew ? "Score Value" : "ScoreText");
            var best = Child(src, useNew ? "Best Value" : "High Score Text");
            if (score != null) so.FindProperty("scoreText").objectReferenceValue = score.GetComponent<TextMeshProUGUI>();
            if (best != null) so.FindProperty("highScoreText").objectReferenceValue = best.GetComponent<TextMeshProUGUI>();
            so.FindProperty("scoreFormat").stringValue = useNew ? "{0}" : "SCORE : {0}";
            so.FindProperty("bestFormat").stringValue = useNew ? "BEST {0}" : "BEST : {0}";
            so.FindProperty("gameOverCard").objectReferenceValue = useNew && newGo != null ? newGo.GetComponent<CatGameOverUI>() : null;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        SaveClose(g, gameOpen);
        Debug.Log("[Polish] Now using the " + (useNew ? "NEW" : "OLD") + " UI.");
    }
}
