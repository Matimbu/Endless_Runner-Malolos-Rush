using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Singkaban Festival power-up visual (legacy Ambulance slot), styled from DON's reference: Singkaban street
/// dancers flank the runner on both sides, hold flower-covered bamboo arches overhead, wave ribbons, cheer and
/// spin while they look at the runner, with festival confetti falling. Purely visual: no colliders. The traffic
/// clearing that keeps their lanes free lives in PowerUpManager.
/// Art: Art/PowerUps/SingkabanParade_v02 (prefabs face +Z, ground pivot; arm prefabs pivot at the shoulder, point -X).
/// </summary>
public class SingkabanParade : MonoBehaviour
{
    const string Folder = "SingkabanParade_v02/";
    const float ShoulderHeight = 1.38f, ShoulderSide = .18f, ArchHeight = 1.9f, PopTime = .35f;
    enum Move { Arch, Ribbon, Cheer, Pole }

    // side offset from the runner (x), distance ahead of the runner (z), body, what the dancer does
    static readonly (float x, float z, string body, Move move)[] Slots =
    {
        (2.3f, 1.5f, "Parade_DancerF", Move.Arch),
        (2.7f, 5f, "Parade_DancerM", Move.Arch),
        (3.0f, 8.5f, "Parade_DancerF_Yellow", Move.Ribbon),
        (3.5f, 12f, "Parade_DancerM", Move.Cheer),
        (4.4f, 16f, "Parade_SunPole", Move.Pole),
        (2.1f, -2.2f, "Parade_DancerM", Move.Cheer),      // 28 Oct: more dancers, one beside/behind the runner
        (3.9f, 14.5f, "Parade_DancerF", Move.Ribbon),     // and one more near the front
    };
    // 28 Oct: a welcome group AHEAD of the runner. x is signed (negative = left); they flank the runner's path, so every lane stays readable.
    static readonly (float x, float z, string body, Move move)[] FrontSlots =
    {
        (-1.3f, 10f, "Parade_DancerF_Yellow", Move.Cheer),
        (1.3f, 11.5f, "Parade_DancerM", Move.Cheer),
        (-1.8f, 15f, "Parade_DancerM", Move.Ribbon),
        (1.8f, 16.5f, "Parade_DancerF", Move.Ribbon),
    };
    /// <summary>How far ahead the troupe reaches. Traffic is cleared only up to here, i.e. right where the dancers are.</summary>
    public const float FrontReach = 18.5f;
    static readonly Color[] ConfettiColors =
    {
        new(.84f, .15f, .24f), new(.96f, .77f, .19f), new(.18f, .42f, .87f), new(.18f, .66f, .31f),
        new(.91f, .31f, .56f), new(.95f, .55f, .16f), Color.white,
    };

    class Dancer
    {
        public Transform root, armL, armR, arch;
        public Vector3 slot;     // x right, z ahead, relative to the runner
        public Move move;
        public float phase, spinEvery;
    }

    static SingkabanParade active;
    readonly List<Dancer> dancers = new();
    PlayerController player;
    ParticleSystem confetti;
    float remaining, age, endAge = -1, lateral;
    Quaternion frame;

    public static bool IsActive => active != null && active.gameObject.activeSelf && active.endAge < 0;

    /// <summary>Starts the parade, or restarts its timer if it is already dancing.</summary>
    public static void Begin(PlayerController runner, float duration)
    {
        if (runner == null || duration <= 0) return;
        if (active == null)
        {
            var go = new GameObject("SingkabanParade");
            SceneManager.MoveGameObjectToScene(go, runner.gameObject.scene);   // unloads with the gameplay scene
            active = go.AddComponent<SingkabanParade>();
            active.player = runner;
            active.Build();
            WorldBendRuntimeMaterials.Prepare(go);   // 10 Dec: the dancers follow the world bend
        }
        if (!active.gameObject.activeSelf)
        {
            active.player = runner; active.age = 0; active.endAge = -1;
            active.lateral = active.LaneOffset();
            active.frame = Quaternion.LookRotation(runner.ForwardDirection, Vector3.up);
            active.gameObject.SetActive(true);
        }
        active.remaining = duration;
        if (active.endAge >= 0) { active.endAge = -1; active.age = Mathf.Min(active.age, PopTime); }
        if (active.confetti != null) { active.confetti.Play(); active.confetti.Emit(80); }
    }

