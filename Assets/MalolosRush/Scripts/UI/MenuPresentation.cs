using UnityEngine;
using UnityEngine.UI;

/// <summary>Presentation assets for Home, ME and Customize. No gameplay or save behavior.</summary>
public static class MenuPresentation
{
    static Sprite male, female, flowers, circle;
    static Sprite malePhoto, femalePhoto, flowersPhoto;
    static MenuPresentationArt art;
    public static MenuPresentationArt Art
    {
        get { if (art == null) art = Resources.Load<MenuPresentationArt>("MenuRefresh_v01/MenuPresentationArt"); return art; }
    }
    static string dpKey; static Sprite dpSprite;
    /// <summary>Pre-rendered display photo (DP) of the equipped outfit, made by Tools > Malolos Rush > Generate Profile Photos.
    /// A plain image: the ME page never builds a 3D model, so it opens instantly.</summary>
    static Sprite EquippedDp()
    {
        string id = SkinShop.GetEquippedId();
        if (string.IsNullOrEmpty(id)) return null;
        string key = id + (WardrobeSelection.IsFemale(id) && HeadwearSelection.IsFlowersEquipped ? "_Flowers" : "");
        if (key != dpKey) { dpSprite = Resources.Load<Sprite>("MenuRefresh_v01/DP/DP_" + key); dpKey = key; }
        return dpSprite;
    }

    public static Sprite CurrentPhoto
    {
        get
        {
            var dp = EquippedDp();
            if (dp != null) return dp;
            if (WardrobeSelection.IsFemale(SkinShop.GetEquippedId()))
            {
                if (HeadwearSelection.IsFlowersEquipped)
                {
                    if (flowersPhoto == null) flowersPhoto = Resources.Load<Sprite>("MenuRefresh_v01/Photo_Female_Flowers");
                    return flowersPhoto;
                }
                if (femalePhoto == null) femalePhoto = Resources.Load<Sprite>("MenuRefresh_v01/Photo_Female");
                return femalePhoto;
            }
            // 28 Oct: front-facing render of the real default student (the old side-view art is kept as Photo_Male).
            if (malePhoto == null) malePhoto = Resources.Load<Sprite>("MenuRefresh_v01/Photo_Male_Front");
            if (malePhoto == null) malePhoto = Resources.Load<Sprite>("MenuRefresh_v01/Photo_Male");
            return malePhoto;
        }
    }

    public static void Backdrop(RectTransform design, Sprite sprite)
    {
        if (sprite == null) return;
        var image = design.Find("Backdrop").GetComponent<Image>();
        image.sprite = sprite; image.color = Color.white; image.preserveAspect = false;
        var bar = design.Find("TopBar").GetComponent<Image>();
        bar.color = new Color(MalolosUI.Ink.r, MalolosUI.Ink.g, MalolosUI.Ink.b, .94f);
        foreach (var graphic in bar.GetComponentsInChildren<Image>())
            if (graphic.name == "Drip" || graphic.name == "DripEnd") graphic.color = bar.color;
        var bottom = design.Find("BottomBar").GetComponent<Image>();
        bottom.color = new Color(MalolosUI.Ink.r, MalolosUI.Ink.g, MalolosUI.Ink.b, .85f);
    }

    public static RectTransform Paper(Transform parent, string name, out RectTransform face)
    {
        var card = MalolosUI.Chunky(parent, name, new Color32(255, 242, 220, 255), new Color32(193, 171, 136, 255),
            out face, 4, 3, null, false);
        var gloss = face.Find("Gloss"); if (gloss != null) gloss.gameObject.SetActive(false);
        return card;
    }

    public static void Tape(Transform parent, float x, float y, float angle = -8)
    {
        var tape = MalolosUI.Img(parent, "Tape", null, new Color(1, .87f, .62f, .72f)).rectTransform;
        MalolosUI.PlaceC(tape, x, y, 100, 24); tape.localEulerAngles = new Vector3(0, 0, angle);
    }
    public static Sprite CurrentPortrait
    {
        get
        {
            if (WardrobeSelection.IsFemale(SkinShop.GetEquippedId()))
            {
                if (HeadwearSelection.IsFlowersEquipped)
                {
                    if (flowers == null) flowers = Resources.Load<Sprite>("MenuRefresh_v01/Portrait_Female_Flowers");
                    return flowers;
                }
                if (female == null) female = Resources.Load<Sprite>("MenuRefresh_v01/Portrait_Female");
                return female;
            }
            if (male == null) male = Resources.Load<Sprite>("MenuRefresh_v01/Portrait_Male");
            return male;
        }
    }

    public static Sprite Circle
    {
        get
        {
            if (circle != null) return circle;
            var texture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            texture.name = "Menu circle"; texture.hideFlags = HideFlags.DontSave;
            texture.wrapMode = TextureWrapMode.Clamp;
            var colors = new Color[4096];
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
                colors[y * 64 + x] = new Color(1, 1, 1, Mathf.Clamp01(31.5f - new Vector2(x - 31.5f, y - 31.5f).magnitude));
            texture.SetPixels(colors); texture.Apply();
            circle = Sprite.Create(texture, new Rect(0, 0, 64, 64), new Vector2(.5f, .5f), 64);
            circle.hideFlags = HideFlags.DontSave;
            return circle;
        }
    }

    public static Image Portrait(Transform parent, string name, Sprite portrait)
    {
        var border = MalolosUI.Img(parent, name, Circle, MalolosUI.Ink);
        border.type = Image.Type.Simple; border.preserveAspect = false;
        var ring = MalolosUI.Img(border.transform, "Gold", Circle, MalolosUI.Yellow);
        MalolosUI.Stretch(ring.rectTransform, 4); ring.preserveAspect = false;
        var face = MalolosUI.Img(ring.transform, "PortraitMask", Circle, MalolosUI.Sky);
        MalolosUI.Stretch(face.rectTransform, 4); face.preserveAspect = false;
        face.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        var image = MalolosUI.Img(face.transform, "Portrait", portrait, Color.white);
        MalolosUI.Stretch(image.rectTransform); image.preserveAspect = false;
        return image;
    }
}
