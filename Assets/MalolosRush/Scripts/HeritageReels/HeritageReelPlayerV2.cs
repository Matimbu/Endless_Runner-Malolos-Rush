using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.UI;

/// <summary>
/// Reel engine v2 (2 Nov 2026, docs/REEL_ENGINE_V2_PLAN.md): per-shot cast, runner-skin actors that walk, turn and
/// gesture, curved / rolling / following cameras, Whip / Dissolve / TimeShift / InkWipe cuts, film grain, and ambient
/// life (banderitas, flag, birds, dust, crowd, passing kalesa, candles). Every v2 field is optional, so older reels
/// play exactly as before. Everything is built under the reel stage and destroyed with the player.
/// </summary>
public sealed partial class HeritageReelPlayer
{
    float[] shotStarts;
    readonly List<Mesh> meshes = new List<Mesh>();
    readonly List<Texture> v2Textures = new List<Texture>();
    readonly List<KeyValuePair<GameObject, string>> shotVisibility = new List<KeyValuePair<GameObject, string>>();
    readonly Dictionary<string, Figure> figureByLabel = new Dictionary<string, Figure>();
    readonly List<AmbientRuntime> ambients = new List<AmbientRuntime>();

    RenderTexture prevRt;
    RawImage prevImg, streakImg, inkImg, grainImg, scratchImg;
    float whip = -1f, dissolve = -1f, dissolveDur = .6f, ink = -1f, grainBurst;
    bool inkApplied;

    // ------------------------------------------------------------------ actor rig

    sealed class Rig
    {
        public Animator anim;
        public bool procedural;
        public PlayableGraph graph;
        public AnimationMixerPlayable mixer;
        public bool hasWalkClip;
        public AnimationClipPlayable idlePlayable;
        public float idlePhase;
        public AnimationClipPlayable walkPlayable; public float walkCycleDist = 1.4f;   // metres per walk cycle (stride sync)
        public readonly List<KeyValuePair<HeritageReelDefinition.ActorAction, AnimationClipPlayable>> actionClips = new List<KeyValuePair<HeritageReelDefinition.ActorAction, AnimationClipPlayable>>();
        public Transform hips, spine, head, lUp, lLo, lHand, rUp, rLo, rHand, lThigh, lCalf, lFoot, rThigh, rCalf, rFoot;
        public Transform[] bones;
        public Quaternion[] rest;
        public float hipsHeight;
        public Transform[] fixedLowerBody;
        public Quaternion[] fixedLowerRotations;
        public Vector3[] fixedLowerPositions;
    }

    void ComputeShotStarts()
    {
        shotStarts = new float[def.shots.Length + 1];
        float acc = 0f;
        for (int i = 0; i < def.shots.Length; i++) { shotStarts[i] = acc; acc += def.shots[i].duration; }
        shotStarts[def.shots.Length] = acc;
    }

    float ActionStart(HeritageReelDefinition.ActorAction act)
    {
        int i = Mathf.Clamp(act.shot - 1, 0, def.shots.Length - 1);
        return shotStarts[i] + act.at;
    }

    /// <summary>Builds a runner-skin person (or nothing, and the caller makes a capsule).</summary>
    bool BuildModelActor(Figure f, HeritageReelDefinition.Actor a, Shader shader)
    {
        if (string.IsNullOrEmpty(a.modelResource)) return false;
        var prefab = Resources.Load<GameObject>(a.modelResource);
        if (prefab == null) return false;
        var inst = Instantiate(prefab, f.root);
        inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = Quaternion.identity;
        foreach (var mb in inst.GetComponentsInChildren<MonoBehaviour>(true)) if (mb != null) Destroy(mb);
        foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Destroy(c);
        foreach (var rb in inst.GetComponentsInChildren<Rigidbody>(true)) Destroy(rb);

        // stand him 1.68 m tall with his feet on the ground
        var rs = inst.GetComponentsInChildren<Renderer>(true);
        if (rs.Length > 0)
        {
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            if (b.size.y > .01f) inst.transform.localScale *= 1.68f / b.size.y;
            b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            inst.transform.position += new Vector3(0, f.root.position.y - b.min.y, 0);
        }
        f.model = inst.transform;
        f.modelBaseY = inst.transform.localPosition.y;

        var anim = inst.GetComponentInChildren<Animator>(true);
        if (anim == null || !anim.isHuman || anim.avatar == null || !anim.avatar.isValid) return true;
        var rig = new Rig { anim = anim };
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        anim.updateMode = AnimatorUpdateMode.UnscaledTime;
        anim.runtimeAnimatorController = null;
        Transform T(HumanBodyBones hb) => anim.GetBoneTransform(hb);

        // Mixamo clips (Art/Reels/Resources/ReelClips) are the default; an actor can name its own
        var idle = Resources.Load<AnimationClip>(string.IsNullOrEmpty(a.idleClip) ? DefaultIdle : a.idleClip);
        // 4 Nov: baro't saya women jog-walk (Mixamo Jogging, in place) - the long saya hides the shorter stride better
        string walkPath = !string.IsNullOrEmpty(a.walkClip) ? a.walkClip
                        : (a.modelResource ?? "").Contains("BaroSaya") ? WomanWalk : DefaultWalk;
        var walk = Resources.Load<AnimationClip>(walkPath);
        if (idle != null)
        {
            rig.graph = PlayableGraph.Create("ReelActor_" + a.label);
            rig.graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var output = AnimationPlayableOutput.Create(rig.graph, "Reel", anim);
            var clipActions = new List<KeyValuePair<HeritageReelDefinition.ActorAction, AnimationClip>>();
            if (a.actions != null)
                foreach (var act in a.actions)
                {
                    var c = ActionClip(act, a.label);
                    if (c != null) clipActions.Add(new KeyValuePair<HeritageReelDefinition.ActorAction, AnimationClip>(act, c));
                }
            rig.mixer = AnimationMixerPlayable.Create(rig.graph, 2 + clipActions.Count);
            var ip = AnimationClipPlayable.Create(rig.graph, idle);
            rig.idlePlayable = ip; rig.idlePhase = f.phase; ip.Pause();
            rig.graph.Connect(ip, 0, rig.mixer, 0);
            if (walk != null)
            {
                rig.walkPlayable = AnimationClipPlayable.Create(rig.graph, walk);
                rig.walkPlayable.Pause();   // time comes from the distance walked, so feet don't slide and the cycle always loops
                rig.walkCycleDist = walk.length * (walkPath == WomanWalk ? 1.1f : 1.35f);
                rig.graph.Connect(rig.walkPlayable, 0, rig.mixer, 1); rig.hasWalkClip = true;
            }
            for (int i = 0; i < clipActions.Count; i++)
            {
                var cp = AnimationClipPlayable.Create(rig.graph, clipActions[i].Value);
                cp.Pause();   // driven from reel time so Seek and replays match
                rig.graph.Connect(cp, 0, rig.mixer, 2 + i);
                rig.actionClips.Add(new KeyValuePair<HeritageReelDefinition.ActorAction, AnimationClipPlayable>(clipActions[i].Key, cp));
            }
            rig.mixer.SetInputWeight(0, 1f);
            output.SetSourcePlayable(rig.mixer);
            anim.enabled = true;
            rig.graph.Play();
        }
        else
        {
            anim.Rebind(); anim.Update(0f);
            anim.enabled = false;   // posed by hand from here
            rig.procedural = true;
            RelaxArm(T(HumanBodyBones.LeftUpperArm), T(HumanBodyBones.LeftLowerArm), T(HumanBodyBones.LeftHand), true);
            RelaxArm(T(HumanBodyBones.RightUpperArm), T(HumanBodyBones.RightLowerArm), T(HumanBodyBones.RightHand), false);
        }
        rig.hips = T(HumanBodyBones.Hips); rig.spine = T(HumanBodyBones.Spine);
        rig.head = T(HumanBodyBones.Head);
        rig.lUp = T(HumanBodyBones.LeftUpperArm); rig.lLo = T(HumanBodyBones.LeftLowerArm); rig.lHand = T(HumanBodyBones.LeftHand);
        rig.rUp = T(HumanBodyBones.RightUpperArm); rig.rLo = T(HumanBodyBones.RightLowerArm); rig.rHand = T(HumanBodyBones.RightHand);
        rig.lThigh = T(HumanBodyBones.LeftUpperLeg); rig.lCalf = T(HumanBodyBones.LeftLowerLeg); rig.lFoot = T(HumanBodyBones.LeftFoot);
        rig.rThigh = T(HumanBodyBones.RightUpperLeg); rig.rCalf = T(HumanBodyBones.RightLowerLeg); rig.rFoot = T(HumanBodyBones.RightFoot);
        rig.bones = new[] { rig.hips, rig.spine, rig.head, rig.lUp, rig.lLo, rig.rUp, rig.rLo, rig.lThigh, rig.lCalf, rig.rThigh, rig.rCalf };
        rig.rest = new Quaternion[rig.bones.Length];
        for (int i = 0; i < rig.bones.Length; i++) if (rig.bones[i] != null) rig.rest[i] = rig.bones[i].localRotation;
        rig.hipsHeight = rig.hips != null ? rig.hips.position.y - f.root.position.y : .95f;
        if (a.upperBodyOnly)
        {
            rig.graph.Evaluate(0f);
            rig.fixedLowerBody = new[] { rig.hips, rig.lThigh, rig.lCalf, rig.lFoot, rig.rThigh, rig.rCalf, rig.rFoot, T(HumanBodyBones.LeftToes), T(HumanBodyBones.RightToes) };
            rig.fixedLowerRotations = new Quaternion[rig.fixedLowerBody.Length];
            rig.fixedLowerPositions = new Vector3[rig.fixedLowerBody.Length];
            for (int i = 0; i < rig.fixedLowerBody.Length; i++) if (rig.fixedLowerBody[i] != null)
            {
                rig.fixedLowerRotations[i] = rig.fixedLowerBody[i].localRotation;
                rig.fixedLowerPositions[i] = rig.fixedLowerBody[i].localPosition;
            }
        }
        f.rig = rig;
        return true;
    }

