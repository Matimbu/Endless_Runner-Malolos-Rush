using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>Profile reads the existing score name, best score, coin bank and equipped skin.</summary>
public sealed class PlayerProfileScreen : MenuScreen
{
    public List<SkinDefinition> Skins = new();
    public int RelicsFound, RelicsTotal;
    public Action OnScores, OnShop;
    protected override string Title => "PROFILE";
    protected override string Subtitle => "Your runner. Your best run.";

    protected override void BuildContent()
    {
        var items = ScrollArea(Content, 0, ContentH);
        var skin = MenuProgress.Equipped(Skins);
        var hero = MalolosUI.Card(items, "Runner", Color.white, out var face);
        MalolosUI.PlaceC(hero, 350, 170, 700, 300);
        Sprite portrait = skin != null && skin.icon != null ? skin.icon : Art.runnerStudent;
        bool hasPortrait = skin != null && (skin.icon != null || skin.ownedByDefault);
        MalolosUI.PlaceC(MalolosUI.Img(face, "Portrait", portrait, hasPortrait ? Color.white : MalolosUI.Slate).rectTransform,
            162, 150, 280, 280);
        string playerName = ScoreDatabase.CleanName(ScoreDatabase.LastName);
        var name = MalolosUI.Text(face, playerName.ToUpperInvariant(), 62, TitleFont, MalolosUI.Ink, TextAlignmentOptions.Left);
        MalolosUI.PlaceC(name.rectTransform, 496, 72, 364, 84);
        name.enableAutoSizing = true; name.fontSizeMin = 32; name.fontSizeMax = 62;
        var tag = MalolosUI.Chunky(face, "Equipped", MalolosUI.Green, MalolosUI.GreenDark, out var tf, 4, 3);
        MalolosUI.PlaceC(tag, 446, 151, 260, 42);
        MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Text(tf, "SELECTED SKIN", 28, TitleFont, Color.white), .22f, 0));
        var skinName = Body(face, skin != null ? skin.displayName : "Default runner", 29, MalolosUI.Ink);
        MalolosUI.PlaceC(skinName.rectTransform, 496, 226, 364, 88);

        var stats = MalolosUI.Card(items, "Stats", Color.white, out var sf);
        MalolosUI.PlaceC(stats, 350, 421, 700, 160);
        Stat(sf, 122, "BEST SCORE", MenuProgress.BestScore().ToString("N0"));
        Stat(sf, 350, "COINS", SkinShop.GetCoins().ToString("N0"));
        Stat(sf, 578, "RELICS", $"{RelicsFound} / {RelicsTotal}");
        ActionButton(items, "Scores", "HIGH SCORES", 173, MalolosUI.Sky, MalolosUI.SkyDark, OnScores);
        ActionButton(items, "ChangeSkin", "CHANGE SKIN", 527, MalolosUI.Red, MalolosUI.RedDark, OnShop);
        MalolosUI.PlaceC(Body(items, "Saved on this device", 24, Color.white, TextAlignmentOptions.Center).rectTransform,
            350, 659, 700, 48);
        SetScrollHeight(items, 710);
    }

    void Stat(Transform parent, float x, string label, string value)
    {
        MalolosUI.PlaceC(MalolosUI.Text(parent, label, 28, TitleFont, MalolosUI.GreyDark).rectTransform, x, 42, 210, 44);
        var number = MalolosUI.Text(parent, value, 50, TitleFont, MalolosUI.Ink);
        MalolosUI.PlaceC(number.rectTransform, x, 103, 210, 72);
        number.enableAutoSizing = true; number.fontSizeMin = 26; number.fontSizeMax = 50;
    }

    void ActionButton(Transform parent, string name, string label, float x, Color color, Color edge, Action action)
    {
        var button = MalolosUI.Chunky(parent, name, color, edge, out var face, 9, 5,
            () => { Close(); action?.Invoke(); });
        MalolosUI.PlaceC(button, x, 579, 330, 88);
        MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Text(face, label, 42, TitleFont, Color.white), .26f, .8f));
    }
}
