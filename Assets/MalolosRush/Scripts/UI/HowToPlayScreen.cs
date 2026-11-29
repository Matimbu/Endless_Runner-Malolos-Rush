using TMPro;
using UnityEngine;

/// <summary>One portrait overview, illustrated with captures of the real runner, pickups and Museum.</summary>
public class HowToPlayScreen : MenuScreen
{
    public System.Action OnPlay;
    protected override string Title => "HOW TO PLAY";
    protected override string Subtitle => null;
    protected override bool CompactFrame => true;
    protected override bool ShowCoins => false;
    protected override bool FullHeightContent => true;

    protected override void BuildContent()
    {
        var bar = Design.Find("TopBar");
        if (bar != null)
        {
            bar.GetComponent<UnityEngine.UI.Image>().color = MalolosUI.SkyDark;
            foreach (Transform child in bar) child.gameObject.SetActive(false);
        }
        // Use the supplied game logo as the centered header, with its rising sun removed.
        foreach (var text in Design.GetComponentsInChildren<TMP_Text>(true))
            if (text.text == Title) text.gameObject.SetActive(false);
        if (bar is RectTransform barRect)
            barRect.offsetMin = new Vector2(barRect.offsetMin.x, -(Top + 156));
        var logo = MalolosUI.Img(Design, "GameLogo", Resources.Load<Sprite>("HowToPlay_v01/MalolosRush_Logo_NoSun"), Color.white);
        MalolosUI.PlaceC(logo.rectTransform, 380, Top + 77, 300, 134);
        Content.offsetMax = new Vector2(Content.offsetMax.x, -(Top + 174));
        ContentH = H - Top - 174 - Bottom - 24;
        var background = Design.Find("Backdrop").GetComponent<UnityEngine.UI.Image>();
        background.sprite = Art.backdrop;
        background.color = Color.white;

        // One continuous guide: large cards scroll beneath the fixed logo and Run button.
        var page = ScrollArea(Content, 0, ContentH - 126);
        page.name = "Overview";
        // 10 Nov 2026 (tester report #17): the scroll clip reached ~9 px above the header's bottom edge, so cards drew over
        // the blue bar while scrolling. Clip the top 10 units lower so content always passes under the header.
        var clip = page.parent.GetComponent<UnityEngine.UI.RectMask2D>();
        if (clip != null) clip.padding = new Vector4(0f, -4f, 0f, 10f);
        var move = Rule(page, 1, "MOVE", 6, 242);
        Copy(move, "Swipe <b>sideways</b>\nto change lanes.", 169, 159, 284, 98, 30);
        Photo(move, "Move", 511, 163, 338, 142);
        var arrowPlate = MalolosUI.Img(move, "MoveArrowsPlate", MalolosUI.Rounded, MalolosUI.SkyDark).rectTransform;
        MalolosUI.PlaceC(arrowPlate, 511, 212, 236, 30);
        var arrows = MalolosUI.Rect(arrowPlate, "LaneChangeArrows");
        MalolosUI.Stretch(arrows, 5);
        arrows.gameObject.AddComponent<HowToPlayMoveArrows>().raycastTarget = false;

        var jump = Rule(page, 2, "JUMP & SLIDE", 266, 312);
        Copy(jump, "Swipe <b>up</b> to jump. Swipe <b>down</b> to slide.", 350, 106, 640, 44, 28, TextAlignmentOptions.Center);
        Photo(jump, "Jump", 180, 220, 320, 158);
        Photo(jump, "Slide", 520, 220, 320, 158);
        Gesture(jump, "UP", 180, 277, 150);
        Gesture(jump, "DOWN", 520, 277, 150);

        var relic = Rule(page, 3, "COLLECT KEYS", 596, 258);
        Copy(relic, "<b>Keys</b> unlock\nMuseum stories\nand outfits.", 167, 170, 270, 112, 29);
        Photo(relic, "HeritageKey", 540, 172, 276, 148);
        // 12 Nov (DON): the key sits centred on a blue circle.
        var keyDisc = Disc(relic, "KeyCircle", 344, 170, 96, new Color(.88f, .94f, 1f));   // same light blue as the power-up circles
        var key = MalolosUI.Img(keyDisc, "RealHeritageKeyIcon", HeritageRelicArt.Icon, Color.white);
        CenterIn(key, 64, 84);

        // 21 Nov: four more rows for the gameplay pack power-ups (no gameplay photo yet: their badge sits big on a navy tile instead)
        var power = Rule(page, 4, "USE POWER-UPS", 872, 858 + 4 * 152);
        string[] shots = { "Ensaymada", "InipitCurrent", "Kalesa", "Salakot", "Singkaban" };
        string[] names = { "STICKY ENSAYMADA", "INIPIT RUSH", "KALESA", "SALAKOT SHIELD", "SINGKABAN FESTIVAL" };
        string[] effects = { "Pulls nearby coins.", "Speed + bonus points.", "Safe ride + coin magnet.", "Blocks one hit.", "Dancers clear traffic." };
        var types = new[] { PowerUpType.CoinMagnet, PowerUpType.CobraEnergyDrink, PowerUpType.Motorcycle, PowerUpType.CrowdEvasion, PowerUpType.Ambulance };
        for (int i = 0; i < 5; i++)
        {
            float y = 161 + i * 152;
            var row = MalolosUI.Img(power, "PowerRow" + i, MalolosUI.Rounded, new Color(1, 1, 1, .65f)).rectTransform;
            MalolosUI.PlaceC(row, 350, y, 648, 136);
            Photo(power, shots[i], 143, y, 210, 116);
            // 12 Nov (DON): a true circle, with each pickup centred on its visible art (not its padded image box).
            var iconTile = Disc(power, "IconTile" + i, 292, y, 76, new Color(.88f, .94f, 1f));
            var icon = MalolosUI.Img(iconTile, "Pickup" + shots[i], i == 1 ? Resources.Load<Sprite>("HowToPlay_v01/InipitIcon") : Art.PowerUp(types[i]), Color.white);
            CenterIn(icon, 58, 58);
            var name = MalolosUI.Text(power, names[i], 32, TitleFont, MalolosUI.SkyDark, TextAlignmentOptions.Left);
            MalolosUI.PlaceC(name.rectTransform, 498, y - 30, 308, 44);
            Copy(power, effects[i], 498, y + 26, 308, 64, 26);
        }
        string[] packNames = { "TSINELAS BOOTS", "DOUBLE PERA", "MOTORCYCLE", "HINT CANDLE" };
        string[] packEffects = { "Jump higher.", "Every coin counts x2.", "Double tap to ride!", "Shows the right answer." };
        var packTypes = new[] { PowerUpType.JumpBoots, PowerUpType.DoublePera, PowerUpType.Motorbike, PowerUpType.HintCandle };
        for (int k = 0; k < 4; k++)
        {
            float y = 161 + (5 + k) * 152;
            var row = MalolosUI.Img(power, "PowerRow" + (5 + k), MalolosUI.Rounded, new Color(1, 1, 1, .65f)).rectTransform;
            MalolosUI.PlaceC(row, 350, y, 648, 136);
            var tile = MalolosUI.Img(power, "BadgeTile" + k, MalolosUI.Rounded, MalolosUI.SkyDark).rectTransform;
            MalolosUI.PlaceC(tile, 143, y, 210, 116);
            RelicSetHUD.PowerIcon(tile, packTypes[k], 105, 58, 92);   // same word badge as the run HUD until DON's icons arrive
            var iconTile = Disc(power, "IconTile" + (5 + k), 292, y, 76, new Color(.88f, .94f, 1f));
            RelicSetHUD.PowerIcon(iconTile, packTypes[k], 38, 38, 50);
            var name = MalolosUI.Text(power, packNames[k], 32, TitleFont, MalolosUI.SkyDark, TextAlignmentOptions.Left);
            MalolosUI.PlaceC(name.rectTransform, 498, y - 30, 308, 44);
            Copy(power, packEffects[k], 498, y + 26, 308, 64, 26);
        }

        // 29 Nov 2026 (DON: "do this"): the expansion-pack mini-games. Later the same day (DON: "the cards are small, I can't read it"):
        // one short intro card, then ONE BIG CARD PER MINI-GAME (wide picture + large text), scrolled like the MOVE / JUMP cards.
        const float GamesTop = 1748 + 4 * 152, IntroH = 250, BigH = 480, Gap = 18;
        var games = Rule(page, 5, "PISTA MINI-GAMES", GamesTop, IntroH);
        Copy(games, "Run far first. Then a <b>mini-game</b> appears at its place in Malolos. Win it for <b>Heritage Keys</b>!", 350, 158, 630, 150, 32, TextAlignmentOptions.Center);
        string[] gShots = { "EventKaratig", null, null, null, "EventPhoto", "EventTraffic", "EventBonanza", null };
        string[] gWords = { "", "<color=#FF5A5A>PULA</color>  <color=#FFC430>DILAW</color>  <color=#7AB4FF>ASUL</color>", "ENSAYMADA  INIPIT", "TAMBOL", "", "", "", "x2" };
        string[] gNames = { "KARATIG & KALESA", "SINGKABAN", "MARKET ORDER", "MARCHING BAND", "HERITAGE PHOTO", "TRAFFIC LIGHTS", "PISTA BONANZA", "RELIC FEVER" };
        string[] gEffects = { "Follow the jeepney or kalesa and grab its coins.", "Grab the ribbons of the colour it calls.", "Grab the pastry the vendor orders.",
                              "Jump over the drums on the beat.", "Tap when the camera frame turns green.", "Red lane is blocked. Run in the green lane!",
                              "Win a mini-game perfectly, then follow the gold coin path!", "Grab 40 coins in a row: every coin counts x2." };
        float y0 = GamesTop + IntroH + Gap;
        for (int g = 0; g < gNames.Length; g++)
        {
            var card = Rule(page, 6 + g, gNames[g], y0 + g * (BigH + Gap), BigH);
            if (gShots[g] != null) Photo(card, gShots[g], 350, 232, 640, 280);
            else
            {
                var tile = MalolosUI.Img(card, "GameTile" + g, MalolosUI.Rounded, MalolosUI.SkyDark).rectTransform;
                MalolosUI.PlaceC(tile, 350, 232, 640, 280);
                MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Text(tile, gWords[g], gWords[g].Length > 8 ? 60 : 96, TitleFont, MalolosUI.Yellow), .2f, .5f));
            }
            Copy(card, gEffects[g], 350, 420, 640, 90, 32, TextAlignmentOptions.Center);
        }

        float MuseumTop = y0 + gNames.Length * (BigH + Gap);
        var museum = Rule(page, 6 + gNames.Length, "DISCOVER MALOLOS", MuseumTop, 262);
        Copy(museum, "Visit the <b>Museum</b>\nfor stories, reels,\nand outfits.", 183, 168, 302, 112, 30);
        Photo(museum, "Museum", 532, 169, 296, 154);
        SetScrollHeight(page, MuseumTop + 262 + 18);

        var button = MalolosUI.Chunky(Content, "LetsRun", MalolosUI.Green, MalolosUI.GreenDark, out var face, 8, 5, () =>
        {
            var play = OnPlay; Close(); play?.Invoke();
        });
        MalolosUI.PlaceC(button, 350, ContentH - 53, 440, 88);
        MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Text(face, "LET'S RUN!", 52, TitleFont, Color.white), .24f, .8f));
    }

    RectTransform Rule(Transform parent, int number, string title, float top, float height)
    {
        var card = MalolosUI.Card(parent, "Rule" + number, MalolosUI.Cream, out var face);
        MalolosUI.PlaceC(card, 350, top + height / 2, 700, height);
        var badge = MalolosUI.Img(face, "StepBadge", MalolosUI.Rounded, new Color(.85f, .92f, 1f)).rectTransform;
        MalolosUI.PlaceC(badge, 49, 39, 46, 46);
        MalolosUI.Fill(MalolosUI.Text(badge, number.ToString("00"), 28, TitleFont, MalolosUI.SkyDark));
        var heading = MalolosUI.Text(face, title, 37, TitleFont, MalolosUI.Ink, TextAlignmentOptions.Left);
        MalolosUI.PlaceC(heading.rectTransform, 378, 39, 578, 48);
        var rule = MalolosUI.Img(face, "HeadingDivider", null, new Color(.73f, .82f, .91f)).rectTransform;
        MalolosUI.PlaceC(rule, 350, 74, 642, 2);        return face;
    }

    void Copy(Transform parent, string text, float x, float y, float w, float h, float size = 24,
        TextAlignmentOptions alignment = TextAlignmentOptions.Left)
    {
        var t = Body(parent, text, size, MalolosUI.Ink, alignment);
        MalolosUI.PlaceC(t.rectTransform, x, y, w, h);
        t.raycastTarget = false;
    }

    /// <summary>A filled circle (the rounded sprite fully rounded on a square box).</summary>
    static RectTransform Disc(Transform parent, string name, float x, float y, float size, Color color)
    {
        var img = MalolosUI.Img(parent, name, MalolosUI.Rounded, color);
        img.pixelsPerUnitMultiplier = .25f;   // corner radius larger than half the box = a circle
        return MalolosUI.PlaceC(img.rectTransform, x, y, size, size);
    }

    /// <summary>Puts an icon in the middle of its parent, shifted so its visible art (tight sprite bounds, padding ignored) is centred.</summary>
    static void CenterIn(UnityEngine.UI.Image icon, float w, float h)
    {
        var rt = icon.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, .5f);
        rt.sizeDelta = new Vector2(w, h);
        var s = icon.sprite;
        if (s == null) { rt.anchoredPosition = Vector2.zero; return; }
        Vector2 full = s.rect.size / s.pixelsPerUnit;                       // whole image, in sprite units
        Vector2 middle = full * .5f - s.pivot / s.pixelsPerUnit;            // its centre, relative to the pivot
        Vector2 art = s.bounds.center;                                      // centre of the visible pixels
        float scale = Mathf.Min(w / full.x, h / full.y);                    // preserveAspect fit
        rt.anchoredPosition = -(art - middle) * scale;
    }

    void Photo(Transform parent, string name, float x, float y, float width, float height)
    {
        var frame = MalolosUI.Img(parent, name + "Frame", MalolosUI.Rounded, MalolosUI.SkyDark).rectTransform;
        MalolosUI.PlaceC(frame, x, y, width, height);
        var viewport = MalolosUI.Img(frame, "Crop", MalolosUI.Rounded, Color.white).rectTransform;
        MalolosUI.Stretch(viewport, 3);
        viewport.gameObject.AddComponent<UnityEngine.UI.Mask>().showMaskGraphic = false;
        var sprite = Resources.Load<Sprite>("HowToPlay_v01/" + name);
        var pictureRect = MalolosUI.Rect(viewport, "GameplayCapture");
        MalolosUI.Stretch(pictureRect);
        var picture = pictureRect.gameObject.AddComponent<UnityEngine.UI.RawImage>();
        picture.raycastTarget = false;
        if (sprite != null)
        {
            picture.texture = sprite.texture;
            float sourceAspect = sprite.rect.width / sprite.rect.height;
            float targetAspect = width / height;
            float u = Mathf.Min(1, targetAspect / sourceAspect);
            float v = Mathf.Min(1, sourceAspect / targetAspect);
            float zoom = name == "Museum" || name.StartsWith("Event") ? 1 : name == "Singkaban" ? .85f : .5f;   // 29 Nov: event captures show their whole band
            u *= zoom; v *= zoom;
            float focusY = name == "Museum" ? .76f : name == "Jump" ? .60f : name == "Slide" ? .37f : name == "EventPhoto" ? .62f : name == "EventTraffic" ? .64f : name.StartsWith("Event") ? .5f : .42f;
            float focusX = name == "InipitCurrent" || name == "Inipit" || name == "Ensaymada" || name == "Salakot" ? .55f : .5f;
            picture.uvRect = new Rect(Mathf.Clamp(focusX - u / 2, 0, 1 - u), Mathf.Clamp(focusY - v / 2, 0, 1 - v), u, v);
        }
    }

    void Gesture(Transform parent, string label, float x, float y, float width)
    {
        var pill = MalolosUI.Img(parent, "Gesture", MalolosUI.Rounded, MalolosUI.SkyDark).rectTransform;
        MalolosUI.PlaceC(pill, x, y, width, 30);
        MalolosUI.Fill(MalolosUI.Text(pill, label, 23, TitleFont, Color.white));
    }
}