    const string DefaultIdle = "ReelClips/Idle", DefaultWalk = "ReelClips/Cast/pedro", WomanWalk = "ReelClips/Cast/female";
    static readonly string[] TalkClips = { "ReelClips/Talk_A", "ReelClips/Talk_B", "ReelClips/Talk_C", "ReelClips/Talk_D" };

    /// <summary>Clip for an action: its own, or the default for Talk / Cheer / Clap (talk varies by person). Null = posed by code.</summary>
    static AnimationClip ActionClip(HeritageReelDefinition.ActorAction act, string label)
    {
        string path = act.clip;
        if (string.IsNullOrEmpty(path))
            switch (act.kind)
            {
                case HeritageReelDefinition.ActorAction.Kind.Talk: path = TalkClips[Mathf.Abs((label ?? "").GetHashCode()) % TalkClips.Length]; break;
                case HeritageReelDefinition.ActorAction.Kind.Cheer: path = "ReelClips/Cheer"; break;
                case HeritageReelDefinition.ActorAction.Kind.Clap: path = "ReelClips/Clap"; break;
            }
        return string.IsNullOrEmpty(path) ? null : Resources.Load<AnimationClip>(path);
    }

    bool HasClip(Rig r, HeritageReelDefinition.ActorAction act)
    {
        foreach (var kv in r.actionClips) if (kv.Key == act) return true;
        return false;
    }

    void BuildChair(Figure f, Shader shader)
    {
        var wood = MakeMat(shader, new Color(.36f, .22f, .13f));
        var seat = MakeMat(shader, new Color(.62f, .5f, .32f));
        Prim(PrimitiveType.Cube, f.root, new Vector3(0, .45f, -.05f), new Vector3(.5f, .06f, .5f), seat);
        Prim(PrimitiveType.Cube, f.root, new Vector3(0, .85f, -.28f), new Vector3(.5f, .8f, .05f), wood);
        foreach (var x in new[] { -.21f, .21f })
            foreach (var z in new[] { -.26f, .16f })
                Prim(PrimitiveType.Cube, f.root, new Vector3(x, .22f, z), new Vector3(.05f, .44f, .05f), wood);
    }

