using System;
using UnityEngine;

/// <summary>Uses the player's email app. The player reviews and sends the message.</summary>
public static class BugReport
{
    public const string Recipient = "raywelfrancismartin@gmail.com";
    public static string ComposeUrl()
    {
        string subject = "Malolos Rush - Bug report";
        string body = "What happened?\n\nSteps to reproduce:\n1. \n2. \n\nExpected result:\n\nActual result:\n\nGame version: "
            + Application.version + "\nPlatform: " + Application.platform;
        return "mailto:" + Recipient + "?subject=" + Uri.EscapeDataString(subject) + "&body=" + Uri.EscapeDataString(body);
    }
    public static void OpenEmail() { if (!string.IsNullOrEmpty(Recipient)) Application.OpenURL(ComposeUrl()); }
}
