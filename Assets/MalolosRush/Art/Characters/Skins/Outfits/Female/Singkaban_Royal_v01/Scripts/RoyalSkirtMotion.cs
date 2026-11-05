using UnityEngine;

[CreateAssetMenu(menuName = "Malolos Rush/Skirt Motion")]
public sealed class RoyalSkirtMotion : ScriptableObject
{
    public string animatorState = "Base Layer.Jog";
    public AnimationClip auxiliaryClip;
    public bool loop = true;
    public string[] requiredTransformPaths;
}
