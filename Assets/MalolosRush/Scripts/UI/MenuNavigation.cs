using System;
using UnityEngine;

/// <summary>One shared page-back control, positioned relative to each screen's safe area.</summary>
public static class MenuNavigation
{
    public static RectTransform Back(Transform parent, float safeTop, Action onBack)
    {
        var button = CustomizeUI.Button(parent, "Back", false, out var face, onBack);
        MalolosUI.PlaceC(button, 64, safeTop + 54, 80, 72);
        CustomizeUI.Symbol(face, "back", 35, 31, 50, Color.white);
        MalolosUI.Stretch(MalolosUI.Img(button, "TapArea", null, new Color(0, 0, 0, 0), true).rectTransform, -12f); // invisible, ~104x96 so it's easy to hit

        return button;
    }
}
