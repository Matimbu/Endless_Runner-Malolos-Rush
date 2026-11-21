using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shop: RUNNERS tab (a big preview card for the selected runner, then a grid of runner cards - green border and
/// tick when equipped, grey with a lock and price when not owned) and POWER-UPS tab (one row per power-up with
/// level pips, duration and an upgrade button). Buying and equipping use the same SkinShop / PowerUpUpgrades
/// calls as before, so saved data is unchanged.
/// </summary>
public class ShopScreen : MenuScreen
{
    public List<SkinDefinition> Skins = new();
    public List<PowerUpType> PowerUps = new();
    public List<float> BaseDurations = new();
    public int StartTab;

    int tab;
    SkinDefinition preview;
    RectTransform page;

    protected override string Title => "POWER-UPS";
    protected override bool HangingSignHeader => true;
    protected override bool FullHeightContent => true;
    protected override string Subtitle
    {
        get
        {
            foreach (var t in PowerUps) if (PowerUpUpgrades.IsUpgradeable(t) && !PowerUpUpgrades.IsMaxLevel(t)) return "Upgrade your run helpers";
            // 10 Nov: the star glyph is missing from MontserratMedium-SDF and showed as empty boxes.
            return "All upgrades maxed!";
        }
    }

    static readonly Dictionary<PowerUpType, string> Blurb = new()
    {
        { PowerUpType.CoinMagnet, "Cheesy pull: attracts nearby coins." },
        { PowerUpType.CobraEnergyDrink, "Run faster and earn bonus score per coin." },
        { PowerUpType.Motorcycle, "Ride through obstacles with a speed boost." },
        { PowerUpType.CrowdEvasion, "Blocks one obstacle hit. Lasts until used." },
        { PowerUpType.Ambulance, "Singkaban dancers lead the way and clear traffic ahead." },
        { PowerUpType.JumpBoots, "Jump higher and float longer." },
        { PowerUpType.DoublePera, "Every coin you grab counts twice." },
        { PowerUpType.Motorbike, "Ride faster, with one extra jump in the air." },
        { PowerUpType.HintCandle, "Lights the right answer at the next Tanong Gate." },
    };

    /// <summary>Equipped, or the default runner when nothing has been equipped yet.</summary>
    static bool Equipped(SkinDefinition s) =>
        s != null && (SkinShop.IsEquipped(s) || (string.IsNullOrEmpty(SkinShop.GetEquippedId()) && s.ownedByDefault));

    protected override void BuildContent()
    {
        if (Application.isPlaying) SkinShop.ClaimEligibleCollections(Skins);
        tab = StartTab;
        preview = null;
        foreach (var s in Skins) if (s != null && Equipped(s)) preview = s;
        if (preview == null && Skins.Count > 0) preview = Skins[0];
        Rebuild();
    }

    void Rebuild()
    {
        ClearChildren(Content);
        // DON 25 Oct: the Shop is power-up upgrades only; outfits live in Runner Outfits (BuildRunners kept, unused).
        page = MalolosUI.Rect(Content, "Page");
        page.anchorMin = Vector2.zero; page.anchorMax = Vector2.one; page.offsetMin = Vector2.zero; page.offsetMax = new Vector2(0f, -20f);
        BuildPowerUps();
        RefreshCoins();
    }

    // ---------------------------------------------------------------- runners

    void BuildRunners()
    {
        float avail = ContentH - 20f;
        var items = ScrollArea(page, 0f, avail);
        float heroH = 400f;

        // preview card
        var hero = MalolosUI.Card(items, "Preview", Color.white, out var hf);
        MalolosUI.PlaceC(hero, 350f, 20f + heroH / 2f, 700f, heroH);
        var halo = MalolosUI.Img(hf, "Halo", Art.glow, new Color(.55f, .82f, 1f, .9f)).rectTransform;
        MalolosUI.PlaceC(halo, 170f, heroH / 2f, 380f, 380f);
        Portrait(hf, preview, 170f, heroH / 2f, 330f);

        var name = MalolosUI.Text(hf, preview != null ? preview.displayName.ToUpper() : "-", 58, TitleFont, MalolosUI.Ink, TextAlignmentOptions.Left);
        MalolosUI.PlaceC(name.rectTransform, 520f, 70f, 330f, 70f);
        name.textWrappingMode = TextWrappingModes.Normal; name.enableAutoSizing = true; name.fontSizeMin = 36; name.fontSizeMax = 58;
        var desc = Body(hf, preview != null ? preview.description : "", 25, new Color(.25f, .3f, .42f));
        MalolosUI.PlaceC(desc.rectTransform, 520f, 165f, 320f, 120f);
        desc.enableAutoSizing = true; desc.fontSizeMin = 20; desc.fontSizeMax = 25; desc.textWrappingMode = TextWrappingModes.Normal;
        if (preview != null && preview.visualPrefab == null && !preview.ownedByDefault)
        {
            var soon = MalolosUI.Chunky(hf, "Soon", MalolosUI.Orange, MalolosUI.OrangeDark, out var sf, 4f, 4f);
            MalolosUI.PlaceC(soon, 470f, 250f, 220f, 40f);
            MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Text(sf, "3D MODEL COMING SOON", 24, TitleFont, Color.white), .2f, 0f));
        }
        if (preview != null && preview.UsesSetRewards)
        {
            var requirement = Body(hf, SkinShop.RequirementLabel(preview), 20, MalolosUI.SkyDark);
            MalolosUI.PlaceC(requirement.rectTransform, 520, 285, 320, 48);
            requirement.enableAutoSizing = true; requirement.fontSizeMin = 17; requirement.fontSizeMax = 20;
        }
        ActionButton(hf, 520f, heroH - 44f);
        var wallet = MalolosUI.Text(items, $"HERITAGE KEYS: {RelicWallet.Balance}", 26, TitleFont, MalolosUI.Yellow);
        MalolosUI.PlaceC(wallet.rectTransform, 350, heroH + 44, 680, 42);

        // grid
        float cw = 160f, ch = 250f, gap = 20f, y0 = heroH + 80f;
        for (int i = 0; i < Skins.Count; i++)
        {
            var skin = Skins[i];
            if (skin == null) continue;
            int col = i % 4, row = i / 4;
            RunnerCard(items, skin, col * (cw + gap) + cw / 2f, y0 + row * (ch + gap + 10f) + ch / 2f, cw, ch);
        }
        int rows = (Skins.Count + 3) / 4;
        SetScrollHeight(items, y0 + rows * (ch + gap + 10f) + 20f);
    }

    void Portrait(Transform parent, SkinDefinition skin, float cx, float cy, float size)
    {
        bool isStudent = skin != null && skin.visualPrefab != null && Art.runnerStudent != null;
        if (skin != null && skin.icon != null)
            MalolosUI.PlaceC(MalolosUI.Img(parent, "Portrait", skin.icon, Color.white).rectTransform, cx, cy, size, size);
        else if (isStudent)
            MalolosUI.PlaceC(MalolosUI.Img(parent, "Portrait", Art.runnerStudent, Color.white).rectTransform, cx, cy, size, size);
        else
        {
            // no art yet: the student silhouette in the runner's colour with their initial
            var sil = MalolosUI.Img(parent, "Silhouette", Art.runnerStudent, new Color(.12f, .16f, .3f, .85f)).rectTransform;
            MalolosUI.PlaceC(sil, cx, cy, size, size);
            var col = skin != null ? skin.previewColor : Color.grey;
            var badge = MalolosUI.Chunky(parent, "Initial", col, Color.Lerp(col, MalolosUI.Ink, .35f), out var bf, 4f, 4f);
            MalolosUI.PlaceC(badge, cx, cy, size * .3f, size * .3f);
            MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Text(bf, skin != null && skin.displayName.Length > 0 ? skin.displayName.Substring(0, 1) : "?", size * .2f, TitleFont, Color.white), .22f, 0f));
        }
    }

    void ActionButton(Transform parent, float cx, float cy)
    {
        if (preview == null) return;
        bool owned = SkinShop.IsOwned(preview), equipped = Equipped(preview);
        string label; Color face, edge; System.Action act = null;
        if (preview.UsesSetRewards && !SkinShop.IsVisualReady(preview))
        { label = "MODEL PENDING"; face = MalolosUI.Grey; edge = MalolosUI.GreyDark; }
        else if (!owned && preview.UsesSetRewards)
        {
            label = SkinShop.ActionLabel(preview); face = MalolosUI.Grey; edge = MalolosUI.GreyDark;
            if (SkinShop.CanAfford(preview))
            { face = MalolosUI.Yellow; edge = MalolosUI.YellowDark; act = () => { if (SkinShop.TryPurchase(preview)) SkinShop.TryEquip(preview); Rebuild(); }; }
        }
        else if (equipped) { label = "SELECTED"; face = MalolosUI.Green; edge = MalolosUI.GreenDark; }
        else if (owned) { label = "SELECT"; face = MalolosUI.Sky; edge = MalolosUI.SkyDark; act = () => { SkinShop.TryEquip(preview); Rebuild(); }; }
        else if (SkinShop.CanAfford(preview)) { label = $"BUY  {preview.price:N0}"; face = MalolosUI.Yellow; edge = MalolosUI.YellowDark; act = () => { if (SkinShop.TryPurchase(preview)) SkinShop.TryEquip(preview); Rebuild(); }; }
        else { label = $"NEED {preview.price:N0}"; face = MalolosUI.Grey; edge = MalolosUI.GreyDark; act = () => Nudge(parent); }

        var b = MalolosUI.Chunky(parent, "Action", face, edge, out var f, 9f, 5f, act ?? (() => { }));
        MalolosUI.PlaceC(b, cx, cy, 300f, 86f);
        b.GetComponent<Button>().interactable = act != null;
        bool coin = !owned && !preview.UsesSetRewards;
        var t = MalolosUI.Text(f, label, 46, TitleFont, Color.white);
        t.enableAutoSizing = true; t.fontSizeMin = 25; t.fontSizeMax = 46;
        MalolosUI.Outlined(t, .26f, .8f);
        MalolosUI.Fill(t, coin ? 56f : 0f, 0f);
        if (coin) MalolosUI.PlaceC(MalolosUI.Img(f, "Coin", Art.coin, Color.white).rectTransform, 44f, 43f, 64f, 64f);
        if (equipped) MalolosUI.PlaceC(MalolosUI.Img(b, "Tick", Art.check, Color.white).rectTransform, 290f, 6f, 60f, 60f);
    }

    void RunnerCard(Transform parent, SkinDefinition skin, float cx, float cy, float w, float h)
    {
        bool owned = SkinShop.IsOwned(skin), equipped = Equipped(skin), selected = skin == preview;
        Color face = owned ? Color.white : new Color(.86f, .88f, .93f);
        if (equipped) face = new Color(.9f, 1f, .86f);
        var card = MalolosUI.Card(parent, "Runner_" + skin.skinId, face, out var cf, () => { preview = skin; Rebuild(); });
        MalolosUI.PlaceC(card, cx, cy, w, h);
        if (equipped || selected)
        {
            var ring = MalolosUI.Img(card, "Ring", MalolosUI.Rounded, equipped ? MalolosUI.Green : MalolosUI.Sky).rectTransform;
            MalolosUI.Stretch(ring, -10f); ring.SetSiblingIndex(1);
        }
        Portrait(cf, skin, w / 2f, h / 2f - 18f, w * .95f);
        if (!owned)
        {
            var dim = MalolosUI.Img(cf, "Dim", MalolosUI.Rounded, new Color(.85f, .87f, .92f, .45f)).rectTransform; MalolosUI.Stretch(dim);
            MalolosUI.PlaceC(MalolosUI.Img(card, "Lock", Art.lockIcon, Color.white).rectTransform, w - 20f, 18f, 58f, 58f);
        }
        var label = MalolosUI.Chunky(cf, "Label", owned ? MalolosUI.Sky : MalolosUI.Yellow, owned ? MalolosUI.SkyDark : MalolosUI.YellowDark, out var lf, 4f, 3f);
        MalolosUI.PlaceC(label, w / 2f, h - 30f, w - 18f, 42f);
        bool tokenSet = skin.UsesSetRewards;
        string text = tokenSet ? skin.displayName.ToUpperInvariant() : owned ? skin.displayName.Split(' ')[0].ToUpper() : skin.price.ToString("N0");
        var t = MalolosUI.Text(lf, text, 28, TitleFont, Color.white);
        MalolosUI.Outlined(t, .22f, 0f);
        t.enableAutoSizing = true; t.fontSizeMin = 17; t.fontSizeMax = 28;
        MalolosUI.Fill(t, owned || tokenSet ? 0f : 30f, 0f);
        if (tokenSet)
        {
            string hint = skin.unlockMethod == SkinDefinition.UnlockMethod.CollectionCompletion ? "ALL COLLECTIONS"
                : skin.unlockLandmarkName + "\nTOKENS";
            var requirement = MalolosUI.Text(cf, hint, 18, BodyFont, MalolosUI.Ink);
            MalolosUI.PlaceC(requirement.rectTransform, w / 2, h - 83, w - 12, 44);
            requirement.enableAutoSizing = true; requirement.fontSizeMin = 14; requirement.fontSizeMax = 18; requirement.textWrappingMode = TextWrappingModes.Normal;
        }
        if (!owned && !tokenSet) MalolosUI.PlaceC(MalolosUI.Img(lf, "Coin", Art.coin, Color.white).rectTransform, 22f, 21f, 40f, 40f);
        if (equipped) MalolosUI.PlaceC(MalolosUI.Img(card, "Tick", Art.check, Color.white).rectTransform, w - 18f, 16f, 56f, 56f);
    }

    // ---------------------------------------------------------------- power-ups

    void BuildPowerUps()
    {
        // Header and TIP stay put; only the list between them scrolls. Scroll object = "Scroll" (ScrollRect + RectMask2D
        // viewport), content = "Items" (VerticalLayoutGroup + ContentSizeFitter), one wrapper per card.
        float pageH = ContentH - 20f, tipH = 80f;
        var items = ScrollArea(page, 0f, pageH - tipH - 16f);
        const float rh = 168f;
        var vlg = items.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 20f; vlg.padding = new RectOffset(0, 0, 6, 16);
        vlg.childControlWidth = vlg.childControlHeight = true; vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;
        items.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        {   // 21 Nov: the double-tap motorcycle rides, first in the list
            var bslot = MalolosUI.Rect(items, "Slot_BikeRides");
            var ble = bslot.gameObject.AddComponent<LayoutElement>(); ble.preferredHeight = ble.minHeight = rh;
            BikeRow(bslot, rh / 2f, rh);
        }
        for (int i = 0; i < PowerUps.Count; i++)
        {
            var type = PowerUps[i];
            float baseDur = i < BaseDurations.Count ? BaseDurations[i] : 5f;
            var slot = MalolosUI.Rect(items, "Slot_" + type);
            var le = slot.gameObject.AddComponent<LayoutElement>(); le.preferredHeight = le.minHeight = rh;
            PowerRow(slot, type, baseDur, rh / 2f, rh);
        }
        var tipEdge = MalolosUI.Img(page, "TipEdge", MalolosUI.Rounded, MalolosUI.Ink).rectTransform;
        MalolosUI.PlaceC(tipEdge, 350f, pageH - tipH / 2f - 4f, 700f, tipH);
        var tip = MalolosUI.Img(tipEdge, "Tip", MalolosUI.Rounded, new Color(.1f, .2f, .4f, 1f)).rectTransform;
        MalolosUI.Stretch(tip, 4f);
        var tipText = Body(tip, "<color=#FFD54A><b>TIP:</b></color> Keep a Salakot Shield ready - it saves your run from one crash.", 24, Color.white, TextAlignmentOptions.Left);
        MalolosUI.PlaceC(tipText.rectTransform, 350f, 36f, 640f, 66f);
        tipText.enableAutoSizing = true; tipText.fontSizeMin = 18; tipText.fontSizeMax = 24; tipText.textWrappingMode = TextWrappingModes.Normal;
        tipText.raycastTarget = false;
        // Content height comes from the cards; scroll only when it exceeds the viewport.
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(items);
        var sr = items.parent.GetComponent<ScrollRect>();
        bool overflow = items.rect.height > sr.viewport.rect.height + 1f;
        sr.vertical = overflow; sr.inertia = true; sr.decelerationRate = .135f;
        if (!overflow) sr.verticalNormalizedPosition = 1f;
    }

    // Card columns (700 wide): icon ~22%, info ~51%, action ~27%.
    const float InfoX = 184f, InfoW = 316f, BtnX = 610f, BtnW = 146f;

    void PowerRow(Transform parent, PowerUpType type, float baseDur, float cy, float h)
    {
        // soft bottom shadow, then the white card
        var shadow = MalolosUI.Img(parent, "Shadow_" + type, MalolosUI.Rounded, new Color(.04f, .1f, .25f, .35f)).rectTransform;
        MalolosUI.PlaceC(shadow, 350f, cy + 8f, 700f, h);
        var row = MalolosUI.Card(parent, "Row_" + type, Color.white, out var rf);
        MalolosUI.PlaceC(row, 350f, cy, 700f, h);

        // square icon container: navy outline, light-blue fill
        var tile = MalolosUI.Chunky(rf, "Tile", new Color(.86f, .94f, 1f), new Color(.6f, .74f, .9f), out var tf, 5f, 4f, null, false);
        MalolosUI.PlaceC(tile, 88f, h / 2f, 132f, 132f);
        if (RelicSetHUD.HasPowerUpArt(type))
        {
            var icon = MalolosUI.Img(tf, "Icon", Art.PowerUp(type), Color.white); icon.preserveAspect = true;
            MalolosUI.Stretch(icon.rectTransform, 10f);
        }
        else MalolosUI.Stretch(RelicSetHUD.PowerIcon(tf, type, 0f, 0f, 104f), 14f);   // 21 Nov: pack power-ups have no art yet (same badge as the run HUD)

        var name = MalolosUI.Text(rf, PowerUpUpgrades.DisplayName(type).ToUpper(), 38, TitleFont, MalolosUI.Ink, TextAlignmentOptions.Left);
        MalolosUI.PlaceC(name.rectTransform, InfoX + InfoW / 2f, 34f, InfoW, 42f);
        name.enableAutoSizing = true; name.fontSizeMin = 26; name.fontSizeMax = 38;
        var blurb = Body(rf, Blurb.TryGetValue(type, out var b) ? b : "", 20, new Color(.3f, .35f, .48f));
        MalolosUI.PlaceC(blurb.rectTransform, InfoX + InfoW / 2f, 86f, InfoW, 50f);
        blurb.enableAutoSizing = true; blurb.fontSizeMin = 16; blurb.fontSizeMax = 20; blurb.raycastTarget = false;

        float infoY = h - 28f;
        bool upgradeable = PowerUpUpgrades.IsUpgradeable(type);
        if (upgradeable)
        {
            // four small orange ovals, then LV and duration right beside them
            int level = PowerUpUpgrades.GetLevel(type), max = PowerUpUpgrades.MaxLevel;
            for (int p = 0; p < max; p++)
            {
                float x = InfoX + 20f + p * 40f;
                var outline = MalolosUI.Img(rf, "OvalOutline", MalolosUI.Rounded, MalolosUI.Ink).rectTransform;
                MalolosUI.PlaceC(outline, x, infoY, 36f, 24f);
                MalolosUI.Stretch(MalolosUI.Img(outline, "Oval", MalolosUI.Rounded, p < level ? MalolosUI.Orange : new Color(.82f, .85f, .9f)).rectTransform, 3f);
            }
            float after = InfoX + 20f + (max - 1) * 40f + 26f;
            var lv = MalolosUI.Text(rf, "LV " + level + "/" + max, 20, TitleFont, MalolosUI.Ink, TextAlignmentOptions.Left);
            MalolosUI.PlaceC(lv.rectTransform, after + 36f, infoY, 72f, 28f);
            Chip(rf, $"{PowerUpUpgrades.GetDurationSeconds(type):0}s", after + 72f + 36f, infoY, 72f);
        }
        else
        {
            bool hint = type == PowerUpType.HintCandle;
            Chip(rf, type == PowerUpType.CrowdEvasion ? "1 HIT" : hint ? "1 GATE" : Mathf.RoundToInt(PowerUpManager.SingkabanBaseDuration) + "s", InfoX + 36f, infoY, 72f);
            var d = MalolosUI.Text(rf, type == PowerUpType.CrowdEvasion || hint ? "LASTS UNTIL USED" : "NO UPGRADE NEEDED", 18, TitleFont, MalolosUI.GreyDark, TextAlignmentOptions.Left);
            MalolosUI.PlaceC(d.rectTransform, InfoX + 72f + 12f + 110f, infoY, 220f, 28f);
        }

        // action button, tilted like the reference
        if (!upgradeable)
        {
            // Shield and Singkaban are picked up in runs, not bought here.
            var found = MalolosUI.Chunky(rf, "FoundInRuns", new Color(.6f, .38f, .9f), new Color(.38f, .22f, .66f), out var ff, 8f, 5f, null, false);
            MalolosUI.PlaceC(found, BtnX, h / 2f, BtnW, 96f); found.localEulerAngles = new Vector3(0, 0, -6f);
            var ft = MalolosUI.Text(ff, "FOUND\nIN RUNS", 26, TitleFont, Color.white); MalolosUI.Outlined(ft, .22f, 0f); MalolosUI.Fill(ft);
            return;
        }
        bool maxed = PowerUpUpgrades.IsMaxLevel(type);
        int cost = PowerUpUpgrades.GetUpgradeCost(type);
        bool afford = PowerUpUpgrades.CanAfford(type);
        Color face = maxed ? MalolosUI.Yellow : afford ? MalolosUI.Green : MalolosUI.Grey;
        Color edge = maxed ? MalolosUI.YellowDark : afford ? MalolosUI.GreenDark : MalolosUI.GreyDark;
        var btn = MalolosUI.Chunky(rf, "Upgrade", face, edge, out var bf, 8f, 5f, maxed ? (System.Action)null : () =>
        {
            if (PowerUpUpgrades.TryUpgrade(type)) Rebuild(); else Nudge(row);
        }, false);
        MalolosUI.PlaceC(btn, BtnX, h / 2f, BtnW, 112f); btn.localEulerAngles = new Vector3(0, 0, -6f);
        if (maxed)
            MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Text(bf, "MAX", 48, TitleFont, Color.white), .24f, .8f));
        else
        {
            var up = MalolosUI.Text(bf, "UPGRADE", 26, TitleFont, Color.white);
            MalolosUI.Outlined(up, .22f, 0f);
            MalolosUI.PlaceC(up.rectTransform, BtnW / 2f - 8f, 30f, 140f, 30f);
            MalolosUI.PlaceC(MalolosUI.Img(bf, "Coin", Art.coin, Color.white).rectTransform, 38f, 70f, 40f, 40f);
            var c = MalolosUI.Text(bf, cost.ToString("N0"), 32, TitleFont, Color.white, TextAlignmentOptions.Left);
            MalolosUI.Outlined(c, .22f, 0f);
            MalolosUI.PlaceC(c.rectTransform, 112f, 70f, 80f, 36f);
        }
    }

    /// <summary>21 Nov: "DOUBLE-TAP RIDE" - how many motorcycle rides the player owns, and a BUY button (BikeRides.Price coins for one more).</summary>
    void BikeRow(Transform parent, float cy, float h)
    {
        var shadow = MalolosUI.Img(parent, "Shadow_Bike", MalolosUI.Rounded, new Color(.04f, .1f, .25f, .35f)).rectTransform;
        MalolosUI.PlaceC(shadow, 350f, cy + 8f, 700f, h);
        var row = MalolosUI.Card(parent, "Row_BikeRides", new Color(1f, .97f, .9f), out var rf);
        MalolosUI.PlaceC(row, 350f, cy, 700f, h);
        var tile = MalolosUI.Chunky(rf, "Tile", new Color(1f, .9f, .86f), new Color(.9f, .6f, .55f), out var tf, 5f, 4f, null, false);
        MalolosUI.PlaceC(tile, 88f, h / 2f, 132f, 132f);
        MalolosUI.Stretch(RelicSetHUD.PowerIcon(tf, PowerUpType.Motorbike, 0f, 0f, 104f), 14f);
        var name = MalolosUI.Text(rf, "DOUBLE-TAP RIDE", 38, TitleFont, MalolosUI.Ink, TextAlignmentOptions.Left);
        MalolosUI.PlaceC(name.rectTransform, InfoX + InfoW / 2f, 34f, InfoW, 42f);
        name.enableAutoSizing = true; name.fontSizeMin = 26; name.fontSizeMax = 38;
        var blurb = Body(rf, "Double tap in a run to ride. A crash breaks the bike, not you.", 20, new Color(.3f, .35f, .48f));
        MalolosUI.PlaceC(blurb.rectTransform, InfoX + InfoW / 2f, 86f, InfoW, 50f);
        blurb.enableAutoSizing = true; blurb.fontSizeMin = 16; blurb.fontSizeMax = 20; blurb.raycastTarget = false;
        Chip(rf, "x" + BikeRides.Count, InfoX + 36f, h - 28f, 72f);
        var d = MalolosUI.Text(rf, Mathf.RoundToInt(PowerUpManager.TapRideSeconds) + "s RIDES OWNED", 18, TitleFont, MalolosUI.GreyDark, TextAlignmentOptions.Left);
        MalolosUI.PlaceC(d.rectTransform, InfoX + 72f + 12f + 110f, h - 28f, 220f, 28f);
        bool afford = BikeRides.CanAfford;
        var btn = MalolosUI.Chunky(rf, "BuyRide", afford ? MalolosUI.Green : MalolosUI.Grey, afford ? MalolosUI.GreenDark : MalolosUI.GreyDark, out var bf, 8f, 5f, () =>
        {
            if (BikeRides.TryBuy()) Rebuild(); else Nudge(row);
        }, false);
        MalolosUI.PlaceC(btn, BtnX, h / 2f, BtnW, 112f); btn.localEulerAngles = new Vector3(0, 0, -6f);
        var up = MalolosUI.Text(bf, "BUY +1", 26, TitleFont, Color.white); MalolosUI.Outlined(up, .22f, 0f);
        MalolosUI.PlaceC(up.rectTransform, BtnW / 2f - 8f, 30f, 140f, 30f);
        MalolosUI.PlaceC(MalolosUI.Img(bf, "Coin", Art.coin, Color.white).rectTransform, 38f, 70f, 40f, 40f);
        var c = MalolosUI.Text(bf, BikeRides.Price.ToString("N0"), 32, TitleFont, Color.white, TextAlignmentOptions.Left); MalolosUI.Outlined(c, .22f, 0f);
        MalolosUI.PlaceC(c.rectTransform, 112f, 70f, 80f, 36f);
    }

    static void Chip(Transform parent, string text, float cx, float cy, float w)
    {
        var chip = MalolosUI.Img(parent, "Chip", MalolosUI.Rounded, new Color(.86f, .91f, .97f)).rectTransform;
        MalolosUI.PlaceC(chip, cx, cy, w, 32f);
        var t = MalolosUI.Text(chip, text, 22, TitleFont, MalolosUI.Ink); MalolosUI.Fill(t);
    }

    /// <summary>Little shake when the player can't afford something.</summary>
    void Nudge(Transform t)
    {
        AudioManager.Play(AudioManager.Sfx.ButtonConfirm);
        StartCoroutine(Shake(t as RectTransform));
    }

    System.Collections.IEnumerator Shake(RectTransform rt)
    {
        if (rt == null) yield break;
        var start = rt.anchoredPosition;
        for (float t = 0f; t < .3f; t += Time.unscaledDeltaTime)
        {
            if (rt == null) yield break;
            rt.anchoredPosition = start + new Vector2(Mathf.Sin(t * 60f) * 10f * (1f - t / .3f), 0f);
            yield return null;
        }
        if (rt != null) rt.anchoredPosition = start;
    }
}

