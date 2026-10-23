using System.Collections.Generic;
using UnityEngine;

/// <summary>References for the reference-led menu presentation; existing art stays in its original folders.</summary>
public sealed class MenuPresentationArt : ScriptableObject
{
    public Sprite schoolPhoto, meBackdrop, classroomBackdrop;
    public List<RelicDefinition> relics = new();
}
