using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>ME wardrobe: local draft choices are committed only by EQUIP.</summary>
public sealed class WardrobeScreen : MenuScreen
{
    public List<SkinDefinition> Skins = new();
    public SkinCatalog Catalog;
    protected override string Title => "CUSTOMIZE";
    protected override string Subtitle => null;
    protected override bool CompactFrame => true;
    protected override bool BackToProfile => true;
    string draftSkin, femaleOutfit, draftHair;
    int tab = 1;
    int outfitGroup;
    bool showDetails;
    RectTransform page;
    string notice;
    ProfileCharacterPreview preview;
    float viewingYaw, tileTop, tileHeight;
    RectTransform popTile, equipButton;
    float selectionAge = 1, confirmationAge = 1;
    bool popSelection;
    Texture2D floorTexture;
    Sprite floorSprite;
    const string OutfitKey = "MalolosRush.FemaleOutfit";

    protected override void BuildContent()
    {
        if (MenuPresentation.Art != null) MenuPresentation.Backdrop(Design, MenuPresentation.Art.classroomBackdrop);
        ConfigureChrome();
        ReadEquipped();
        Draw();
    }

    void ReadEquipped()
    {
        var skin = MenuProgress.Equipped(Skins);
        draftSkin = skin != null ? skin.skinId : WardrobeSelection.MaleStudent;
        femaleOutfit = WardrobeSelection.IsFemale(draftSkin) ? draftSkin
            : PlayerPrefs.GetString(OutfitKey, WardrobeSelection.FemaleUniform);
        if (!WardrobeSelection.IsFemale(femaleOutfit)) femaleOutfit = WardrobeSelection.FemaleUniform;
        draftHair = HeadwearSelection.IsFlowersEquipped ? HeadwearSelection.SingkabanFlowers : HeadwearSelection.None;
        notice = null;
    }

    SkinDefinition Find(string id) => Skins.Find(s => s != null && s.skinId == id);
    bool Female => WardrobeSelection.IsFemale(draftSkin);
    bool Pending
    {
        get
        {
            var saved = MenuProgress.Equipped(Skins);
            string id = saved != null ? saved.skinId : WardrobeSelection.MaleStudent;
            return draftSkin != id || (draftHair == HeadwearSelection.SingkabanFlowers) != HeadwearSelection.IsFlowersEquipped;
        }
    }

