using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// FINAL UI (Cat Runner): the SETTINGS card (opened from the main menu and from the pause menu).
/// MUSIC and SOUND sliders, SCREEN SHAKE, COUNTDOWN and CONTROLS HINT on/off. Saved in PlayerPrefs.
/// </summary>
public class CRSettingsPanel : MonoBehaviour
{
    public Action Closed;
    public bool IsOpen => gameObject.activeSelf;

    private RectTransform card;
    private CRSlider music, sfx;
    private readonly List<Action> refreshers = new List<Action>();
    private Coroutine anim;

    public static CRSettingsPanel Create(Transform parent, Vector2 pos)
    {
        var k = CRFinal.Kit;
        var card = CRUI.At(CRUI.Node("Settings Card", parent), pos, new Vector2(800f, 860f));
        CRUI.Panel(card, k.panelCream, 6f, true);
        var p = card.gameObject.AddComponent<CRSettingsPanel>();
        p.card = card;
        p.Build();
        card.gameObject.SetActive(false);
        return p;
    }

    private void Build()
    {
        var k = CRFinal.Kit;
        CRUI.Text(CRUI.TopMid(CRUI.Node("Title", card), new Vector2(0f, -100f), new Vector2(760f, 130f)), "SETTINGS", 116f, CRUI.Brown);

        music = SliderRow(0, k.tileMusic, "MUSIC", CRSettings.Music, v => CRSettings.Music = v, null);
        sfx = SliderRow(1, k.tileSound, "SOUND", CRSettings.Sfx, v => CRSettings.Sfx = v,
                        () => SfxPlayer.Play(ProceduralSfx.Pop, 0.8f));
        ToggleRow(2, k.tileShake, "SCREEN SHAKE", () => CRSettings.Shake, v => CRSettings.Shake = v);
        ToggleRow(3, k.tileThree, "COUNTDOWN", () => CRSettings.Countdown, v => CRSettings.Countdown = v);
        ToggleRow(4, k.tileEye, "CONTROLS HINT", () => CRSettings.Hints, v => CRSettings.Hints = v);

        var back = CRUI.Button(card, "Back Button", k.panelBeige, k.iconX, "BACK", new Vector2(320f, 104f), 72f, Close);
        CRUI.TopMid((RectTransform)back.transform, new Vector2(0f, -762f), new Vector2(320f, 104f));
    }

    private RectTransform Row(int i, Sprite icon, string label)
    {
        var row = CRUI.TopLeft(CRUI.Node("Row " + label, card), new Vector2(32f, -172f - i * 100f), new Vector2(740f, 84f));
        CRUI.Img(CRUI.Place(CRUI.Node("Icon", row), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(72f, 72f)), icon);
        CRUI.Text(CRUI.Place(CRUI.Node("Label", row), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(92f, 4f), new Vector2(330f, 70f)),
                  label, 54f, CRUI.Brown, TMPro.TextAlignmentOptions.Left);
        return row;
    }

    private CRSlider SliderRow(int i, Sprite icon, string label, float value, Action<float> set, Action released)
    {
        var k = CRFinal.Kit;
        var row = Row(i, icon, label);
        var track = CRUI.Place(CRUI.Node("Track", row), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(408f, 0f), new Vector2(220f, 48f));
        CRUI.Panel(track, k.panelBeige, 4f, true);
        var area = CRUI.Stretch(CRUI.Node("Fill Area", track));
        area.offsetMin = new Vector2(10f, 14f);
        area.offsetMax = new Vector2(-10f, -12f);
        var fill = CRUI.Node("Fill", area);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = new Vector2(value, 1f);
        fill.offsetMin = fill.offsetMax = Vector2.zero;
        CRUI.Solid(fill, CRUI.BarFill);
        var knob = CRUI.Node("Knob", area);
        knob.pivot = new Vector2(0.5f, 0.5f);
        knob.sizeDelta = CRUI.IconSize(k.pawKnob, 3.6f);
        knob.anchoredPosition = new Vector2(0f, 2f);
        CRUI.Img(knob, k.pawKnob);
        var val = CRUI.Text(CRUI.Place(CRUI.Node("Value", row), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(668f, 4f), new Vector2(80f, 60f)),
                            "100%", 42f, CRUI.Brown, TMPro.TextAlignmentOptions.Right);

        var s = track.gameObject.AddComponent<CRSlider>();
        s.track = area;
        s.fill = fill;
        s.knob = knob;
        s.valueText = val;
        s.onChanged = v => set(v);
        s.onReleased = released;
        s.Set(value, false);
        return s;
    }

    private void ToggleRow(int i, Sprite icon, string label, Func<bool> get, Action<bool> set)
    {
        var k = CRFinal.Kit;
        var row = Row(i, icon, label);
        Image onImg = null, offImg = null;
        CanvasGroup onG = null, offG = null;

        void Make(string text, float x, bool value)
        {
            var rt = CRUI.Place(CRUI.Node(text, row), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(x, 0f), new Vector2(124f, 64f));
            var img = CRUI.Panel(rt, k.panelBeige, 4f, true);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
            rt.gameObject.AddComponent<UiButtonSfx>();
            var t = CRUI.Text(CRUI.Stretch(CRUI.Node("Text", rt)), text, 44f, CRUI.Brown);
            t.rectTransform.offsetMin = new Vector2(0f, 8f);
            b.onClick.AddListener(() => { set(value); RefreshAll(); });
            if (value) { onImg = img; onG = CRUI.Group(rt); } else { offImg = img; offG = CRUI.Group(rt); }
        }

        Make("ON", 470f, true);
        Make("OFF", 606f, false);
        refreshers.Add(() =>
        {
            bool v = get();
            onImg.sprite = v ? k.panelPink : k.panelBeige;
            offImg.sprite = v ? k.panelBeige : k.panelPink;
            onG.alpha = v ? 1f : 0.55f;
            offG.alpha = v ? 0.55f : 1f;
        });
    }

    private void RefreshAll()
    {
        foreach (var r in refreshers) r();
        if (music != null) music.Set(CRSettings.Music, false);
        if (sfx != null) sfx.Set(CRSettings.Sfx, false);
    }

    public void Open()
    {
        gameObject.SetActive(true);
        RefreshAll();
        if (anim != null) StopCoroutine(anim);
        anim = StartCoroutine(Pop());
    }

    public void Close()
    {
        if (!IsOpen) return;
        CRSettings.Save();
        gameObject.SetActive(false);
        Closed?.Invoke();
    }

    private IEnumerator Pop()
    {
        float t = 0f;
        while (t < 0.3f)
        {
            t += Time.unscaledDeltaTime;
            card.localScale = Vector3.one * Mathf.LerpUnclamped(0.75f, 1f, CRUI.BackOut(t / 0.3f));
            yield return null;
        }
        card.localScale = Vector3.one;
    }
}
