using TMPro;
using UnityEngine;

/// <summary>
/// FINAL UI (Cat Runner): everything the final UI layer needs at runtime - the on/off switch,
/// the pixel font and the sprites. The asset lives in Assets/Polish/Resources/CRFinalKit.asset and is
/// filled by Tools > Polish > Final UI > Setup. Turning "on" off brings back the previous UI exactly.
/// </summary>
public class CRFinalKit : ScriptableObject
{
    [Tooltip("Turns the final UI layer (pause, settings, countdown, speed meter, paw stamps, new Game Over card) on or off.")]
    public bool on = true;

    [Header("Font")]
    public TMP_FontAsset font;
    public Material outline;
    public Material pinkOutline;

    [Header("Kit sprites (CatRunnerUI.png)")]
    public Sprite panelCream;
    public Sprite panelPink;
    public Sprite panelTan;
    public Sprite panelBeige;
    public Sprite iconPlay;
    public Sprite iconX;
    public Sprite iconPaw;
    public Sprite iconCatface;
    public Sprite catSleeping;
    public Sprite coin;

    [Header("Final UI sprites (CatRunnerUI2.png)")]
    [Tooltip("Paw stamps: white, grey, ginger, dark, blue.")]
    public Sprite[] paws = new Sprite[5];
    public Sprite pawKnob;
    public Sprite tilePause;
    public Sprite tileGear;
    public Sprite tileRestart;
    public Sprite tileHome;
    public Sprite tileMusic;
    public Sprite tileSound;
    public Sprite tileShake;
    public Sprite tileThree;
    public Sprite tileEye;
    public Sprite tileFull;
    public Sprite chevron;
    public Sprite white;
    public Sprite stampRing;
}
