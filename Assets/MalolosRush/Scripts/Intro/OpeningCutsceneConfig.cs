using UnityEngine;

/// <summary>
/// References for the 12-second opening cutscene ("The Lost Yellow Student Pass"). Lives in Resources so no scene has to be edited.
/// Only visual-only copies of these prefabs are ever used - the real player and the gameplay guard are never touched.
/// </summary>
[CreateAssetMenu(fileName = "OpeningCutsceneConfig", menuName = "Malolos Rush/Opening Cutscene Config")]
public class OpeningCutsceneConfig : ScriptableObject
{
    [Tooltip("Approved School Boy visual (Rounded Style 03). Intro only; gameplay keeps the selected skin.")]
    public GameObject studentPrefab;
    public RuntimeAnimatorController studentController;
    [Tooltip("Approved Guard visual. The gameplay guard stays off; this is a cosmetic copy.")]
    public GameObject guardPrefab;
    public RuntimeAnimatorController guardController;
    [Tooltip("Female security guard (FemaleGuard_v01). Used for both the chasing guard and the receptionist when set.")]
    public GameObject femaleGuardPrefab;
    [Tooltip("Shared humanoid controller with Idle, Walk, Jog, Run, RunHold, PickUp, Panic, Shout states for the student and both guards.")]
    public RuntimeAnimatorController introController;
    [Tooltip("Where in the Run clip the standing pose sits (legs together, 0-1)")]
    [Range(0f, 1f)] public float standingPoseTime = 0.25f;
}