    void Draw()
    {
        if (preview != null) { viewingYaw = preview.Yaw; preview.DisposePreview(); }
        if (page != null)
        {
            page.gameObject.SetActive(false);
            if (Application.isPlaying) Destroy(page.gameObject); else DestroyImmediate(page.gameObject);
        }
        page = MalolosUI.Rect(Content, "WardrobePage");
        MalolosUI.Stretch(page);
        float totalHeight = ContentH + 108;
        float viewportHeight = Mathf.Max(500, totalHeight - 152);
        var items = MalolosUI.Rect(page, "WardrobeContent");
        MalolosUI.PlaceC(items, 350, viewportHeight * .5f, 700, viewportHeight);
        Label(items, Summary(), 19, 350, 18, 690, 34, false, Color.white);
        CategoryTabs(items);
        tileTop = viewportHeight - 180;
        float stageHeight = viewportHeight - 330;
        tileHeight = 158;
        var dressingFace = MalolosUI.Rect(items, "DressingRoom");
        MalolosUI.PlaceC(dressingFace, 350, 86 + stageHeight * .5f, 470, stageHeight);
        float floorY = (stageHeight - 54) * .946f + 8;
        Oval(dressingFace, "PlatformEdge", 235, floorY + 16, 404, 45, new Color32(18,40,72,255));
        Oval(dressingFace, "PlatformGoldRim", 235, floorY + 8, 400, 36, MalolosUI.YellowDark);
        Oval(dressingFace, "PlatformTop", 235, floorY + 5, 370, 30, new Color32(62,77,100,255));
        var raw = new GameObject("CharacterPreview", typeof(RectTransform), typeof(RawImage));
        raw.transform.SetParent(dressingFace, false);
        MalolosUI.PlaceC(raw.GetComponent<RectTransform>(), 235, (stageHeight - 54) * .5f, 470, stageHeight - 54);
        preview = raw.AddComponent<ProfileCharacterPreview>();
        preview.Initialize(Find(draftSkin), Catalog, draftHair == HeadwearSelection.SingkabanFlowers, viewingYaw);
        Label(dressingFace, "DRAG TO ROTATE", 18, 235, stageHeight - 55, 210, 42, true, Color.white);
        TurnButton(dressingFace, "TurnLeft", "<", 64, stageHeight - 55, -45);
        TurnButton(dressingFace, "TurnRight", ">", 406, stageHeight - 55, 45);
        SideAction(items, "RandomLook", "RANDOM", "shuffle", 652, stageHeight - 120, RandomLook);
        var tray = MalolosUI.Img(items, "ItemTray", MalolosUI.Rounded,
            new Color32(8,36,78,247)).rectTransform;
        MalolosUI.PlaceC(tray, 350, viewportHeight - 112, 716, 224);
        OutfitTabs(items, viewportHeight - 223);
        if (tab == 0)
        {
            Tile(items, "MaleRunner", "MALE STUDENT", "M", 173, !Female, SkinShop.GetEquippedId() == WardrobeSelection.MaleStudent,
                WardrobeSelection.MaleStudent, () => { draftSkin = WardrobeSelection.MaleStudent; Draw(); });
            Tile(items, "FemaleRunner", "FEMALE STUDENT", "F", 527, Female, WardrobeSelection.IsFemale(SkinShop.GetEquippedId()),
                femaleOutfit, () => { draftSkin = femaleOutfit; Draw(); });
        }
        else if (tab >= 3)
        {
            Availability(items, tab == 3 ? "ACCESSORIES" : tab == 4 ? "SHOES" : "BAG", "Placeholder collection - more items coming soon.");
        }
        else if (tab == 1 && (outfitGroup == 1 || outfitGroup == 3))
        {
            Availability(items, outfitGroup == 1 ? "CASUAL" : "EVENT", "Placeholder collection - more outfits coming soon.");
        }
        else if (!Female)
        {
            var info = MalolosUI.Card(items, "Availability", Color.white, out var infoFace);
            MalolosUI.PlaceC(info, 350, tileTop + 82, 540, 164);
            Label(infoFace, tab == 1 ? "SCHOOL UNIFORM" : "NO ACCESSORY", 29, 270, 34, 504, 44);
            Label(infoFace, tab == 1 ? "The male student currently has one outfit.\nChoose Female Student for more outfits."
                : "Hair accessories currently fit the female student.\nYour female choice is remembered.", 21, 270, 104, 500, 86, false);
        }
        else if (tab == 1)
        {
            if (outfitGroup == 0) Tile(items, "Uniform", "SCHOOL UNIFORM", "U", 173, draftSkin == WardrobeSelection.FemaleUniform,
                SkinShop.GetEquippedId() == WardrobeSelection.FemaleUniform, WardrobeSelection.FemaleUniform,
                () => { draftSkin = femaleOutfit = WardrobeSelection.FemaleUniform; Draw(); });
            if (outfitGroup == 2) Tile(items, "Singkaban", "SINGKABAN", "S", 527, draftSkin == WardrobeSelection.FemaleSingkaban,
                SkinShop.GetEquippedId() == WardrobeSelection.FemaleSingkaban, WardrobeSelection.FemaleSingkaban,
                () => { draftSkin = femaleOutfit = WardrobeSelection.FemaleSingkaban; Draw(); });
        }
        else
        {
            Tile(items, "NoHeadwear", "NONE", "--", 173, draftHair == HeadwearSelection.None,
                !HeadwearSelection.IsFlowersEquipped, null, () => { draftHair = HeadwearSelection.None; Draw(); });
            Tile(items, "Flowers", "SINGKABAN FLOWERS", "FL", 527, draftHair == HeadwearSelection.SingkabanFlowers,
                HeadwearSelection.IsFlowersEquipped, null, () => { draftHair = HeadwearSelection.SingkabanFlowers; Draw(); });
        }
        popSelection = false;

        bool owned = SkinShop.IsOwned(Find(draftSkin));
        string status = notice ?? (!owned ? "Unlock this runner in the Shop to equip." : Pending ? "Trying choices - tap EQUIP to save." : "Your equipped look");
        var dock = MalolosUI.Img(page, "ActionDock", MalolosUI.Rounded, new Color32(8,36,78,250)).rectTransform;
        MalolosUI.PlaceC(dock, 350, totalHeight - 61, 716, 146);
        Label(page, status, 19, 350, totalHeight - 123, 680, 32, false, notice != null ? MalolosUI.Yellow : Color.white);
        var equip = CustomizeUI.Button(page, "Equip", true, out var ef, Equip);
        equipButton = equip;
        MalolosUI.PlaceC(equip, 232, totalHeight - 58, 454, 91);
        CustomizeUI.Symbol(ef, "hanger", 71, 40, 70, MalolosUI.Ink);
        Label(ef, Pending ? "EQUIP" : "EQUIPPED", 42, 272, 40, 290, 70);
        equip.GetComponent<Button>().interactable = Pending && owned;
        var details = CustomizeUI.Button(page, "Details", false, out var df, () => { showDetails = !showDetails; Draw(); });
        MalolosUI.PlaceC(details, 590, totalHeight - 58, 216, 91);
        CustomizeUI.Symbol(df, "list", 35, 40, 43, Color.white);
        Label(df, "DETAILS", 28, 131, 40, 142, 60, true, Color.white);
        var reset = CustomizeUI.Button(items, "ResetDraft", false, out var rf, () => { ReadEquipped(); notice = "Draft reset"; Draw(); });
        MalolosUI.PlaceC(reset, 651, 72, 98, 54);
        Label(rf, "RESET", 23, 44, 21, 90, 35, true, Color.white);
        reset.GetComponent<Button>().interactable = Pending;
        if (showDetails)
        {
            var info = MalolosUI.Card(items, "LookDetails", new Color32(9,39,79,255), out var inf);
            MalolosUI.PlaceC(info, 350, 170, 436, 166);
            Label(inf, "LOOK DETAILS", 29, 218, 28, 410, 42, true, MalolosUI.Yellow);
            Label(inf, Summary() + "\n" + (owned ? "Owned / Equip confirms your choices" : "Unlock in Runner Shop"), 21, 218, 103, 406, 95, false, Color.white);
        }
    }