    /// <summary>Ends the parade: a short pop-out, or straight away (game over, menu, scene change).</summary>
    public static void Stop(bool immediate)
    {
        if (active == null) return;
        if (immediate)
        {
            if (active.confetti != null) active.confetti.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            active.remaining = 0; active.endAge = 0; active.age = 0;
            active.gameObject.SetActive(false);
        }
        else if (active.endAge < 0)
        {
            active.endAge = active.age;
            if (active.confetti != null) active.confetti.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    void OnDestroy() { if (active == this) active = null; }

    void Build()
    {
        lateral = LaneOffset();
        frame = Quaternion.LookRotation(player.ForwardDirection, Vector3.up);
        int k = 0;
        void AddDancer(float slotX, float slotZ, string body, Move move, string tag)
        {
            var d = new Dancer { slot = new Vector3(slotX, 0, slotZ), move = move, phase = k * 1.3f, spinEvery = 2.6f + (k % 3) * .7f };
            k++;
            d.root = new GameObject(body + tag).transform;
            d.root.SetParent(transform, false);
            Spawn(body, d.root);
            if (move != Move.Pole)
            {
                string arm = move == Move.Ribbon ? "Parade_ArmRibbon" : "Parade_ArmUp";
                d.armL = Spawn(arm, Shoulder(d.root, -1));
                d.armR = Spawn(arm, Shoulder(d.root, 1));
            }
            if (move == Move.Arch)
            {
                d.arch = Spawn("Parade_FlowerArch", d.root);
                d.arch.localPosition = new Vector3(0, ArchHeight, 0);
            }
            dancers.Add(d);
        }
        for (int side = -1; side <= 1; side += 2)
            foreach (var s in Slots)
            {
                string body = s.body;
                if (side > 0 && body == "Parade_DancerF") body = "Parade_DancerF_Yellow";        // mix the skirts
                else if (side > 0 && body == "Parade_DancerF_Yellow") body = "Parade_DancerF";
                AddDancer(side * s.x, s.z + (side > 0 ? 1.2f : 0), body, s.move, side < 0 ? "_L" : "_R");
            }
        foreach (var s in FrontSlots) AddDancer(s.x, s.z, s.body, s.move, s.x < 0 ? "_FL" : "_FR");
        BuildConfetti();
        Place(0);
    }

    void BuildConfetti()
    {
        var material = Resources.Load<Material>(Folder + "M_Confetti");
        var go = new GameObject("Confetti");
        go.transform.SetParent(transform, false);
        confetti = go.AddComponent<ParticleSystem>();
        confetti.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = confetti.main;
        main.duration = 1; main.loop = true; main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(.2f, 1.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(.1f, .18f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
        main.gravityModifier = .18f;
        main.maxParticles = 400;
        var gradient = new Gradient();
        var keys = new GradientColorKey[ConfettiColors.Length > 8 ? 8 : ConfettiColors.Length];
        for (int i = 0; i < keys.Length; i++) keys[i] = new GradientColorKey(ConfettiColors[i], i / (keys.Length - 1f));
        gradient.SetKeys(keys, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) });
        gradient.mode = GradientMode.Fixed;
        main.startColor = new ParticleSystem.MinMaxGradient(gradient) { mode = ParticleSystemGradientMode.RandomColor };
        var emission = confetti.emission; emission.rateOverTime = 45;
        var shape = confetti.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(9, .5f, 14);
        go.transform.localPosition = new Vector3(0, 0, 0);
        var spin = confetti.rotationOverLifetime; spin.enabled = true; spin.z = new ParticleSystem.MinMaxCurve(-6, 6);
        var noise = confetti.noise; noise.enabled = true; noise.strength = .6f; noise.frequency = .6f;
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        if (material != null) renderer.sharedMaterial = material;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
    }

    static Transform Shoulder(Transform root, int side)
    {
        var t = new GameObject(side < 0 ? "ShoulderL" : "ShoulderR").transform;
        t.SetParent(root, false);
        t.localPosition = new Vector3(side * ShoulderSide, ShoulderHeight, 0);
        if (side > 0) t.localScale = new Vector3(-1, 1, 1);   // the arm mesh points -X; mirror it for the right arm
        return t;
    }

    static Transform Spawn(string key, Transform parent)
    {
        var prefab = Resources.Load<GameObject>(Folder + key);
        var t = prefab != null ? Instantiate(prefab, parent, false).transform : new GameObject(key + "_Missing").transform;
        if (prefab == null) t.SetParent(parent, false);
        foreach (var c in t.GetComponentsInChildren<Collider>(true)) Destroy(c);
        return t;
    }

    void Update()
    {
        if (player == null || player.IsGameOver) { Stop(true); return; }
        age += Time.deltaTime;
        if (endAge < 0 && (remaining -= Time.deltaTime) <= 0) Stop(false);
        if (endAge >= 0 && age - endAge >= PopTime) { Stop(true); return; }
        Place(Time.deltaTime);
    }

    float LaneOffset() => (player.CurrentLaneIndex - 1) * player.LaneDistance;

    void Place(float dt)
    {
        // Follow the runner exactly along the road; ease only the sideways lane change so the troupe glides.
        float target = LaneOffset();
        lateral = dt <= 0 ? target : Mathf.Lerp(lateral, target, 1 - Mathf.Exp(-7f * dt));
        frame = dt <= 0 ? Quaternion.LookRotation(player.ForwardDirection, Vector3.up)
            : Quaternion.Slerp(frame, Quaternion.LookRotation(player.ForwardDirection, Vector3.up), 1 - Mathf.Exp(-5f * dt));
        Vector3 runner = player.transform.position;
        Vector3 centre = runner - player.RightDirection * target + frame * Vector3.right * lateral;
        if (confetti != null) confetti.transform.SetPositionAndRotation(centre + frame * new Vector3(0, 5.5f, 6), frame);

        float pop = endAge >= 0 ? 1 - (age - endAge) / PopTime : age / PopTime;
        float scale = Mathf.SmoothStep(0, 1, Mathf.Clamp01(pop));
        float t = Time.time * 2.4f * Mathf.PI;
        foreach (var d in dancers)
        {
            float beat = t + d.phase;
            float hop = Mathf.Abs(Mathf.Sin(beat)) * (d.move == Move.Pole ? .08f : .2f);
            Vector3 pos = centre + frame * d.slot;
            d.root.position = pos + Vector3.up * hop;
            // look back at the runner while dancing; now and then a full twirl
            Vector3 toRunner = runner - pos; toRunner.y = 0;
            var look = toRunner.sqrMagnitude > .01f ? Quaternion.LookRotation(toRunner, Vector3.up) : frame;
            float cycle = (Time.time + d.phase) % d.spinEvery, spinTime = .75f;
            float spin = d.move != Move.Pole && cycle < spinTime ? 360f * Mathf.SmoothStep(0, 1, cycle / spinTime) : 0;
            d.root.rotation = look * Quaternion.Euler(0, Mathf.Sin(beat * .5f) * 14 + spin, Mathf.Sin(beat) * 5);
            d.root.localScale = Vector3.one * scale;
            float wave = Mathf.Sin(beat * 2);
            switch (d.move)
            {
                case Move.Arch:   // both hands up holding the arch, which rocks with the step
                    d.armL.localRotation = d.armR.localRotation = Quaternion.Euler(0, 0, -(64 + 4 * wave));
                    d.arch.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(beat) * 9);
                    d.arch.localPosition = new Vector3(0, ArchHeight + .04f * wave, 0);
                    break;
                case Move.Ribbon:
                    d.armL.localRotation = Quaternion.Euler(0, 0, -(30 + 45 * wave));
                    d.armR.localRotation = Quaternion.Euler(0, 0, -(30 - 45 * wave));
                    break;
                case Move.Cheer:  // fists pumping in the air
                    float pump = Mathf.Abs(Mathf.Sin(beat * 1.5f));
                    d.armL.localRotation = Quaternion.Euler(0, 0, -(40 + 40 * pump));
                    d.armR.localRotation = Quaternion.Euler(0, 0, -(80 - 40 * pump));
                    break;
            }
        }
    }

    public static System.Collections.IEnumerator Prepare(PlayerController runner)
    {
        Begin(runner, 1);
        yield return null;
        Stop(true);
    }
}
