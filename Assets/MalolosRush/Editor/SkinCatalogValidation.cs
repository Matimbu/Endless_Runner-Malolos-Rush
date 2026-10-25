using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class SkinCatalogValidation
{
    public const string CatalogPath = "Assets/MalolosRush/Data/Skins/SkinCatalog.asset";
    public static readonly string[] RequiredTriggers = { "Jump", "Slide", "Caught", "Restart" };

    [MenuItem("Malolos Rush/Skins/Validate Catalog and Animators")]
    public static void Run()
    {
        var issues = Inspect(AssetDatabase.LoadAssetAtPath<SkinCatalog>(CatalogPath));
        foreach (string issue in issues) Debug.LogWarning("Skin check: " + issue);
        Debug.Log("Skin catalog check complete: " + issues.Count + " issue(s). Placeholder skins are reported until their models exist.");
    }

    public static List<string> Inspect(SkinCatalog catalog)
    {
        var issues = new List<string>();
        if (catalog == null) { issues.Add("SkinCatalog is missing."); return issues; }
        var ids = new Dictionary<string, SkinDefinition>(StringComparer.Ordinal);
        var entries = new HashSet<SkinDefinition>();
        var setIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var skin in catalog.skins)
        {
            if (skin == null) { issues.Add("Catalog contains a null entry."); continue; }
            if (!entries.Add(skin)) issues.Add("Repeated catalog entry: " + skin.name);
            if (string.IsNullOrWhiteSpace(skin.skinId)) issues.Add("Empty skinId: " + skin.name);
            if (!string.IsNullOrWhiteSpace(skin.setId) && !setIds.Add(skin.setId)) issues.Add("Duplicate setId: " + skin.setId);
            if (skin.UsesSetRewards && string.IsNullOrWhiteSpace(skin.setId)) issues.Add(skin.name + ": reward skin needs a setId.");
            if (skin.unlockMethod == SkinDefinition.UnlockMethod.CollectionCompletion
                && (skin.unlockRequirements == null || !skin.unlockRequirements.IsConfigured))
                issues.Add(skin.name + ": complete educational checklist pending; achievement locked.");
            if (skin.unlockMethod == SkinDefinition.UnlockMethod.RelicTokens && skin.relicTokenCost <= 0)
                issues.Add(skin.name + ": token price pending; purchases disabled.");
            if (skin.UsesSetRewards && skin.needsRiderRefit) issues.Add(skin.name + ": rider refit pending.");
            if (skin.visualPrefab == null) { issues.Add(skin.name + ": no visual prefab (placeholder)."); continue; }
            var animator = skin.visualPrefab.GetComponentInChildren<Animator>(true);
            if (animator == null || animator.avatar == null || !animator.avatar.isValid || !animator.avatar.isHuman)
                issues.Add(skin.name + ": missing valid Humanoid avatar.");
            var controller = skin.animatorController != null ? skin.animatorController : catalog.defaultAnimatorController;
            if (controller == null) { issues.Add(skin.name + ": missing animation controller."); continue; }
            // An Animator instance exposes parameters for both controllers and override controllers.
            var test = new GameObject("SkinParameterCheck") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var a = test.AddComponent<Animator>(); a.runtimeAnimatorController = controller;
                foreach (string trigger in RequiredTriggers)
                {
                    bool found = false;
                    foreach (var parameter in a.parameters)
                        if (parameter.name == trigger && parameter.type == AnimatorControllerParameterType.Trigger) found = true;
                    if (!found) issues.Add(skin.name + ": missing Trigger parameter " + trigger);
                    if (found && !HasTransition(controller, trigger))
                        issues.Add(skin.name + ": no transition uses Trigger " + trigger);
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(test); }
        }
        // Scan all definitions, including unlisted ones, so duplicate IDs cannot hide outside the catalog.
        foreach (string guid in AssetDatabase.FindAssets("t:SkinDefinition", new[] { "Assets/MalolosRush/Data/Skins" }))
        {
            var skin = AssetDatabase.LoadAssetAtPath<SkinDefinition>(AssetDatabase.GUIDToAssetPath(guid));
            if (!entries.Contains(skin)) issues.Add("Missing from catalog: " + AssetDatabase.GetAssetPath(skin));
            if (string.IsNullOrWhiteSpace(skin.skinId)) continue;
            if (ids.TryGetValue(skin.skinId, out var previous) && previous != skin)
                issues.Add("Duplicate skinId '" + skin.skinId + "': " + previous.name + " and " + skin.name);
            else ids[skin.skinId] = skin;
        }
        return issues;
    }

    static bool HasTransition(RuntimeAnimatorController controller, string trigger)
    {
        while (controller is AnimatorOverrideController overrides) controller = overrides.runtimeAnimatorController;
        if (!(controller is AnimatorController graph)) return false;
        foreach (var layer in graph.layers)
            if (HasTransition(layer.stateMachine, trigger)) return true;
        return false;
    }

    static bool HasTransition(AnimatorStateMachine machine, string trigger)
    {
        foreach (var transition in machine.anyStateTransitions)
            foreach (var condition in transition.conditions) if (condition.parameter == trigger) return true;
        foreach (var child in machine.states)
            foreach (var transition in child.state.transitions)
                foreach (var condition in transition.conditions) if (condition.parameter == trigger) return true;
        foreach (var child in machine.stateMachines) if (HasTransition(child.stateMachine, trigger)) return true;
        return false;
    }
}