    void ConfigureChrome()
    {
        Design.Find("TopBar").gameObject.SetActive(false);
        Design.Find("BottomBar").gameObject.SetActive(false);
    }

    void Availability(Transform parent, string title, string copy)
    {
        var card = CustomizeUI.Button(parent, "Availability", false, out var face, null);
        MalolosUI.PlaceC(card, 350, tileTop + 79, 666, 158);
        Label(face, title, 29, 328, 32, 630, 42, true, Color.white);
        Label(face, copy, 21, 328, 101, 620, 70, false, Color.white);
    }

    void SideAction(Transform parent, string id, string label, string icon, float x, float y, Action action)
    {
        var button = CustomizeUI.Button(parent, id, false, out var face, action);
        MalolosUI.PlaceC(button, x, y, 98, 98);
        var well = MalolosUI.Img(face, "IconWell", MalolosUI.Rounded, new Color32(8,43,95,255)).rectTransform;
        MalolosUI.PlaceC(well, 44, 31, 70, 55);
        CustomizeUI.Symbol(well, icon, 35, 28, 53, Color.white);
        Label(face, label, 19, 44, 76, 90, 31, true, Color.white);
    }

    void RandomLook()
    {
        var owned = Skins.FindAll(s => s != null && s.visualPrefab != null && SkinShop.IsOwned(s)
            && (s.skinId == WardrobeSelection.MaleStudent || WardrobeSelection.IsFemale(s.skinId)));
        if(owned.Count == 0) return;
        draftSkin = owned[UnityEngine.Random.Range(0,owned.Count)].skinId;
        if(Female) femaleOutfit = draftSkin;
        draftHair = Female && UnityEngine.Random.value > .5f ? HeadwearSelection.SingkabanFlowers : HeadwearSelection.None;
        notice = "Random draft - tap EQUIP to confirm"; Draw();
    }

