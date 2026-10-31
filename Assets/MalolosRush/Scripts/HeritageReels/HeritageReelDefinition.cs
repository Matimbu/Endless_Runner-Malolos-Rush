using System;
using UnityEngine;

/// <summary>Data for one Heritage Reel: shots, captions and stage stand-ins. Content lives here, not in the player.</summary>
[CreateAssetMenu(fileName = "Reel_", menuName = "Malolos Rush/Heritage Reel")]
public sealed class HeritageReelDefinition : ScriptableObject
{
    public const float MaxDuration = 30f;

    [Serializable]
    public class Shot
    {
        public string preset = "WideEstablish";
        [Min(.5f)] public float duration = 3f;
        [Tooltip("Camera path, in stage space (facade centre at origin, plaza towards +Z).")]
        public Vector3 camFrom, camTo, lookFrom, lookTo;
        [Range(20, 70)] public float fov = 48f;
        [Tooltip("Optional HeroOrbit: degrees the camera swings around the look point over the shot.")]
        public float orbitDegrees;
        [Tooltip("Shots from the time-shift onward show the period stage and period figures.")]
        public bool historic;
        public enum EaseKind { Auto, Smooth, EaseOut, EaseIn, Linear }
        [Tooltip("Auto picks by preset: dolly-ins ease in, pullbacks and close-ups ease out, orbits are smooth.")]
        public EaseKind ease = EaseKind.Auto;
        [Tooltip("Field of view at the end of the shot (0 = none). Pair with a dolly for a 'dolly zoom'.")]
        public float fovTo;
        [Tooltip("Handheld sway in metres (0 = locked off).")]
        public float sway = .03f;
        [Tooltip("Colour grade laid over the shot; alpha is the strength (0 = none). Blends between shots.")]
        public Color tint = new Color(0, 0, 0, 0);
        public string dateCard;
        [TextArea] public string caption;
    }

    [Serializable]
    public class Actor
    {
        public string label;
        public Vector3 pos;
        public float yaw;
        public float scale = 1f;
        public Color coat = new Color(.85f, .85f, .85f);
        public Color accent = new Color(.9f, .7f, .2f);
        public Color skin = new Color(.78f, .55f, .38f);
        [Tooltip("Metres per second; a gentle walk along the stage.")]
        public Vector3 walk;
        public bool desk;
        public bool plate;
    }

    [Tooltip("Stable reel ID. Matches the skin/set/landmark ID it belongs to (e.g. skin setId heneral_luna).")]
    public string reelId;
    [Tooltip("Album set ID (RelicSetDefinition.setId) that unlocks this reel; empty for non-landmark reels.")]
    public string setId;
    public string title;
    public string era;
    [Tooltip("Existing landmark prefab, instantiated as a copy. Never moved in the game world.")]
    public GameObject stagePrefab;
    [Tooltip("Resources path (no extension) of the REEL-ONLY model under Art/Reels/Resources. Loaded only while a reel plays and released afterwards, so it never costs memory in a run. Swap this for a higher-quality model freely - the in-game asset is untouched.")]
    public string stageResource;
    [Tooltip("If > 0 the prefab is scaled so its largest dimension is this many metres, then stood on the ground.")]
    public float fitSize;
    public Vector3 stageOffset;
    [Tooltip("Remove gameplay scripts from the copy (skins, vehicles) so it is a pure visual.")]
    public bool stripScripts;
    [Tooltip("Played on the stage prefab's Animator (skins).")]
    public RuntimeAnimatorController animatorController;
    public Prop[] props = new Prop[0];
    public float stageYaw;
    [Tooltip("Rotation about X, to lay an upright pickup model flat before fitting.")]
    public float stageTilt;
    public float spinDegPerSec;
    public Color groundColor = new Color(.52f, .62f, .38f);
    public Color backdrop = new Color(.55f, .78f, .95f);
    public bool bigGround = true;
    [Tooltip("Stand-ins are always visible and the notice always shown (non-historic reels).")]
    public bool actorsAlwaysVisible;
    [Serializable]
    public class Prop
    {
        public GameObject prefab;
        [Tooltip("Resources path of the reel-only model (loaded only while watching). Preferred over prefab.")]
        public string resource;
        public Vector3 pos;
        public float yaw;
        [Tooltip("If > 0 the largest dimension is scaled to this many metres.")]
        public float fitSize;
    }

    public enum UnlockRule { Open, AlbumStory, SkinOwned, PowerUpCollected, StopVisited }
    [Header("Museum unlock")]
    public UnlockRule unlockRule = UnlockRule.Open;
    [Tooltip("SkinOwned: skinId. PowerUpCollected: PowerUpType name. StopVisited: text found in the route stop name. AlbumStory: uses setId.")]
    public string unlockId;
    [Tooltip("Shown on the locked card.")]
    public string unlockHint;
    public Shot[] shots = new Shot[0];
    public Actor[] actors = new Actor[0];
    public string endTitle;
    [TextArea] public string endCaption;
    [TextArea] public string sourceNotes;
    [Tooltip("Reference URLs for every factual caption in this reel.")]
    public string[] sourceUrls = new string[0];
    [Tooltip("Short on-screen credit shown on the end card.")]
    public string sourceLine;
    [Tooltip("Widescreen black bars and a soft vignette, for a film look.")]
    public bool cinematic;
    public bool historicalReviewRequired = true;
    [Tooltip("Honest label shown while period shots play.")]
    public string reconstructionNotice = "STAND-IN FIGURES - HISTORICAL RECONSTRUCTION";

    public float TotalDuration { get { float t = 0; foreach (var s in shots) if (s != null) t += s.duration; return t; } }
    public bool IsPlayable => (stagePrefab != null || !string.IsNullOrEmpty(stageResource) || (props != null && props.Length > 0) || (actors != null && actors.Length > 0)) && shots != null && shots.Length > 0 && TotalDuration <= MaxDuration + .01f;
}
