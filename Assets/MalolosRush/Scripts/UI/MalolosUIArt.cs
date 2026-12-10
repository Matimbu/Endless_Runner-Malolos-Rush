using TMPro;
using UnityEngine;

/// <summary>
/// Every sprite and font the menu screens use, in one asset (Assets/MalolosRush/UI/Resources/MalolosUIArt.asset)
/// so any scene can build the screens without wiring: <c>MalolosUI.Art</c> loads it from Resources.
/// </summary>
[CreateAssetMenu(menuName = "Malolos Rush/UI Art", fileName = "MalolosUIArt")]
public class MalolosUIArt : ScriptableObject
{
    [Header("Fonts")]
    public TMP_FontAsset titleFont;
    public TMP_FontAsset bodyFont;

    [Header("Surfaces")]
    public Sprite backdrop;
    public Sprite halftone;
    public Sprite splat;
    public Sprite sun;
    public Sprite glow;
    public Sprite gradient;

    [Header("Icons")]
    public Sprite coin;
    public Sprite trophy;
    public Sprite shop;
    public Sprite gear;
    public Sprite help;
    public Sprite power;
    public Sprite star;
    public Sprite relic;
    public Sprite check;
    public Sprite lockIcon;
    public Sprite close;
    public Sprite swipe;

    [Header("Runners and power-ups")]
    public Sprite runnerStudent;
    public Sprite guard;
    public Sprite puMagnet;
    public Sprite puEnergy;
    public Sprite puMotorcycle;
    public Sprite puCrowd;
    public Sprite puAmbulance;

    // 10 Dec 2026 (DON: pick-up HUD icons, not the old ambulance/Cobra/crowd art): sticker icons of the real
    // Malolos pickups (Ensaymada, Inipit, Kalesa, Salakot, Singkaban + the five new ones) in Resources/PowerUpIcons_v02/<type>.png.
    static readonly System.Collections.Generic.Dictionary<PowerUpType, Sprite> themed = new();
    public static Sprite ThemedPowerUp(PowerUpType t)
    {
        if (themed.TryGetValue(t, out var cached)) return cached;
        var tex = Resources.Load<Texture2D>("PowerUpIcons_v02/" + t);
        Sprite s = tex != null ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, .5f), 100f) : null;
        if (s != null) s.name = "PowerUpIcon_" + t;
        themed[t] = s;
        return s;
    }

    public Sprite PowerUp(PowerUpType t)
    {
        var themedIcon = ThemedPowerUp(t);
        if (themedIcon != null) return themedIcon;
        switch (t)
        {
            case PowerUpType.CoinMagnet: return puMagnet;
            case PowerUpType.CobraEnergyDrink: return puEnergy;
            case PowerUpType.Motorcycle: return puMotorcycle;
            case PowerUpType.CrowdEvasion: return puCrowd;
            default: return puAmbulance;
        }
    }
}
