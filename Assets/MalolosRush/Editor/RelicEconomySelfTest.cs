using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>Tools > Malolos Rush > Relic Economy Self-Test (3 Nov 2026). Runs the collect -> save -> spend -> unlock rules on the real
/// save store (PlayerPrefs) with Barasoain Church as the test purchase, then puts every touched key back exactly as it was.
/// Edit mode only. Results go to the Console.</summary>
public static class RelicEconomySelfTest
{
    const string Museum = "barasoain_church";
    const string Outfit = "Skin_Singkaban_F_Test";

    [MenuItem("Tools/Malolos Rush/Relic Economy Self-Test")]
    public static void Run()
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("[RelicTest] Stop Play mode first."); return; }
        string[] intKeys = { RelicWallet.SaveKey, GameManager.TOTAL_COINS_KEY, HeritageMuseumCatalog.BoughtPrefix + Museum,
            "SkinOwned_" + Outfit, AdminMode.Key, RelicAlbumProgress.KeyPrefix + "barasoain_three_piece_v1",
            RelicAlbumProgress.LegacyPieceMaskPrefix + "barasoain_church" };
        string[] stringKeys = { RelicWallet.LastAwardedRunKey, "EquippedSkin" };
        var savedInts = new Dictionary<string, int?>(); var savedStrings = new Dictionary<string, string>();
        foreach (var k in intKeys) savedInts[k] = PlayerPrefs.HasKey(k) ? PlayerPrefs.GetInt(k) : (int?)null;
        foreach (var k in stringKeys) savedStrings[k] = PlayerPrefs.HasKey(k) ? PlayerPrefs.GetString(k) : null;
        int pass = 0, fail = 0;
        void Check(bool ok, string what) { if (ok) pass++; else fail++; Debug.Log((ok ? "[RelicTest] PASS " : "[RelicTest] FAIL ") + what); }
        try
        {
            PlayerPrefs.SetInt(AdminMode.Key, 0);   // unlock-all would hide real lock state
            PlayerPrefs.SetInt(RelicWallet.SaveKey, 0);
            PlayerPrefs.SetInt(GameManager.TOTAL_COINS_KEY, 1234);
            PlayerPrefs.DeleteKey(HeritageMuseumCatalog.BoughtPrefix + Museum);
            PlayerPrefs.DeleteKey("SkinOwned_" + Outfit);
            PlayerPrefs.DeleteKey(RelicWallet.LastAwardedRunKey);
            // Close Barasoain's free routes (passed quiz, old 9/9) for the test so the relic purchase itself is what opens it.
            PlayerPrefs.DeleteKey(RelicAlbumProgress.KeyPrefix + "barasoain_three_piece_v1");
            PlayerPrefs.DeleteKey(RelicAlbumProgress.LegacyPieceMaskPrefix + "barasoain_church");

            var catalog = HeritageMuseumCatalog.Load();
            HeritageMuseumCatalog.Entry entry = null;
            if (catalog != null) foreach (var e in catalog.entries) if (e != null && e.id == Museum) entry = e;
            Check(entry != null && entry.Reel != null, "Barasoain Church card and reel exist");
            Check(entry != null && entry.RelicCost == 20, "Barasoain Church price from the table is 20 (got " + (entry != null ? entry.RelicCost : -1) + ")");

            // Collect -> bank once
            Check(RelicWallet.TryAwardRun("selftest-run-1", 12), "Run with 12 relics is banked");
            Check(RelicWallet.Balance == 12, "Balance 12 after the run");
            Check(!RelicWallet.TryAwardRun("selftest-run-1", 12) && RelicWallet.Balance == 12, "Same run cannot be banked twice");
            Check(!RelicWallet.TryAwardRun("selftest-run-2", 0) && RelicWallet.Balance == 12, "A run with 0 relics changes nothing");

            // Unaffordable
            bool storyAlready = entry != null && entry.IsUnlocked;   // a passed quiz also opens it; then purchase is not offered
            if (!storyAlready)
            {
                Check(!entry.TryBuy() && RelicWallet.Balance == 12 && !entry.IsBought, "12 relics cannot buy a 20-relic exhibit");
                Check(RelicWallet.TryAwardRun("selftest-run-2", 10) && RelicWallet.Balance == 22, "Second run banks 10 (balance 22)");
                Check(entry.CanBuy, "Exhibit is for sale and affordable");
                Check(entry.TryBuy() && RelicWallet.Balance == 2, "Buying Barasoain Church deducts exactly 20 (balance 2)");
                Check(!entry.TryBuy() && RelicWallet.Balance == 2, "Double tap / retry does not charge again");
                Check(entry.IsUnlocked && HeritageReelLibrary.IsUnlocked(entry.Reel), "Card and its reel are unlocked");
                Check(PlayerPrefs.GetInt(HeritageMuseumCatalog.BoughtPrefix + Museum, 0) == 1, "Unlock flag is in the save store");
                Check(!entry.CanBuy, "An owned exhibit is not offered again");
            }
            else Debug.Log("[RelicTest] SKIP Barasoain purchase: already open through its passed quiz in this save");

            // Outfit purchase: separate unlock and equip, coins untouched
            var skins = new List<SkinDefinition>();
            foreach (var guid in AssetDatabase.FindAssets("t:SkinDefinition"))
            {
                var s = AssetDatabase.LoadAssetAtPath<SkinDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (s != null && s.skinId == Outfit) skins.Add(s);
            }
            var skin = skins.Count > 0 ? skins[0] : null;
            Check(skin != null && SkinShop.RelicCost(skin) == 85, "Female Singkaban costs 85 relics");
            PlayerPrefs.SetInt(RelicWallet.SaveKey, 84);
            Check(skin != null && !SkinShop.CanAfford(skin) && !SkinShop.TryPurchase(skin) && RelicWallet.Balance == 84, "84 relics cannot buy it");
            PlayerPrefs.SetInt(RelicWallet.SaveKey, 100);
            Check(skin != null && SkinShop.TryPurchase(skin) && RelicWallet.Balance == 15 && SkinShop.IsOwned(skin), "100 -> 15 relics, outfit owned");
            Check(SkinShop.GetCoins() == 1234, "Coins unchanged by relic purchases");
            Check(skin != null && !SkinShop.TryPurchase(skin) && RelicWallet.Balance == 15, "Owned outfit cannot be bought again");
            Check(skin != null && !SkinShop.IsEquipped(skin), "Unlocking does not equip");

            // Never negative
            PlayerPrefs.SetInt(RelicWallet.SaveKey, -5);
            Check(RelicWallet.Balance == 0, "A corrupt negative balance reads as 0");
        }
        finally
        {
            foreach (var kv in savedInts) { if (kv.Value.HasValue) PlayerPrefs.SetInt(kv.Key, kv.Value.Value); else PlayerPrefs.DeleteKey(kv.Key); }
            foreach (var kv in savedStrings) { if (kv.Value != null) PlayerPrefs.SetString(kv.Key, kv.Value); else PlayerPrefs.DeleteKey(kv.Key); }
            PlayerPrefs.Save();
            Debug.Log($"[RelicTest] Done: {pass} passed, {fail} failed. Saves restored.");
        }
    }
}
