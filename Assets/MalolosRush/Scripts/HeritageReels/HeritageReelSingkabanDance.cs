using System.Collections.Generic;
using UnityEngine;

// Reel-only staging of the same visual pieces and dance motions used by SingkabanParade.
public sealed class HeritageReelSingkabanDance
{
    const string Folder = "ReelModels/singkaban_dancers/";
    sealed class Dancer { public Transform root, left, right, arch; public Vector3 pos; public float phase; public bool ribbon; }
    readonly List<Dancer> dancers = new List<Dancer>();
    readonly List<Material> festivalMaterials = new List<Material>();
    readonly List<Transform> confetti = new List<Transform>();
    sealed class RiggedDancer { public GameObject model; public AnimationClip clip; public float phase; public Vector3 position; public Transform head, holder; public Quaternion neutralHead; }
    readonly List<RiggedDancer> rigged = new List<RiggedDancer>();
    // 9 Nov (DON): the spectators at the sides hop a little along with the beat (just up and down, no turning)
    readonly List<Transform> spectators = new List<Transform>();
    readonly List<Vector3> spectatorRest = new List<Vector3>();
    public HeritageReelSingkabanDance(Transform stage, GameObject set)
    {
        foreach (var t in set.GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith("Spectator") && t.GetComponent<Renderer>() != null) { spectators.Add(t); spectatorRest.Add(t.localPosition); }
        string[] required = { "Parade_DancerF", "Parade_DancerF_Yellow", "Parade_DancerM", "Parade_ArmUp", "Parade_ArmRibbon", "Parade_FlowerArch" };
        foreach (string name in required) if (Resources.Load<GameObject>(Folder + name) == null) { Debug.LogError("Singkaban reel missing visual: " + Folder + name); return; }
        foreach (var t in set.GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith("HERO_") || t.name.StartsWith("PARADE_Arch_") || t.name.StartsWith("Parade_Female_") || t.name.StartsWith("Parade_Male_")) t.gameObject.SetActive(false);
        Add(stage, "Parade_DancerF", new Vector3(-1.1f, 0, -2.5f), false, 0);
        Add(stage, "Parade_DancerM", new Vector3(1.1f, 0, -2.5f), false, 1.3f);
        Add(stage, "Parade_DancerF_Yellow", new Vector3(2.2f, 0, -5.2f), true, 4.7f);
        Add(stage, "Parade_DancerM", new Vector3(-2.2f, 0, -5.2f), true, 7.2f);
        Add(stage, "Parade_DancerF", new Vector3(-3.4f, 0, -7.8f), true, 2.1f);
        Add(stage, "Parade_DancerM", new Vector3(-1.15f, 0, -7.8f), true, 5.3f);
        Add(stage, "Parade_DancerF_Yellow", new Vector3(1.15f, 0, -7.8f), true, 1.1f);
        Add(stage, "Parade_DancerM", new Vector3(3.4f, 0, -7.8f), true, 3.8f);
        Add(stage, "Parade_DancerM", new Vector3(-2.5f, 0, -10.4f), true, 6.1f);
        Add(stage, "Parade_DancerF_Yellow", new Vector3(0, 0, -10.4f), true, 2.9f);
        Add(stage, "Parade_DancerF", new Vector3(2.5f, 0, -10.4f), true, 4.1f);
        Add(stage, "Parade_DancerM", new Vector3(-3.4f, 0, -13f), true, 1.4f);
        Add(stage, "Parade_DancerF", new Vector3(-1.1f, 0, -13f), true, 5.6f);
        Add(stage, "Parade_DancerM", new Vector3(1.1f, 0, -13f), true, 3.2f);
        Add(stage, "Parade_DancerF_Yellow", new Vector3(3.4f, 0, -13f), true, 6.8f);
        Add(stage, "Parade_DancerF", new Vector3(-2.4f, 0, -15.5f), true, 3.6f);
        Add(stage, "Parade_DancerM", new Vector3(0, 0, -15.5f), true, 1.8f);
        Add(stage, "Parade_DancerF_Yellow", new Vector3(2.4f, 0, -15.5f), true, 5f);
        BuildFestival(stage);
        Tick(0);
    }
    void BuildFestival(Transform stage)
    {
        var colors = new[] { new Color(1f,.16f,.26f), new Color(1f,.78f,.08f), new Color(.12f,.75f,.85f), new Color(1f,.38f,.7f) };
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        foreach (var color in colors) { var m = new Material(shader); m.color = color; festivalMaterials.Add(m); }
        var decorations = new GameObject("Festival ribbons and confetti").transform; decorations.SetParent(stage, false);
        for (int row = 0; row < 4; row++) for (int side = -1; side <= 1; side += 2)
        {
            var ribbon = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.Destroy(ribbon.GetComponent<Collider>()); ribbon.name = "Pole ribbon"; ribbon.transform.SetParent(decorations, false);
            ribbon.transform.localPosition = new Vector3(side * 5.05f, 2.3f, -2f - row * 4f); ribbon.transform.localScale = new Vector3(.17f,.85f,.04f); ribbon.transform.localRotation = Quaternion.Euler(0, 0, side * 15f); ribbon.GetComponent<Renderer>().sharedMaterial = festivalMaterials[(row + (side + 1) / 2) % colors.Length];
        }
        for (int i = 0; i < 64; i++)
        {
            var piece = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.Destroy(piece.GetComponent<Collider>()); piece.name = "Confetti"; piece.transform.SetParent(decorations, false); piece.transform.localScale = new Vector3(.11f,.15f,.012f); piece.GetComponent<Renderer>().sharedMaterial = festivalMaterials[i % colors.Length]; confetti.Add(piece.transform);
        }
    }
    public void Dispose() { foreach (var m in festivalMaterials) if (m != null) Object.Destroy(m); festivalMaterials.Clear(); }
    static Transform Spawn(string name, Transform parent) { return Object.Instantiate(Resources.Load<GameObject>(Folder + name), parent, false).transform; }
    static Transform Shoulder(Transform root, int side, string arm)
    {
        var pivot = new GameObject(side < 0 ? "ShoulderL" : "ShoulderR").transform;
        pivot.SetParent(root, false); pivot.localPosition = new Vector3(side * .18f, 1.38f, 0);
        if (side > 0) pivot.localScale = new Vector3(-1, 1, 1);
        return Spawn(arm, pivot);
    }
    void Add(Transform stage, string body, Vector3 pos, bool ribbon, float phase)
    {
        var d = new Dancer { root = new GameObject("Reel dancer " + body).transform, pos = pos, phase = phase, ribbon = ribbon };
        d.root.SetParent(stage, false); Spawn(body, d.root);
        string arm = ribbon ? "Parade_ArmRibbon" : "Parade_ArmUp";
        d.left = Shoulder(d.root, -1, arm); d.right = Shoulder(d.root, 1, arm);
        if (!ribbon) { d.arch = Spawn("Parade_FlowerArch", d.root); d.arch.localPosition = new Vector3(0, 1.9f, 0); }
        dancers.Add(d);
    }
    bool AddRigged(Transform stage, Vector3 pos, float phase, string modelName)
    {
        const string resource = "ReelModels/singkaban_rigged/";
        var prefab = Resources.Load<GameObject>(resource + "Reel_Singkaban_" + modelName);
        AnimationClip clip = null;
        foreach (var candidate in Resources.LoadAll<AnimationClip>(resource + modelName))
            if (!candidate.name.StartsWith("__preview") && candidate.length > 0) { clip = candidate; break; }
        if (prefab == null || clip == null) return false;
        var holder = new GameObject("Supplied Singkaban dancer").transform;
        holder.SetParent(stage, false);
        holder.localPosition = pos;
        holder.localRotation = Quaternion.Euler(0, 180, 0);
        var model = Object.Instantiate(prefab, holder, false);
        Transform head = null;
        foreach (var bone in model.GetComponentsInChildren<Transform>(true))
            if (bone.name == "mixamorig:Head" || bone.name == "mixamorigHead") { head = bone; break; }
        rigged.Add(new RiggedDancer { model = model, clip = clip, phase = phase, position = model.transform.localPosition,
            head = head, holder = holder, neutralHead = head != null ? Quaternion.Euler(0, (Quaternion.Inverse(holder.rotation) * head.rotation).eulerAngles.y, 0) : Quaternion.identity });
        return true;
    }
    public void Tick(float time)
    {
        for (int i = 0; i < confetti.Count; i++)
        {
            float phase = i * .731f; float height = 1.2f + Mathf.Repeat(i * .79f - time * .38f, 3.8f);
            confetti[i].localPosition = new Vector3(-4.5f + (i * 1.73f % 9f) + .22f * Mathf.Sin(time + phase), height, -1.5f - (i * 2.31f % 13f));
            confetti[i].localRotation = Quaternion.Euler(15f * Mathf.Sin(time + phase), 0, time * 45f + phase * 57f);
        }
        foreach (var d in rigged)
        {
            d.clip.SampleAnimation(d.model, Mathf.Repeat(time + d.phase, d.clip.length));
            d.model.transform.localPosition = d.position;
            // Keep the oversized stylized face readable while the body performs
            // the supplied dance; its deep neck bends otherwise hide the face.
            if (d.head != null)
                d.head.rotation = d.holder.rotation * Quaternion.Euler(0, Mathf.Sin(time * 1.7f + d.phase) * 9f, Mathf.Sin(time * 2.4f + d.phase) * 3f) * d.neutralHead;
        }
        // 9 Nov (DON): the reel troupe looked slow-motion next to the game; it now moves exactly like the in-game
        // SingkabanParade.Place (same beat, 0.2 m jumps on the road, twirl every few seconds, same arm waves).
        float t = time * 2.4f * Mathf.PI;
        for (int i = 0; i < spectators.Count; i++)
            if (spectators[i] != null)
            {
                var up = spectators[i].parent != null ? spectators[i].parent.InverseTransformVector(Vector3.up) : Vector3.up;   // parents are scaled: hop in real metres
                spectators[i].localPosition = spectatorRest[i] + up * (Mathf.Abs(Mathf.Sin(t + i * 1.7f)) * .07f);
            }
        for (int i = 0; i < dancers.Count; i++)
        {
            var d = dancers[i];
            float beat = t + d.phase, wave = Mathf.Sin(beat * 2f);
            float hop = Mathf.Abs(Mathf.Sin(beat)) * .2f;
            d.root.localPosition = d.pos + Vector3.up * hop;
            float spinEvery = 2.6f + (i % 3) * .7f, cycle = Mathf.Repeat(time + d.phase, spinEvery), spinTime = .75f;
            float spin = cycle < spinTime ? 360f * Mathf.SmoothStep(0f, 1f, cycle / spinTime) : 0f;
            d.root.localRotation = Quaternion.Euler(0, Mathf.Sin(beat * .5f) * 14f + spin, Mathf.Sin(beat) * 5f);
            if (d.ribbon) { d.left.localRotation = Quaternion.Euler(0, 0, -(30 + 45 * wave)); d.right.localRotation = Quaternion.Euler(0, 0, -(30 - 45 * wave)); }
            else { d.left.localRotation = d.right.localRotation = Quaternion.Euler(0, 0, -(64 + 4 * wave)); d.arch.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(beat) * 9f); d.arch.localPosition = new Vector3(0, 1.9f + .04f * wave, 0); }
        }
    }
}