    void OutfitTabs(Transform parent, float y)
    {
        string[] labels = { "SCHOOL", "CASUAL", "SPECIAL", "EVENT" };
        for(int i=0;i<4;i++){
            int group = i; bool on = tab==1 && outfitGroup==i;
            var t = CustomizeUI.Button(parent, "Collection"+i, on, out var face, () => { outfitGroup=group;tab=1;notice=null;Draw(); });
            MalolosUI.PlaceC(t, 87.5f+i*175, y, 166, 53);
            CustomizeUI.Symbol(face, i==3 ? "hanger" : "shirt", 25, 22, 35, on?MalolosUI.Ink:Color.white);
            Label(face, labels[i], 23, 102, 22, 112, 39, true, on?MalolosUI.Ink:Color.white);
        }
    }

    string Summary()
    {
        string runner = Female ? "Female Student" : (Find(draftSkin) != null ? Find(draftSkin).displayName : "Male Student");
        string outfit = draftSkin == WardrobeSelection.FemaleSingkaban ? "Singkaban" : "Uniform";
        return runner + " / " + outfit + (Female ? " / " + (draftHair == HeadwearSelection.None ? "No accessory" : "Flowers") : "");
    }

    void Equip()
    {
        if (!Pending) return;
        var target = Find(draftSkin);
        if (!SkinShop.TryEquip(target)) { notice = "Unlock this runner in the Shop to equip."; Draw(); return; }
        if (SkinShop.IsOwned(Find(femaleOutfit))) PlayerPrefs.SetString(OutfitKey, femaleOutfit);
        HeadwearSelection.Equip(draftHair);
        PlayerPrefs.Save();
        notice = "Look equipped!";
        confirmationAge = 0;
        Draw();
    }

    void Tile(Transform parent, string id, string title, string icon, float x, bool selected, bool equipped, string skinId, Action pick)
    {
        bool owned = skinId == null || SkinShop.IsOwned(Find(skinId));
        var tile = CustomizeUI.Button(parent, id, selected, out var f,
            () => { selectionAge = 0; popSelection = true; notice = null; pick(); });
        float center = tab == 1 ? 350 : x > 350 ? 525 : 175;
        MalolosUI.PlaceC(tile, center, tileTop + tileHeight * .5f, tab == 1 ? 360 : 316, tileHeight);
        if (selected && popSelection) popTile = tile;
        float half = tab == 1 ? 175 : 153;
        CustomizeUI.Symbol(f, tab == 0 ? "person" : tab == 1 ? "shirt" : "hair", half, 43, 68, selected ? MalolosUI.Ink : Color.white);
        Label(f, title, 24, half, 103, half*2-18, 35, true, selected?MalolosUI.Ink:Color.white);
        Label(f, !owned ? "LOCKED" : selected ? "TRYING" : equipped ? "EQUIPPED" : "OWNED", 19, half, tileHeight - 23, half*2-18, 30,
            true, selected ? MalolosUI.Ink : new Color(.72f,.85f,1));
        if (selected && equipped && !Pending)
        {
            var labels = f.GetComponentsInChildren<TMP_Text>();
            labels[labels.Length - 1].text = "EQUIPPED";
        }
    }