    /// <summary>Position, facing and walking state of an actor at reel time t (deterministic, so Seek works).</summary>
    void ActorState(Figure f, float time, out Vector3 pos, out float yaw, out bool walking, out float walkDist)
    {
        var a = f.actor;
        Vector3 velocity = a != null ? Vector3.ClampMagnitude(a.walk, 1.35f * PlaybackRate / ReelRate) : Vector3.zero;
        pos = f.start + velocity * time;
        yaw = a != null ? a.yaw : 0f;
        walking = a != null && a.walk != Vector3.zero;
        walkDist = velocity.magnitude * time;
        if (f.sortedActions == null) return;
        foreach (var act in f.sortedActions)
        {
            float s = ActionStart(act);
            if (time < s) break;
            float u = Mathf.Clamp01((time - s) / Mathf.Max(.01f, act.duration));
            if (act.kind == HeritageReelDefinition.ActorAction.Kind.Walk)
            {
                var from = pos;
                var dir = act.target - from; dir.y = 0f;
                // Preserve sub-0.1s hidden staging moves; visible walking stays near 1.08 m/s at .8 playback.
                if (act.duration >= .1f) u = Mathf.Clamp01((time - s) / Mathf.Max(act.duration, dir.magnitude / (1.35f * PlaybackRate / ReelRate)));
                pos = Vector3.Lerp(from, act.target, u);
                if (dir.sqrMagnitude > .0001f) yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, Mathf.Clamp01(u * 6f));
                walkDist += dir.magnitude * u;
                if (u > 0f && u < 1f) walking = true;
            }
            else if (act.kind == HeritageReelDefinition.ActorAction.Kind.Turn)
            {
                var dir = act.target - pos; dir.y = 0f;
                if (dir.sqrMagnitude > .0001f) yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, Mathf.SmoothStep(0f, 1f, u));
            }
        }
    }

    float Envelope(HeritageReelDefinition.ActorAction act, float time)
    {
        float s = ActionStart(act), tt = time - s;
        if (tt < 0f || tt > act.duration) return 0f;
        return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tt / .3f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((act.duration - tt) / .3f));
    }

    /// <summary>Reel time used for the people: during a rewind shot it runs backwards through the shot it rewinds.</summary>
    float ActorTime(float time)
    {
        int idx = def.shots.Length - 1;
        for (int i = 0; i < def.shots.Length; i++) if (time < shotStarts[i + 1]) { idx = i; break; }
        int src = def.shots[idx].rewindOf - 1;
        if (src < 0 || src >= def.shots.Length || src == idx) return time;
        float rel = (time - shotStarts[idx]) / Mathf.Max(.01f, def.shots[idx].duration);
        return Mathf.Lerp(shotStarts[src + 1] - .01f, shotStarts[src], Mathf.Clamp01(rel));
    }

    void TickFigures(float time)
    {
        time = ActorTime(time);
        foreach (var f in figures)
        {
            if (!f.root.gameObject.activeSelf) continue;
            ActorState(f, time, out var pos, out float yaw, out bool walking, out float walkDist);
            if (f.model == null)   // capsule stand-ins keep the old bob
                pos.y = f.start.y + Mathf.Abs(Mathf.Sin(walking ? walkDist * 4.5f : time * 1.4f + f.phase)) * (walking ? .05f : .015f);
            f.root.localPosition = pos;
            f.root.localRotation = Quaternion.Euler(0, yaw, 0);
            f.walking = walking; f.walkDist = walkDist;
            if (f.rig != null && f.rig.graph.IsValid()) MixClips(f.rig, walking, time, walkDist);
        }
    }

    /// <summary>Idle underneath, walk while moving, action clips on their envelopes (weights always sum to 1).</summary>
    void MixClips(Rig r, bool walking, float time, float walkDist)
    {
        if (r.walkPlayable.IsValid())
        {
            // Let the looping clip wrap internally; do not rewind its clock at each stride boundary.
            r.walkPlayable.SetTime(walkDist / Mathf.Max(.1f, r.walkCycleDist) * r.walkPlayable.GetAnimationClip().length);
            r.walkPlayable.SetDone(false);
        }
        if (r.idlePlayable.IsValid())
            r.idlePlayable.SetTime(time + r.idlePhase);
        float walkW = r.hasWalkClip ? Mathf.MoveTowards(r.mixer.GetInputWeight(1), walking ? 1f : 0f, Time.unscaledDeltaTime * 4f) : 0f;
        if (Paused) walkW = walking && r.hasWalkClip ? 1f : 0f;
        float actW = 0f;
        for (int i = 0; i < r.actionClips.Count; i++)
        {
            var act = r.actionClips[i].Key; var cp = r.actionClips[i].Value;
            float w = Envelope(act, time);
            cp.SetTime(Mathf.Max(0f, time - ActionStart(act)));
            r.mixer.SetInputWeight(2 + i, w);
            actW += w;
        }
        if (actW > 1f) { for (int i = 0; i < r.actionClips.Count; i++) r.mixer.SetInputWeight(2 + i, r.mixer.GetInputWeight(2 + i) / actW); actW = 1f; }
        walkW = Mathf.Min(walkW, 1f - actW);
        r.mixer.SetInputWeight(1, walkW);
        r.mixer.SetInputWeight(0, Mathf.Max(0f, 1f - walkW - actW));
        // Sample the pose in the same frame as actor travel, including pause/seek and crowd extras.
        r.graph.Evaluate(0f);
    }

    static void Aim(Transform bone, Transform child, Vector3 dir, float w)
    {
        if (bone == null || child == null || w <= .001f || dir.sqrMagnitude < 1e-6f) return;
        var cur = (child.position - bone.position).normalized;
        bone.rotation = Quaternion.FromToRotation(cur, Vector3.Slerp(cur, dir.normalized, Mathf.Clamp01(w))) * bone.rotation;
    }

    void LateUpdate()
    {
        if (!ready) return;
        float time = ActorTime(t);
        for (int fi = 0; fi < figures.Count + extras.Count; fi++)
        {
            var f = fi < figures.Count ? figures[fi] : extras[fi - figures.Count];
            var r = f.rig;
            if (masterAnimatedLabels.Contains(f.actor.label ?? "")) continue;
            if (r == null || !f.root.gameObject.activeSelf) continue;
            if (r.procedural) for (int i = 0; i < r.bones.Length; i++) if (r.bones[i] != null) r.bones[i].localRotation = r.rest[i];
            var root = f.root;
            Vector3 up = root.up, fwd = root.forward, right = root.right;
            float now = time;

            // seated (Mabini): thighs forward, shins down, body lowered onto the chair
            bool seated = f.actor.seated;
            if (f.sortedActions != null)
                foreach (var act in f.sortedActions)
                    if (act.kind == HeritageReelDefinition.ActorAction.Kind.Sit && time >= ActionStart(act) && time <= ActionStart(act) + act.duration) seated = true;
            if (f.model != null)
                f.model.localPosition = new Vector3(0, seated ? .5f - r.hipsHeight : 0f, seated ? -.08f : 0f) + new Vector3(0, f.modelBaseY, 0);
            if (seated)
            {
                Aim(r.lThigh, r.lCalf, fwd + up * .05f, 1f); Aim(r.rThigh, r.rCalf, fwd + up * .05f, 1f);
                Aim(r.lCalf, r.lFoot, -up + fwd * .05f, 1f); Aim(r.rCalf, r.rFoot, -up + fwd * .05f, 1f);
                Aim(r.lLo, r.lHand, fwd - up * .3f, .6f); Aim(r.rLo, r.rHand, fwd - up * .3f, .6f);
            }
            else if (f.walking && !r.hasWalkClip)
            {
                float ph = f.walkDist * 4.2f, sw = Mathf.Sin(ph);
                Aim(r.lThigh, r.lCalf, Quaternion.AngleAxis(26f * sw, right) * -up, 1f);
                Aim(r.rThigh, r.rCalf, Quaternion.AngleAxis(-26f * sw, right) * -up, 1f);
                Aim(r.lCalf, r.lFoot, Quaternion.AngleAxis(26f * sw - 30f * Mathf.Max(0f, -Mathf.Cos(ph)), right) * -up, 1f);
                Aim(r.rCalf, r.rFoot, Quaternion.AngleAxis(-26f * sw - 30f * Mathf.Max(0f, Mathf.Cos(ph)), right) * -up, 1f);
                Aim(r.lUp, r.lLo, Quaternion.AngleAxis(-18f * sw, right) * (-up - right * .25f), .8f);
                Aim(r.rUp, r.rLo, Quaternion.AngleAxis(18f * sw, right) * (-up + right * .25f), .8f);
            }
            if (r.procedural && r.head != null)   // a little life when standing still
                r.head.localRotation *= Quaternion.Euler(.8f * Mathf.Sin(now * .9f + f.phase), 3f * Mathf.Sin(now * .45f + f.phase), 0f);

            if (f.sortedActions == null) { RestoreFixedLowerBody(r); continue; }
            foreach (var act in f.sortedActions)
            {
                float w = Envelope(act, time);
                if (w <= 0f || HasClip(r, act)) continue;   // a clip already acts it out
                Transform up1 = act.left ? r.lUp : r.rUp, lo1 = act.left ? r.lLo : r.rLo, hand1 = act.left ? r.lHand : r.rHand;
                Vector3 side = act.left ? -right : right;
                switch (act.kind)
                {
                    case HeritageReelDefinition.ActorAction.Kind.RaiseHand:
                        Aim(up1, lo1, up + fwd * .2f + side * .15f, w); Aim(lo1, hand1, up + fwd * .1f, w); break;
                    case HeritageReelDefinition.ActorAction.Kind.Point:
                        if (up1 != null) { var d = stage.TransformPoint(act.target) - up1.position; Aim(up1, lo1, d, w); Aim(lo1, hand1, d, w); }
                        break;
                    case HeritageReelDefinition.ActorAction.Kind.Cheer:
                        float bounce = .85f + .15f * Mathf.Sin(now * 9f);
                        Aim(r.lUp, r.lLo, up - right * .35f, w * bounce); Aim(r.lLo, r.lHand, up, w);
                        Aim(r.rUp, r.rLo, up + right * .35f, w * bounce); Aim(r.rLo, r.rHand, up, w); break;
                    case HeritageReelDefinition.ActorAction.Kind.Bow:
                        if (r.spine != null) r.spine.rotation = Quaternion.AngleAxis(28f * w, right) * r.spine.rotation; break;
                    case HeritageReelDefinition.ActorAction.Kind.Talk:
                        Aim(lo1, hand1, fwd + up * (.25f + .25f * Mathf.Sin(now * 5f)) + side * .2f, w * .7f);
                        if (r.head != null) r.head.rotation = Quaternion.AngleAxis(5f * w * Mathf.Sin(now * 4f), right) * r.head.rotation; break;
                }
            }
            RestoreFixedLowerBody(r);
        }
    }

    void RestoreFixedLowerBody(Rig r)
    {
        if (r.fixedLowerBody == null) return;
        for (int i = 0; i < r.fixedLowerBody.Length; i++) if (r.fixedLowerBody[i] != null)
        {
            r.fixedLowerBody[i].localRotation = r.fixedLowerRotations[i];
            r.fixedLowerBody[i].localPosition = r.fixedLowerPositions[i];
        }
    }
    Figure FigureNamed(string label) => !string.IsNullOrEmpty(label) && figureByLabel.TryGetValue(label, out var f) ? f : null;

    bool FigureVisible(Figure f, int shotNumber, bool h) =>
        string.IsNullOrEmpty(f.shots) ? (h || !f.historicOnly) : HeritageReelDefinition.InShots(f.shots, shotNumber);

    void UpdateVisibility(int shotNumber)
    {
        foreach (var f in figures) f.root.gameObject.SetActive(FigureVisible(f, shotNumber, historic));
        foreach (var kv in shotVisibility) if (kv.Key != null) kv.Key.SetActive(HeritageReelDefinition.InShots(kv.Value, shotNumber));
        if (churchInstance != null && !string.IsNullOrEmpty(def.stageShots)) churchInstance.SetActive(HeritageReelDefinition.InShots(def.stageShots, shotNumber));
    }

    // ------------------------------------------------------------------ camera

    static Vector3 Bezier(Vector3 a, Vector3 m, Vector3 b, float e)
    {
        float u = 1f - e;
        return u * u * a + 2f * u * e * m + e * e * b;
    }

    /// <summary>Path point, look point and roll for a shot, including curves and actor following.</summary>
    void ShotCamera(HeritageReelDefinition.Shot shot, int idx, float e, float time, out Vector3 pos, out Vector3 look, out float roll)
    {
        look = Vector3.Lerp(shot.lookFrom, shot.lookTo, e);
        pos = shot.curved ? Bezier(shot.camFrom, shot.camMid, shot.camTo, e) : Vector3.Lerp(shot.camFrom, shot.camTo, e);
        var f = FigureNamed(shot.follow);
        if (f != null)
        {
            ActorState(f, time, out var now, out _, out _, out _);
            ActorState(f, shotStarts[idx], out var then, out _, out _, out _);
            var d = now - then; d.y = 0f;
            pos += d; look += d;
        }
        roll = Mathf.Lerp(shot.rollFrom, shot.rollTo, e);
        pos += StageOrigin; look += StageOrigin;
    }

    // ------------------------------------------------------------------ cuts

    /// <summary>Called when a new shot starts. Returns true if it took care of the era change itself.</summary>
    bool StartTransition(HeritageReelDefinition.Shot shot, bool firstShot)
    {
        ShowStamp(shot.stamp);
        if (firstShot) return false;
        bool eraChange = shot.historic != historic;
        switch (shot.transition)
        {
            case HeritageReelDefinition.Shot.Cut.Hard:
                if (eraChange) ApplyLook(shot.historic);
                return true;
            case HeritageReelDefinition.Shot.Cut.Flash:
                pendingHistoric = shot.historic; flashShotApplied = -1f; flash = 0f;
                return true;
            case HeritageReelDefinition.Shot.Cut.Whip:
                whip = 0f;
                if (eraChange) ApplyLook(shot.historic);
                return true;
            case HeritageReelDefinition.Shot.Cut.Dissolve:
            case HeritageReelDefinition.Shot.Cut.TimeShift:
                if (prevRt != null && rt != null) Graphics.Blit(rt, prevRt);
                dissolve = 0f;
                dissolveDur = shot.transition == HeritageReelDefinition.Shot.Cut.TimeShift ? 1.2f : .6f;
                if (shot.transition == HeritageReelDefinition.Shot.Cut.TimeShift) grainBurst = 1f;
                if (eraChange) ApplyLook(shot.historic);
                return true;
            case HeritageReelDefinition.Shot.Cut.InkWipe:
                ink = 0f; inkApplied = false; pendingHistoric = shot.historic;
                return true;
            case HeritageReelDefinition.Shot.Cut.Glitch:
                if (prevRt != null && rt != null) Graphics.Blit(rt, prevRt);
                glitch = 0f; grainBurst = 1f;
                if (eraChange) ApplyLook(shot.historic);
                return true;
            default:
                return false;
        }
    }

    // ------------------------------------------------------------------ Myth vs Fact: glitch slices and stamps

    const int GlitchSlices = 8;
    readonly RawImage[] glitchImgs = new RawImage[GlitchSlices];
    float glitch = -1f, stampT = -1f;
    RectTransform stampRect;
    Image stampBg;
    TMPro.TMP_Text stampText;

    void BuildMythOverlays(RectTransform croot)
    {
        for (int i = 0; i < GlitchSlices; i++)
        {
            var go = new GameObject("Glitch" + i, typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(croot, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = new Vector2(0, (float)i / GlitchSlices); r.anchorMax = new Vector2(1, (float)(i + 1) / GlitchSlices);
            r.offsetMin = r.offsetMax = Vector2.zero;
            var im = go.GetComponent<RawImage>(); im.texture = prevRt; im.raycastTarget = false; im.color = new Color(1, 1, 1, 0);
            im.uvRect = new Rect(0, (float)i / GlitchSlices, 1, 1f / GlitchSlices);
            glitchImgs[i] = im;
        }
        var sgo = new GameObject("MythFactStamp", typeof(RectTransform), typeof(Image), typeof(Outline));
        sgo.transform.SetParent(croot, false);
        stampRect = (RectTransform)sgo.transform;
        stampRect.anchorMin = new Vector2(.27f, .6f); stampRect.anchorMax = new Vector2(.73f, .76f);
        stampRect.offsetMin = stampRect.offsetMax = Vector2.zero;
        stampRect.localRotation = Quaternion.Euler(0, 0, 9f);
        stampBg = sgo.GetComponent<Image>(); stampBg.raycastTarget = false;
        var ol = sgo.GetComponent<Outline>(); ol.effectDistance = new Vector2(7, -7);
        stampText = MalolosUI.Text(stampRect, "", 90, MalolosUI.TitleFont, Color.white);
        var tr = stampText.rectTransform; tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = tr.offsetMax = Vector2.zero;
        stampText.alignment = TMPro.TextAlignmentOptions.Center;
        stampText.enableAutoSizing = true; stampText.fontSizeMin = 24; stampText.fontSizeMax = 140;
        sgo.SetActive(false);
    }

    void ShowStamp(HeritageReelDefinition.Shot.Stamp s)
    {
        if (stampRect == null) return;
        if (s == HeritageReelDefinition.Shot.Stamp.None) { stampRect.gameObject.SetActive(false); stampT = -1f; return; }
        bool myth = s == HeritageReelDefinition.Shot.Stamp.Myth;
        var ink = myth ? new Color(.86f, .12f, .12f) : new Color(.1f, .62f, .25f);
        stampBg.color = new Color(1f, .97f, .9f, .88f);
        stampBg.GetComponent<Outline>().effectColor = ink;
        stampText.text = myth ? "MYTH?" : "FACT";
        stampText.color = ink;
        stampRect.localRotation = Quaternion.Euler(0, 0, myth ? 9f : -7f);
        stampRect.gameObject.SetActive(true);
        stampT = 0f;
    }

    void TickMyth(float dt)
    {
        if (stampT >= 0f && stampRect != null)
        {
            stampT += dt;
            float u = Mathf.Clamp01((stampT - .25f) / .18f);   // slams in a beat after the cut
            float s = stampT < .25f ? 0f : Mathf.Lerp(2.4f, 1f, u * u) + (u >= 1f ? .025f * Mathf.Sin(stampT * 40f) * Mathf.Exp(-(stampT - .43f) * 8f) : 0f);
            stampRect.localScale = Vector3.one * s;
        }
        if (glitch >= 0f)
        {
            glitch += dt;
            const float dur = .55f;
            float a = glitch < dur ? 1f - Mathf.SmoothStep(0f, 1f, glitch / dur) : 0f;
            for (int i = 0; i < GlitchSlices; i++)
            {
                var im = glitchImgs[i];
                float jump = (Random.value - .5f) * .18f * a;
                im.uvRect = new Rect(jump, (float)i / GlitchSlices, 1, 1f / GlitchSlices);
                float tint = Random.value;
                im.color = new Color(tint < .33f ? 1f : .7f, tint > .66f ? 1f : .75f, tint > .33f && tint < .66f ? 1f : .8f, Random.value < .8f ? a : 0f);
            }
            if (glitch >= dur) { glitch = -1f; foreach (var im in glitchImgs) im.color = new Color(1, 1, 1, 0); }
        }
    }

    void ResetTransitions()
    {
        whip = dissolve = ink = glitch = -1f; grainBurst = 0f;
        if (glitchImgs[0] != null) foreach (var im in glitchImgs) im.color = new Color(1, 1, 1, 0);
        if (prevImg != null) prevImg.color = new Color(1, 1, 1, 0);
        if (streakImg != null) streakImg.color = new Color(1, 1, 1, 0);
        if (inkImg != null) inkImg.color = new Color(1, 1, 1, 0);
    }

    float WhipYaw()
    {
        if (whip < 0f) return 0f;
        return 40f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(whip / .3f)));
    }

    void TickOverlays(float dt)
    {
        TickMyth(dt);
        if (whip >= 0f)
        {
            whip += dt;
            streakImg.color = new Color(1, 1, 1, .55f * (1f - Mathf.Clamp01(whip / .3f)));
            streakImg.uvRect = new Rect(Random.value, 0, 1, 1);
            if (whip > .3f) { whip = -1f; streakImg.color = new Color(1, 1, 1, 0); }
        }
        if (dissolve >= 0f)
        {
            dissolve += dt;
            float a = 1f - Mathf.SmoothStep(0f, 1f, dissolve / dissolveDur);
            prevImg.color = new Color(1, 1, 1, a);
            if (dissolve >= dissolveDur) { dissolve = -1f; prevImg.color = new Color(1, 1, 1, 0); }
        }
        if (ink >= 0f)
        {
            ink += dt;
            const float grow = .38f, hold = .08f, fade = .35f;
            float s = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(ink / grow));
            inkImg.rectTransform.localScale = Vector3.one * Mathf.Lerp(.05f, 3.2f, s);
            float a = ink < grow + hold ? 1f : 1f - Mathf.Clamp01((ink - grow - hold) / fade);
            inkImg.color = new Color(1, 1, 1, a);
            if (!inkApplied && ink >= grow) { inkApplied = true; if (pendingHistoric != historic) ApplyLook(pendingHistoric); }
            if (ink >= grow + hold + fade) { ink = -1f; inkImg.color = new Color(1, 1, 1, 0); }
        }
        grainBurst = Mathf.MoveTowards(grainBurst, 0f, dt * .8f);
        bool grain = def.filmGrain && (historic || grainBurst > 0f);
        if (grainImg != null)
        {
            grainImg.color = new Color(1, 1, 1, grain ? .09f + .12f * grainBurst : 0f);
            grainImg.uvRect = new Rect(Random.value, Random.value, 3f, 5f);
        }
        if (scratchImg != null)
        {
            scratchImg.color = new Color(1, 1, 1, grain ? .18f + .2f * grainBurst : 0f);
            if (Random.value < .2f) scratchImg.uvRect = new Rect(Random.value, 0, 1, 1);
        }
    }

    void BuildOverlays(RectTransform croot)
    {
        if (rt != null)
        {
            prevRt = new RenderTexture(rt.width, rt.height, 0) { name = "HeritageReelPrev" };
            prevImg = OverlayImg(croot, "Dissolve", prevRt);
        }
        // horizontal streaks for the whip pan
        var streak = new Texture2D(4, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat };
        for (int y = 0; y < 64; y++) { float v = Random.value; for (int x = 0; x < 4; x++) streak.SetPixel(x, y, new Color(1, 1, 1, v * v)); }
        streak.Apply(); v2Textures.Add(streak);
        streakImg = OverlayImg(croot, "WhipStreak", streak);
        // film grain and scratches
        const int g = 128;
        var grainTex = new Texture2D(g, g, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
        for (int y = 0; y < g; y++) for (int x = 0; x < g; x++) { float v = Random.value; grainTex.SetPixel(x, y, new Color(v, v * .95f, v * .85f, Mathf.Abs(v - .5f) * 2f)); }
        grainTex.Apply(); v2Textures.Add(grainTex);
        grainImg = OverlayImg(croot, "FilmGrain", grainTex);
        var scratch = new Texture2D(256, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat };
        for (int x = 0; x < 256; x++) { bool line = x == 37 || x == 38 || x == 141 || x == 203; for (int y = 0; y < 4; y++) scratch.SetPixel(x, y, line ? new Color(1, .96f, .88f, 1) : new Color(0, 0, 0, 0)); }
        scratch.Apply(); v2Textures.Add(scratch);
        scratchImg = OverlayImg(croot, "Scratches", scratch);
        // ink blot (dark navy with a ragged edge) for document beats
        const int n = 128;
        var blot = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var bumps = new float[16]; for (int i = 0; i < bumps.Length; i++) bumps[i] = Random.Range(.82f, 1f);
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            float dx = (x + .5f) / n * 2f - 1f, dy = (y + .5f) / n * 2f - 1f;
            float ang = (Mathf.Atan2(dy, dx) / (2f * Mathf.PI) + .5f) * bumps.Length;
            int i0 = Mathf.FloorToInt(ang) % bumps.Length, i1 = (i0 + 1) % bumps.Length;
            float edge = Mathf.Lerp(bumps[i0], bumps[i1], ang - Mathf.Floor(ang)) * .5f;
            float r = Mathf.Sqrt(dx * dx + dy * dy) * .5f;
            blot.SetPixel(x, y, new Color(.07f, .09f, .16f, Mathf.Clamp01((edge - r) * 40f)));
        }
        blot.Apply(); v2Textures.Add(blot);
        var ig = new GameObject("InkWipe", typeof(RectTransform), typeof(RawImage));
        ig.transform.SetParent(croot, false);
        var irt = (RectTransform)ig.transform;
        irt.anchorMin = irt.anchorMax = new Vector2(.5f, .5f);
        float side = Mathf.Max(Screen.width, Screen.height);
        irt.sizeDelta = new Vector2(side, side);
        inkImg = ig.GetComponent<RawImage>(); inkImg.texture = blot; inkImg.raycastTarget = false; inkImg.color = new Color(1, 1, 1, 0);
        BuildMythOverlays(croot);
    }

    static RawImage OverlayImg(RectTransform parent, string name, Texture tex)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
        go.transform.SetParent(parent, false);
        MalolosUI.Stretch((RectTransform)go.transform);
        var im = go.GetComponent<RawImage>(); im.texture = tex; im.raycastTarget = false; im.color = new Color(1, 1, 1, 0);
        return im;
    }

    // ------------------------------------------------------------------ ambient life

    sealed class AmbientRuntime
    {
        public HeritageReelDefinition.Ambient spec;
        public GameObject root;
        public Transform[] parts;
        public Vector3[] basePos, vel;
        public float[] phase;
        public Mesh clothMesh; public Vector3[] clothBase;
        public Figure[] extras;
        public int flameCount;
        // v3 cooking (HeritageReelPlayerCooking.cs)
        public Material mat; public Mesh dyn; public Vector3[] full; public int rings, ringVerts; public float lastU = -1f;
        public Vector3[] land; public Quaternion[] spin;
        public Transform[] dancers; public Vector3[] danceRestPos, dancePivot; public Quaternion[] danceRestRot; public float danceHeight;
    }

    readonly List<Figure> extras = new List<Figure>();

    Mesh TriMesh(Vector3 a, Vector3 b, Vector3 c)
    {
        var m = new Mesh { name = "ReelTri" };
        m.vertices = new[] { a, b, c, a, c, b };
        m.triangles = new[] { 0, 1, 2, 3, 4, 5 };
        m.RecalculateNormals(); meshes.Add(m);
        return m;
    }

    GameObject MeshObj(Transform parent, string name, Mesh mesh, Material mat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    void BuildAmbient(Shader shader)
    {
        if (def.ambient == null) return;
        Color[] bunting = { new Color(.92f, .25f, .25f), new Color(.98f, .8f, .2f), new Color(.2f, .45f, .9f), new Color(.3f, .75f, .35f), new Color(.97f, .95f, .9f) };
        foreach (var spec in def.ambient)
        {
            if (spec == null) continue;
            var ar = new AmbientRuntime { spec = spec, root = new GameObject("Ambient_" + spec.kind) };
            ar.root.transform.SetParent(stage, false);
            var parts = new List<Transform>();
            if (IsCooking(spec.kind)) BuildCooking(ar, shader, parts);
            else switch (spec.kind)
            {
                case HeritageReelDefinition.Ambient.Kind.Banderitas:
                {
                    int n = Mathf.Max(2, spec.count);
                    var mats = new Material[bunting.Length];
                    for (int i = 0; i < mats.Length; i++) mats[i] = MakeMat(shader, bunting[i], .2f);
                    var tri = TriMesh(new Vector3(-.16f, 0, 0), new Vector3(.16f, 0, 0), new Vector3(0, -.36f, 0));
                    var cord = MakeMat(shader, new Color(.9f, .88f, .8f));
                    for (int i = 0; i <= n; i++)
                    {
                        float u = (float)i / n;
                        var p = Vector3.Lerp(spec.pos, spec.to, u) + Vector3.down * Mathf.Sin(u * Mathf.PI) * .6f;
                        var go = MeshObj(ar.root.transform, "Flag" + i, tri, mats[i % mats.Length]);
                        go.transform.localPosition = p;
                        go.transform.localRotation = Quaternion.LookRotation(Vector3.Cross(spec.to - spec.pos, Vector3.up).normalized, Vector3.up);
                        parts.Add(go.transform);
                        if (i < n)
                        {
                            float u2 = (float)(i + 1) / n;
                            var p2 = Vector3.Lerp(spec.pos, spec.to, u2) + Vector3.down * Mathf.Sin(u2 * Mathf.PI) * .6f;
                            var c = Prim(PrimitiveType.Cube, ar.root.transform, (p + p2) * .5f, new Vector3(.02f, .02f, (p2 - p).magnitude), cord);
                            c.transform.localRotation = Quaternion.LookRotation(p2 - p);
                        }
                    }
                    break;
                }
                case HeritageReelDefinition.Ambient.Kind.Flag:
                {
                    float h = Mathf.Max(2f, spec.size);
                    Prim(PrimitiveType.Cylinder, ar.root.transform, spec.pos + Vector3.up * h * .5f, new Vector3(.08f, h * .5f, .08f), MakeMat(shader, new Color(.9f, .9f, .88f), .4f));
                    // 1898 Philippine flag: blue over red, white triangle with a gold sun (one waving cloth, coloured by submeshes)
                    const int cols = 10, rows = 6; const float w = 1.8f, fh = .9f;
                    var verts = new Vector3[(cols + 1) * (rows + 1)];
                    for (int y = 0; y <= rows; y++) for (int x = 0; x <= cols; x++) verts[y * (cols + 1) + x] = new Vector3(x * w / cols, -y * fh / rows, 0);
                    var blue = new List<int>(); var red = new List<int>(); var white = new List<int>();
                    for (int y = 0; y < rows; y++) for (int x = 0; x < cols; x++)
                    {
                        int i0 = y * (cols + 1) + x, i1 = i0 + 1, i2 = i0 + cols + 1, i3 = i2 + 1;
                        float cx = (x + .5f) / cols, cy = (y + .5f) / rows;
                        var list = cx < .45f * (1f - Mathf.Abs(cy - .5f) * 2f) ? white : (cy < .5f ? blue : red);
                        list.AddRange(new[] { i0, i1, i2, i1, i3, i2, i0, i2, i1, i1, i2, i3 });
                    }
                    var cloth = new Mesh { name = "ReelFlag", vertices = verts, subMeshCount = 3 };
                    cloth.SetTriangles(blue, 0); cloth.SetTriangles(red, 1); cloth.SetTriangles(white, 2);
                    cloth.RecalculateNormals(); meshes.Add(cloth);
                    var fg = new GameObject("Cloth");
                    fg.transform.SetParent(ar.root.transform, false);
                    fg.transform.localPosition = spec.pos + Vector3.up * (h - .05f);
                    fg.AddComponent<MeshFilter>().sharedMesh = cloth;
                    fg.AddComponent<MeshRenderer>().sharedMaterials = new[] { MakeMat(shader, new Color(.05f, .2f, .6f)), MakeMat(shader, new Color(.8f, .1f, .15f)), MakeMat(shader, new Color(.97f, .97f, .95f)) };
                    var sun = Prim(PrimitiveType.Sphere, fg.transform, new Vector3(.3f, -fh * .5f, -.02f), new Vector3(.16f, .16f, .03f), MakeMat(shader, new Color(1f, .82f, .2f)));
                    parts.Add(sun.transform);
                    ar.clothMesh = cloth; ar.clothBase = verts;
                    break;
                }
                case HeritageReelDefinition.Ambient.Kind.Birds:
                {
                    var dark = MakeMat(shader, new Color(.15f, .15f, .18f));
                    for (int i = 0; i < Mathf.Max(1, spec.count); i++)
                    {
                        var b = new GameObject("Bird" + i).transform; b.SetParent(ar.root.transform, false);
                        var wl = Prim(PrimitiveType.Cube, b, new Vector3(-.18f, 0, 0), new Vector3(.36f, .02f, .12f), dark);
                        var wr = Prim(PrimitiveType.Cube, b, new Vector3(.18f, 0, 0), new Vector3(.36f, .02f, .12f), dark);
                        Prim(PrimitiveType.Sphere, b, Vector3.zero, new Vector3(.1f, .08f, .22f), dark);
                        wl.name = "WingL"; wr.name = "WingR";
                        parts.Add(b);
                    }
                    break;
                }
                case HeritageReelDefinition.Ambient.Kind.Dust:
                {
                    var mote = MakeMat(shader, new Color(1f, .95f, .8f), .9f);
                    if (mote.HasProperty("_EmissionColor")) { mote.EnableKeyword("_EMISSION"); mote.SetColor("_EmissionColor", new Color(.6f, .55f, .4f)); }
                    for (int i = 0; i < Mathf.Max(1, spec.count); i++)
                        parts.Add(Prim(PrimitiveType.Sphere, ar.root.transform, Vector3.zero, Vector3.one * Random.Range(.03f, .06f), mote).transform);
                    break;
                }
                case HeritageReelDefinition.Ambient.Kind.Crowd:
                {
                    var res = string.IsNullOrEmpty(spec.resource) ? new string[0] : spec.resource.Split(',');
                    ar.extras = new Figure[Mathf.Max(1, spec.count)];
                    Color[] coats = { new Color(.85f, .82f, .72f), new Color(.45f, .38f, .3f), new Color(.75f, .7f, .6f), new Color(.3f, .32f, .4f), new Color(.92f, .9f, .85f) };
                    for (int i = 0; i < Mathf.Max(1, spec.count); i++)
                    {
                        var person = new GameObject("Extra" + i).transform; person.SetParent(ar.root.transform, false);
                        var prefab = res.Length > 0 ? Resources.Load<GameObject>(res[i % res.Length].Trim()) : null;
                        if (prefab != null)
                        {
                            var fig = new Figure { root = person, actor = new HeritageReelDefinition.Actor { label = person.name, modelResource = res[i % res.Length].Trim() }, start = Vector3.zero, phase = Random.value * 6f };
                            BuildModelActor(fig, fig.actor, shader);
                            ar.extras[i] = fig; extras.Add(fig);
                        }
                        else
                        {
                            var c = coats[i % coats.Length];
                            Prim(PrimitiveType.Capsule, person, new Vector3(0, .45f, 0), new Vector3(.34f, .45f, .34f), MakeMat(shader, c * .55f));
                            Prim(PrimitiveType.Capsule, person, new Vector3(0, 1.12f, 0), new Vector3(.5f, .42f, .44f), MakeMat(shader, c));
                            Prim(PrimitiveType.Sphere, person, new Vector3(0, 1.6f, 0), new Vector3(.34f, .36f, .34f), MakeMat(shader, new Color(.76f, .55f, .38f)));
                        }
                        parts.Add(person);
                    }
                    break;
                }
                case HeritageReelDefinition.Ambient.Kind.PassingProp:
                {
                    var prefab = string.IsNullOrEmpty(spec.resource) ? null : Resources.Load<GameObject>(spec.resource);
                    if (prefab == null) break;
                    var holder = new GameObject("Mover").transform; holder.SetParent(ar.root.transform, false);
                    var inst = Instantiate(prefab, holder);
                    Prepare(inst);
                    if (spec.size > 0f) FitAndPlace(inst.transform, spec.size, Vector3.zero);
                    parts.Add(holder);
                    break;
                }
                case HeritageReelDefinition.Ambient.Kind.Fire:
                {
                    // flames (emissive, flickering) over an area, rising smoke, one orange light
                    var hot = MakeMat(shader, new Color(1f, .55f, .12f));
                    var core = MakeMat(shader, new Color(1f, .85f, .3f));
                    foreach (var m in new[] { hot, core })
                        if (m.HasProperty("_EmissionColor")) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", m == hot ? new Color(2.2f, .9f, .15f) : new Color(2.6f, 1.8f, .5f)); }
                    var smoke = MakeMat(shader, new Color(.22f, .2f, .2f), 0f);
                    int flames = Mathf.Max(1, spec.count);
                    for (int i = 0; i < flames; i++)
                    {
                        var o = Random.insideUnitCircle * spec.size;
                        var f = Prim(PrimitiveType.Sphere, ar.root.transform, spec.pos + new Vector3(o.x, 0, o.y * .35f), new Vector3(.5f, 1f, .5f), i % 3 == 0 ? core : hot);
                        parts.Add(f.transform);
                    }
                    for (int i = 0; i < flames / 2 + 1; i++)
                    {
                        var o = Random.insideUnitCircle * spec.size;
                        parts.Add(Prim(PrimitiveType.Sphere, ar.root.transform, spec.pos + new Vector3(o.x, 1f, o.y * .35f), Vector3.one, smoke).transform);
                    }
                    var lgo = new GameObject("FireLight"); lgo.transform.SetParent(ar.root.transform, false);
                    lgo.transform.localPosition = spec.pos + new Vector3(0, 1.5f, 1.5f);
                    var l = lgo.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, .5f, .15f); l.range = spec.size * 4f + 4f; l.intensity = 3f; l.shadows = LightShadows.None;
                    parts.Add(lgo.transform);
                    ar.flameCount = flames;
                    break;
                }
                case HeritageReelDefinition.Ambient.Kind.Candle:
                {
                    var flame = MakeMat(shader, new Color(1f, .8f, .35f));
                    if (flame.HasProperty("_EmissionColor")) { flame.EnableKeyword("_EMISSION"); flame.SetColor("_EmissionColor", new Color(2f, 1.3f, .5f)); }
                    Prim(PrimitiveType.Cylinder, ar.root.transform, spec.pos - Vector3.up * .1f, new Vector3(.05f, .1f, .05f), MakeMat(shader, new Color(.95f, .92f, .85f)));
                    var fl = Prim(PrimitiveType.Sphere, ar.root.transform, spec.pos + Vector3.up * .04f, new Vector3(.04f, .07f, .04f), flame);
                    var lgo = new GameObject("CandleLight"); lgo.transform.SetParent(ar.root.transform, false);
                    lgo.transform.localPosition = spec.pos + Vector3.up * .2f;
                    var l = lgo.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, .7f, .35f); l.range = Mathf.Max(2f, spec.size); l.intensity = 1.6f; l.shadows = LightShadows.None;
                    parts.Add(fl.transform); parts.Add(lgo.transform);
                    break;
                }
            }
            ar.parts = parts.ToArray();
            ar.basePos = new Vector3[ar.parts.Length]; ar.vel = new Vector3[ar.parts.Length]; ar.phase = new float[ar.parts.Length];
            for (int i = 0; i < ar.parts.Length; i++)
            {
                ar.phase[i] = Random.value * 10f;
                ar.basePos[i] = ar.parts[i].localPosition;
                if (spec.kind == HeritageReelDefinition.Ambient.Kind.Dust || spec.kind == HeritageReelDefinition.Ambient.Kind.Crowd || spec.kind == HeritageReelDefinition.Ambient.Kind.Birds)
                {
                    var o = Random.insideUnitCircle * spec.size;
                    ar.basePos[i] = spec.pos + new Vector3(o.x, spec.kind == HeritageReelDefinition.Ambient.Kind.Dust ? Random.Range(.5f, 4f) : 0f, o.y);
                    ar.vel[i] = new Vector3(Random.Range(-1f, 1f), 0, Random.Range(-1f, 1f)).normalized;
                }
            }
            shotVisibility.Add(new KeyValuePair<GameObject, string>(ar.root, spec.shots));
            ambients.Add(ar);
        }
    }

    void TickAmbient(float time)
    {
        float now = time;
        foreach (var ar in ambients)
        {
            if (!ar.root.activeSelf) continue;
            var s = ar.spec;
            if (IsCooking(s.kind)) { TickCooking(ar, time); continue; }
            switch (s.kind)
            {
                case HeritageReelDefinition.Ambient.Kind.Banderitas:
                    for (int i = 0; i < ar.parts.Length; i++)
                        ar.parts[i].localRotation = Quaternion.LookRotation(Vector3.Cross(s.to - s.pos, Vector3.up).normalized, Vector3.up)
                            * Quaternion.Euler(18f * Mathf.Sin(now * 5f + ar.phase[i]) + 10f, 0, 4f * Mathf.Sin(now * 3.1f + ar.phase[i]));
                    break;
                case HeritageReelDefinition.Ambient.Kind.Flag:
                    if (ar.clothMesh != null)
                    {
                        var v = new Vector3[ar.clothBase.Length];
                        for (int i = 0; i < v.Length; i++)
                        {
                            var b = ar.clothBase[i]; float k = b.x / 1.8f;
                            v[i] = b + new Vector3(0, -.05f * k, Mathf.Sin(now * 4.5f - b.x * 3.2f) * .16f * k);
                        }
                        ar.clothMesh.vertices = v; ar.clothMesh.RecalculateNormals();
                    }
                    break;
                case HeritageReelDefinition.Ambient.Kind.Birds:
                    for (int i = 0; i < ar.parts.Length; i++)
                    {
                        float a = now * .35f + ar.phase[i];
                        float r = s.size * (.6f + .4f * Mathf.Sin(ar.phase[i]));
                        var c = s.pos + new Vector3(Mathf.Cos(a) * r, 14f + 2f * Mathf.Sin(a * 1.7f + i), Mathf.Sin(a) * r * .6f);
                        var p = ar.parts[i]; p.localPosition = c;
                        p.localRotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a) * .6f));
                        float flap = 30f * Mathf.Sin(now * 14f + ar.phase[i]);
                        p.GetChild(0).localRotation = Quaternion.Euler(0, 0, flap); p.GetChild(1).localRotation = Quaternion.Euler(0, 0, -flap);
                    }
                    break;
                case HeritageReelDefinition.Ambient.Kind.Dust:
                    for (int i = 0; i < ar.parts.Length; i++)
                        ar.parts[i].localPosition = ar.basePos[i] + new Vector3(Mathf.Sin(now * .3f + ar.phase[i]) * .6f, Mathf.Sin(now * .2f + ar.phase[i] * 2f) * .4f, Mathf.Cos(now * .25f + ar.phase[i]) * .6f);
                    break;
                case HeritageReelDefinition.Ambient.Kind.Crowd:
                    for (int i = 0; i < ar.parts.Length; i++)
                    {
                        float x = time * .9f + ar.phase[i];
                        var p = ar.basePos[i] + ar.vel[i] * (Mathf.PingPong(x, 4f) - 2f);   // stroll back and forth
                        bool capsule = ar.extras == null || ar.extras[i] == null || ar.extras[i].rig == null;
                        if (capsule) p.y += Mathf.Abs(Mathf.Sin(x * 5f)) * .04f;
                        ar.parts[i].localPosition = p;
                        ar.parts[i].localRotation = Quaternion.LookRotation(ar.vel[i] * (Mathf.Repeat(x, 8f) < 4f ? 1f : -1f));
                        if (!capsule)
                        {
                            ar.extras[i].walking = true; ar.extras[i].walkDist = x * ar.vel[i].magnitude;
                            if (ar.extras[i].rig.graph.IsValid()) MixClips(ar.extras[i].rig, true, time, ar.extras[i].walkDist);
                        }
                    }
                    break;
                case HeritageReelDefinition.Ambient.Kind.PassingProp:
                    if (ar.parts.Length > 0)
                    {
                        // a prop limited to some shots starts its trip when the first of those shots starts
                        float t0 = 0f;
                        if (!string.IsNullOrEmpty(s.shots))
                            for (int k = 0; k < def.shots.Length; k++) if (HeritageReelDefinition.InShots(s.shots, k + 1)) { t0 = shotStarts[k]; break; }
                        float u = string.IsNullOrEmpty(s.shots) ? Mathf.Repeat(time / Mathf.Max(.5f, s.travelTime), 1f)
                                                                : Mathf.Clamp01((time - t0) / Mathf.Max(.5f, s.travelTime));
                        ar.parts[0].localPosition = Vector3.Lerp(s.pos, s.to, u);
                        var dir = s.to - s.pos; dir.y = 0f;
                        if (dir.sqrMagnitude > .001f) ar.parts[0].localRotation = Quaternion.LookRotation(dir);
                    }
                    break;
                case HeritageReelDefinition.Ambient.Kind.Fire:
                {
                    int n = ar.flameCount;
                    float k = Mathf.Clamp(s.size / 2f, .35f, 2.5f);   // big fires get big flames
                    for (int i = 0; i < ar.parts.Length - 1; i++)
                    {
                        var p = ar.parts[i]; float ph = ar.phase[i];
                        if (i < n)
                        {
                            float h = (1.1f + .45f * Mathf.Sin(now * 9f + ph) * Mathf.Sin(now * 5.3f + ph * 2f)) * k;
                            p.localScale = new Vector3(.45f * k, h, .45f * k) * (.8f + .2f * Mathf.Sin(ph));
                            p.localPosition = ar.basePos[i] + new Vector3(.08f * Mathf.Sin(now * 7f + ph), h * .5f, 0);
                        }
                        else
                        {
                            float u = Mathf.Repeat(now * .35f + ph * .1f, 1f);   // rise, swell and drift
                            p.localPosition = ar.basePos[i] + new Vector3(u * 1.5f, u * 7f, u * .6f) * k;
                            p.localScale = Vector3.one * Mathf.Lerp(.6f, 2.6f, u) * k * (u > .9f ? (1f - u) * 10f : 1f);
                        }
                    }
                    var fl = ar.parts[ar.parts.Length - 1].GetComponent<Light>();
                    if (fl != null) fl.intensity = 3f * (.8f + .2f * Mathf.Sin(now * 11f) * Mathf.Sin(now * 4.7f));
                    break;
                }
                case HeritageReelDefinition.Ambient.Kind.Candle:
                    if (ar.parts.Length > 1)
                    {
                        float fl = .85f + .15f * Mathf.Sin(now * 13f + ar.phase[0]) * Mathf.Sin(now * 7.3f);
                        ar.parts[0].localScale = new Vector3(.04f, .07f * fl, .04f);
                        ar.parts[1].GetComponent<Light>().intensity = 1.6f * fl;
                    }
                    break;
            }
        }
    }

    void DestroyV2()
    {
        foreach (var f in figures) if (f.rig != null && f.rig.graph.IsValid()) f.rig.graph.Destroy();
        foreach (var f in extras) if (f.rig != null && f.rig.graph.IsValid()) f.rig.graph.Destroy();
        foreach (var m in meshes) if (m != null) Destroy(m);
        foreach (var tx in v2Textures) if (tx != null) Destroy(tx);
        if (prevRt != null) { prevRt.Release(); Destroy(prevRt); }
    }
}






