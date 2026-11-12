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
        [Tooltip("Seconds into this shot to hold its final camera framing until tapped. Negative disables the hold.")]
        public float showcaseAt = -1f;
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
        [Tooltip("Small 'SOURCE:' credit under the caption, e.g. \"Executive Order No. 173 (1965)\". Empty = none.")]
        public string cite;

        [Header("v2 camera and cut (all optional)")]
        [Tooltip("Bend the camera path through Cam Mid (crane arcs, swoops, curved tracking).")]
        public bool curved;
        public Vector3 camMid;
        [Tooltip("Dutch tilt in degrees at the start / end of the shot.")]
        public float rollFrom, rollTo;
        [Tooltip("Actor label: camera and look point move along with this actor (tracking shot).")]
        public string follow;
        public enum Cut { Auto, Hard, Flash, Whip, Dissolve, TimeShift, InkWipe, Glitch }
        [Tooltip("How this shot starts. Auto = the old behaviour (flash only when the era changes).")]
        public Cut transition = Cut.Auto;

        public enum Stamp { None, Myth, Fact }
        [Header("Myth vs Fact (optional)")]
        [Tooltip("Slams a MYTH? or FACT stamp onto the screen early in the shot.")]
        public Stamp stamp;
        [Tooltip("1-based shot number to play backwards during this shot (the people rewind; set the camera path yourself). 0 = off.")]
        public int rewindOf;

        [Header("Cooking / trivia (optional, engine v3)")]
        [Tooltip("Trivia card that slides in beside the action during this shot.")]
        [TextArea] public string chip;
        [Tooltip("Source line under the trivia card.")]
        public string chipCite;
        [Tooltip("Seconds into the shot before the trivia card slides in.")]
        public float chipAt = .5f;
        [Tooltip("Corner step counter, e.g. \"STEP 3/6\". Empty = hidden.")]
        public string step;
    }

    [Serializable]
    public class ActorAction
    {
        public enum Kind { Walk, Turn, RaiseHand, Point, Cheer, Bow, Talk, Sit, Clap }
        public Kind kind;
        [Tooltip("1-based shot number the action belongs to.")]
        public int shot = 1;
        [Tooltip("Seconds after that shot starts.")]
        public float at;
        public float duration = 1f;
        [Tooltip("Walk: destination. Turn / Point: point to face (stage space).")]
        public Vector3 target;
        [Tooltip("RaiseHand / Point: use the left hand.")]
        public bool left;
        [Tooltip("Optional Resources path of a humanoid clip for this action. Empty: Talk / Cheer / Clap use ReelClips defaults, the rest are posed by code.")]
        public string clip;
    }

    [Serializable]
    public class Ambient
    {
        // v3 cooking kinds: PopIn (model scales in), Knead (dough ball), RollOut (sheet + pin, then a log),
        // Coil (spiral bun drawn live, then rises and browns), Sprinkle (cheese / sugar falls), Drop (salted egg slices fall)
        // Dance (8 Nov): makes static performer meshes in the stage dance - resource = comma list of child-name prefixes,
        // travelTime = seconds per beat, size = energy (1 = parade, .4 = spectators), count > 0 = spin every N beats
        public enum Kind { Banderitas, Flag, Birds, Dust, Crowd, PassingProp, Candle, Fire, PopIn, Knead, RollOut, Coil, Sprinkle, Drop, Dance }
        public Kind kind;
        [Tooltip("Banderitas: start of the string. Flag: pole foot. Birds / Dust / Crowd: area centre. PassingProp: start. Candle: flame.")]
        public Vector3 pos;
        [Tooltip("Banderitas: end of the string. PassingProp: end of the path.")]
        public Vector3 to;
        [Tooltip("Flag: pole height. Birds / Dust / Crowd: area radius. PassingProp: size in metres.")]
        public float size = 5f;
        public int count = 12;
        [Tooltip("PassingProp: Resources path of the moving model (e.g. the kalesa).")]
        public string resource;
        [Tooltip("Shots where this is visible, e.g. \"1-2,9\". Empty = every shot.")]
        public string shots;
        [Tooltip("PassingProp: seconds to travel the path (loops).")]
        public float travelTime = 8f;
        public Color color = new Color(.95f, .3f, .3f);

        [Header("Cooking (v3)")]
        [Tooltip("Seconds after the first of its shots starts before it begins.")]
        public float delay;
        [Tooltip("Coil / RollOut: colour it turns into (baked, buttered). Sprinkle / Drop: unused.")]
        public Color color2 = new Color(.86f, .55f, .22f);
        [Tooltip("Coil / Knead: extra height when it rises (0.3 = 30%). Sprinkle / Drop: dome height of the bun they land on.")]
        public float rise;
        [Tooltip("Coil / RollOut: seconds for the colour change and rise, after the draw / flatten.")]
        public float riseTime = 1f;
        public float yaw;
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

        [Header("v2 (optional)")]
        [Tooltip("Resources path of a reel-only character model (a runner skin copy under ReelModels/_cast). Empty = capsule stand-in.")]
        public string modelResource;
        [Tooltip("Shots this person is in, e.g. \"3-6,8\". Empty = every historic shot (old behaviour).")]
        public string shots;
        [Tooltip("Sits on a chair (e.g. Mabini).")]
        public bool seated;
        [Tooltip("Optional Resources paths of humanoid clips (Mixamo). Empty = procedural pose.")]
        public string idleClip, walkClip;
        public bool upperBodyOnly;
        public ActorAction[] actions = new ActorAction[0];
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
    [Tooltip("v2: shots where the main model is shown, e.g. \"1-4,7-9\" (hide it while it is demolished). Empty = every shot.")]
    public string stageShots;
    [Serializable]
    public class MusicCue
    {
        [Min(1)] public int shot = 1;
        [Min(0)] public float at;
        [Min(0)] public float clipOffset;
        [Min(0)] public float duration;
        [Tooltip("Play once, then resume the previous looping cue at its interrupted position.")]
        public bool oneShot;
        [Tooltip("Resources path of the music clip; begins at this shot and loops until the next cue.")]
        public string resource;
    }
    public MusicCue[] musicCues = new MusicCue[0];
    public bool separateStampSound;
    public UnityEngine.Timeline.TimelineAsset musicTimeline;
    public float soundtrackDuration;
    public bool isOutfitShowcase;
    [Range(0f, 1f)] public float musicVolume = .16f;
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
        [Tooltip("Shots where this prop is visible, e.g. \"1,9\" for today-only cars. Empty = every shot.")]
        public string shots;
    }

    [Tooltip("v2: banderitas, flags, birds, dust, crowd, passing kalesa, candles.")]
    public Ambient[] ambient = new Ambient[0];
    [Tooltip("v2: film grain and scratches over historic shots.")]
    public bool filmGrain;
    [Tooltip("Camera near clip in metres. 0 = default 0.3; macro food shots need about 0.02.")]
    public float nearClip;
    [Tooltip("Myth vs Fact reels (reelIds) that play straight after this one, behind a 'PLOT TWIST' title.")]
    public string[] followUpReelIds = new string[0];

    /// <summary>Parses "3-6,8" into a test for 1-based shot numbers. Empty = always true.</summary>
    public static bool InShots(string spec, int shotNumber)
    {
        if (string.IsNullOrEmpty(spec)) return true;
        foreach (var part in spec.Split(','))
        {
            var p = part.Trim();
            if (p.Length == 0) continue;
            int dash = p.IndexOf('-');
            if (dash > 0)
            {
                if (int.TryParse(p.Substring(0, dash), out int a) && int.TryParse(p.Substring(dash + 1), out int b) && shotNumber >= a && shotNumber <= b) return true;
            }
            else if (int.TryParse(p, out int n) && n == shotNumber) return true;
        }
        return false;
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
    public bool IsPlayable => (stagePrefab != null || !string.IsNullOrEmpty(stageResource) || (props != null && props.Length > 0) || (actors != null && actors.Length > 0)) && shots != null && shots.Length > 0 && TotalDuration <= (musicTimeline != null ? Mathf.Max(MaxDuration, soundtrackDuration) : MaxDuration) + .01f;
}