    void TurnButton(Transform parent, string name, string label, float x, float y, float angle)
    {
        var button = CustomizeUI.Button(parent, name, false, out var face, () => preview.Turn(angle));
        MalolosUI.PlaceC(button, x, y, 64, 64);
        MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Text(face, label, 42, TitleFont, Color.white), .2f, 0));
    }

    void OnDestroy()
    {
        if (preview != null) preview.DisposePreview();
        if (floorSprite != null) { if (Application.isPlaying) Destroy(floorSprite); else DestroyImmediate(floorSprite); }
        if (floorTexture != null) { if (Application.isPlaying) Destroy(floorTexture); else DestroyImmediate(floorTexture); }
    }

    void CategoryTabs(Transform parent)
    {
        string[] labels = { "OUTFIT", "HAIR", "ACCESSORIES", "SHOES", "BAG" };
        string[] symbols = { "shirt", "hair", "cap", "shoe", "bag" };
        for (int i = 0; i < 5; i++)
        {
            int index = i + 1; bool on = tab == index;
            var t = CustomizeUI.Button(parent, "Tab"+index, on, out var face,
                () => { tab=index;notice=null;Draw(); });
            MalolosUI.PlaceC(t, 44, 110+i*110, 98, 98);
            var well = MalolosUI.Img(face, "IconWell", MalolosUI.Rounded,
                on?new Color32(120,76,3,255):new Color32(8,43,95,255)).rectTransform;
            MalolosUI.PlaceC(well, 44, 31, 70, 55);
            CustomizeUI.Symbol(well, symbols[i], 35, 28, 54, Color.white);
            Label(face, labels[i], i==2?15:21, 44, 76, 90, 31, true, on?MalolosUI.Ink:Color.white);
        }
        var runner = CustomizeUI.Button(parent,"Tab0",tab==0,out var runnerFace,()=>{tab=0;notice=null;Draw();});
        MalolosUI.PlaceC(runner, 350, 62, 220, 48);
        CustomizeUI.Symbol(runnerFace,"person",25,19,34,Color.white);
        Label(runnerFace,"CHANGE RUNNER",21,126,19,165,34,true,tab==0?MalolosUI.Ink:Color.white);
    }

    void Oval(Transform parent, string name, float x, float y, float w, float h, Color color)
    {
        if (floorSprite == null)
        {
            floorTexture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            floorTexture.name = "ME floor ellipse"; floorTexture.hideFlags = HideFlags.DontSave;
            floorTexture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[64 * 64];
            for (int py = 0; py < 64; py++)
                for (int px = 0; px < 64; px++)
                {
                    float radius = new Vector2(px - 31.5f, py - 31.5f).magnitude;
                    pixels[py * 64 + px] = new Color(1, 1, 1, Mathf.Clamp01(31.5f - radius));
                }
            floorTexture.SetPixels(pixels); floorTexture.Apply();
            floorSprite = Sprite.Create(floorTexture, new Rect(0, 0, 64, 64), new Vector2(.5f, .5f), 64);
            floorSprite.hideFlags = HideFlags.DontSave;
        }
        var img = MalolosUI.Img(parent, name, floorSprite, color);
        img.type = Image.Type.Simple; img.preserveAspect = false;
        MalolosUI.PlaceC(img.rectTransform, x, y, w, h);
    }

    protected override void Update()
    {
        base.Update();
        float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
        selectionAge += dt; confirmationAge += dt;
        if (popTile != null) popTile.localScale = Vector3.one * (1 + .055f * Mathf.Sin(Mathf.Clamp01(selectionAge / .28f) * Mathf.PI));
        if (equipButton != null) equipButton.localScale = Vector3.one * (1 + .035f * Mathf.Sin(Mathf.Clamp01(confirmationAge / .35f) * Mathf.PI));
    }

    void Label(Transform parent, string text, float size, float x, float y, float w, float h, bool bold = true, Color? color = null)
    {
        var t = MalolosUI.Text(parent, text, size, bold ? TitleFont : BodyFont, color ?? MalolosUI.Ink, TextAlignmentOptions.Center);
        t.enableAutoSizing = true; t.fontSizeMin = size * .75f; t.fontSizeMax = size;
        t.textWrappingMode = TextWrappingModes.Normal;
        MalolosUI.PlaceC(t.rectTransform, x, y, w, h);
    }

}
