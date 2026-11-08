using TMPro;
using UnityEngine;

/// <summary>
/// Reel engine v3 (3 Nov 2026, docs/REELS_ENSAYMADA_STORYBOARD.md): cooking-reel pieces and TikTok-style trivia.
/// Ambient kinds PopIn, Knead, RollOut, Coil, Sprinkle and Drop are driven only by reel time, so Seek and Replay match.
/// Each starts when the first of its shots starts, plus its delay. Shots can show a trivia chip and a step counter.
/// </summary>
public sealed partial class HeritageReelPlayer
{
    // ------------------------------------------------------------------ trivia chip + step counter

    RectTransform chipCard;
    TMP_Text chipText, chipCiteText, stepText;
    Vector2 chipRest;

    void BuildChipUI(RectTransform design, float top)
    {
        chipCard = MalolosUI.Card(design, "TriviaChip", MalolosUI.Cream, out var face);
        MalolosUI.PlaceC(chipCard, 232, top + 400, 430, 190);
        chipRest = chipCard.anchoredPosition;
        var head = MalolosUI.Text(face, "DID YOU KNOW?", 22, MalolosUI.TitleFont, MalolosUI.Orange);
        MalolosUI.PlaceC(head.rectTransform, 215, 26, 390, 30);
        chipText = MalolosUI.Text(face, "", 25, MalolosUI.BodyFont, MalolosUI.Ink);
        MalolosUI.PlaceC(chipText.rectTransform, 215, 95, 395, 105);
        chipText.enableAutoSizing = true; chipText.fontSizeMin = 17; chipText.fontSizeMax = 25;
        chipText.textWrappingMode = TextWrappingModes.Normal;
        chipCiteText = MalolosUI.Text(face, "", 16, MalolosUI.BodyFont, new Color(.35f, .3f, .25f, 1f));
        MalolosUI.PlaceC(chipCiteText.rectTransform, 215, 166, 395, 24);
        chipCiteText.enableAutoSizing = true; chipCiteText.fontSizeMin = 11; chipCiteText.fontSizeMax = 16;
        chipCiteText.fontStyle = FontStyles.Italic;
        chipCard.gameObject.SetActive(false);

        stepText = Lbl(design, "", 640, top + 135, 220, 52, 34, true);
        stepText.color = new Color(1f, .86f, .35f);
    }

    void SetChip(HeritageReelDefinition.Shot shot)
    {
        if (chipCard == null) return;
        bool has = !string.IsNullOrEmpty(shot.chip);
        chipCard.gameObject.SetActive(has);
        if (has)
        {
            chipText.text = shot.chip;
            chipCiteText.text = string.IsNullOrEmpty(shot.chipCite) ? "" : "SOURCE: " + shot.chipCite;
        }
        stepText.text = shot.step ?? "";
    }

    /// <summary>The chip slides in from the left a beat into the shot and slides out at its end.</summary>
    void TickChip(HeritageReelDefinition.Shot shot, float shotTime)
    {
        if (chipCard == null || !chipCard.gameObject.activeSelf) return;
        float a = Mathf.Clamp01((shotTime - shot.chipAt) / .35f);
        float b = Mathf.Clamp01((shot.duration - shotTime) / .3f);
        float u = Mathf.Min(1f - Mathf.Pow(1f - a, 3f), b);
        chipCard.anchoredPosition = chipRest + new Vector2(-480f * (1f - u), 0f);
    }

    // ------------------------------------------------------------------ cooking ambients

    static bool IsCooking(HeritageReelDefinition.Ambient.Kind k) => k >= HeritageReelDefinition.Ambient.Kind.PopIn;

    /// <summary>Reel time when an ambient starts: its first shot plus its delay.</summary>
    float AmbientStart(HeritageReelDefinition.Ambient s)
    {
        float t0 = 0f;
        if (!string.IsNullOrEmpty(s.shots))
            for (int k = 0; k < def.shots.Length; k++) if (HeritageReelDefinition.InShots(s.shots, k + 1)) { t0 = shotStarts[k]; break; }
        return t0 + s.delay;
    }

    static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

    static float Bounce(float x)
    {
        x = Mathf.Clamp01(x);
        if (x < .64f) return (x / .64f) * (x / .64f);                 // fall
        float b = (x - .82f) / .18f;                                  // one small hop
        return 1f - .12f * (1f - b * b);
    }

    void BuildCooking(AmbientRuntime ar, Shader shader, System.Collections.Generic.List<Transform> parts)
    {
        var s = ar.spec;
        var root = ar.root.transform;
        var rng = new System.Random(s.kind.GetHashCode() * 31 + s.count * 7 + Mathf.RoundToInt(s.pos.x * 100f));
        float R() => (float)rng.NextDouble();
        switch (s.kind)
        {
            case HeritageReelDefinition.Ambient.Kind.PopIn:
            {
                var prefab = string.IsNullOrEmpty(s.resource) ? null : Resources.Load<GameObject>(s.resource);
                if (prefab == null) break;
                var holder = new GameObject("PopIn").transform; holder.SetParent(root, false);
                holder.localPosition = s.pos; holder.localRotation = Quaternion.Euler(0, s.yaw, 0);
                var inst = Instantiate(prefab, holder);
                Prepare(inst);
                if (s.size > 0f) FitAndPlace(inst.transform, s.size, Vector3.zero);
                parts.Add(holder);
                break;
            }
            case HeritageReelDefinition.Ambient.Kind.Knead:
                ar.mat = MakeMat(shader, s.color, .3f);
                parts.Add(Prim(PrimitiveType.Sphere, root, s.pos, Vector3.one * s.size, ar.mat).transform);
                break;
            case HeritageReelDefinition.Ambient.Kind.RollOut:
            {
                ar.mat = MakeMat(shader, s.color, .3f);
                var sheet = Prim(PrimitiveType.Sphere, root, s.pos, Vector3.one * .1f, ar.mat);
                var pin = new GameObject("Pin").transform; pin.SetParent(root, false);
                var wood = MakeMat(shader, new Color(.72f, .5f, .3f), .35f);
                var body = Prim(PrimitiveType.Cylinder, pin, Vector3.zero, new Vector3(.055f, s.size * .45f, .055f), wood);
                body.transform.localRotation = Quaternion.Euler(0, 0, 90);
                foreach (var x in new[] { -1f, 1f })
                {
                    var h = Prim(PrimitiveType.Cylinder, pin, new Vector3(x * (s.size * .45f + .06f), 0, 0), new Vector3(.028f, .06f, .028f), wood);
                    h.transform.localRotation = Quaternion.Euler(0, 0, 90);
                }
                var log = Prim(PrimitiveType.Capsule, root, s.pos, Vector3.zero, ar.mat);
                log.transform.localRotation = Quaternion.Euler(0, 0, 90);
                parts.Add(sheet.transform); parts.Add(pin); parts.Add(log.transform);
                break;
            }
            case HeritageReelDefinition.Ambient.Kind.Coil:
            {
                ar.mat = MakeMat(shader, s.color, .3f);
                var go = new GameObject("Coil"); go.transform.SetParent(root, false);
                go.transform.localPosition = s.pos; go.transform.localRotation = Quaternion.Euler(0, s.yaw, 0);
                BuildCoilMesh(ar, Mathf.Max(1, s.count), s.size);
                go.AddComponent<MeshFilter>().sharedMesh = ar.dyn;
                go.AddComponent<MeshRenderer>().sharedMaterial = ar.mat;
                parts.Add(go.transform);
                break;
            }
            case HeritageReelDefinition.Ambient.Kind.Sprinkle:
            {
                var m = MakeMat(shader, s.color, .35f);
                var shred = s.to == Vector3.zero ? new Vector3(.03f, .006f, .006f) : s.to;
                ar.land = new Vector3[s.count]; ar.spin = new Quaternion[s.count];
                for (int i = 0; i < s.count; i++)
                {
                    float a = R() * Mathf.PI * 2f, r = Mathf.Sqrt(R()) * s.size;
                    ar.land[i] = new Vector3(Mathf.Cos(a) * r, s.rise * (1f - (r / s.size) * (r / s.size)) + .004f, Mathf.Sin(a) * r);
                    ar.spin[i] = Quaternion.Euler(R() * 20f - 10f, R() * 360f, R() * 20f - 10f);
                    var p = Prim(PrimitiveType.Cube, root, Vector3.zero, shred * (.7f + .6f * R()), m);
                    parts.Add(p.transform);
                }
                break;
            }
            case HeritageReelDefinition.Ambient.Kind.Dance:
            {
                // find the performers inside the stage model; remember their rest pose and their feet (pivot) in parent space
                if (churchInstance == null || string.IsNullOrEmpty(s.resource)) break;
                var prefixes = s.resource.Split(',');
                var found = new System.Collections.Generic.List<Transform>();
                foreach (var t in churchInstance.GetComponentsInChildren<Transform>(true))
                    if (t.GetComponent<Renderer>() != null)   // the mesh itself, not its empty parent (else both move, around the wrong point)
                        foreach (var p in prefixes) if (t.name.StartsWith(p.Trim())) { found.Add(t); break; }
                ar.dancers = found.ToArray();
                ar.danceRestPos = new Vector3[found.Count]; ar.danceRestRot = new Quaternion[found.Count]; ar.dancePivot = new Vector3[found.Count];
                for (int i = 0; i < found.Count; i++)
                {
                    var t = found[i]; ar.danceRestPos[i] = t.localPosition; ar.danceRestRot[i] = t.localRotation;
                    var r = t.GetComponent<Renderer>();
                    var feet = r != null ? new Vector3(r.bounds.center.x, r.bounds.min.y, r.bounds.center.z) : t.position;
                    ar.dancePivot[i] = t.parent != null ? t.parent.InverseTransformPoint(feet) : feet;
                    ar.danceHeight = Mathf.Max(ar.danceHeight, r != null ? r.bounds.size.y : 1.7f);
                    // a mesh wider than one person is a baked group (a row of dancers, a crowd): it only jumps, never turns
                    if (r != null && Mathf.Max(r.bounds.size.x, r.bounds.size.z) > 1.4f) ar.dancePivot[i] = new Vector3(float.NaN, 0, 0);
                }
                break;
            }
            case HeritageReelDefinition.Ambient.Kind.Drop:
            {
                var white = MakeMat(shader, new Color(.97f, .96f, .92f), .45f);
                var yolk = MakeMat(shader, new Color(.93f, .45f, .12f), .5f);   // salted duck egg: deep orange yolk
                float sr = s.to.x > 0f ? s.to.x : .03f;
                ar.land = new Vector3[s.count]; ar.spin = new Quaternion[s.count];
                for (int i = 0; i < s.count; i++)
                {
                    float a = i * Mathf.PI * 2f / Mathf.Max(1, s.count - 1) + R() * .3f, r = i == 0 ? 0f : s.size * (.55f + .2f * R());
                    var lp = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                    lp.y = s.rise * (1f - (r / Mathf.Max(.01f, s.size)) * (r / Mathf.Max(.01f, s.size))) + .006f;
                    ar.land[i] = lp;
                    var tilt = new Vector3(lp.x, 0, lp.z) * (s.rise > 0f ? 40f / Mathf.Max(.01f, s.size) : 0f);
                    ar.spin[i] = Quaternion.Euler(tilt.z, R() * 360f, -tilt.x);
                    var slice = new GameObject("EggSlice" + i).transform; slice.SetParent(root, false);
                    Prim(PrimitiveType.Cylinder, slice, Vector3.zero, new Vector3(sr * 2f, .004f, sr * 1.6f), white);
                    Prim(PrimitiveType.Cylinder, slice, new Vector3(sr * .15f, .003f, 0), new Vector3(sr * 1.05f, .004f, sr * .95f), yolk);
                    parts.Add(slice);
                }
                break;
            }
        }
    }

    /// <summary>Spiral tube, flattened and domed toward the centre (an ensaymada coil). Drawn from the centre out.</summary>
    void BuildCoilMesh(AmbientRuntime ar, int turns, float radius)
    {
        const int Ring = 10;
        int segs = 48 * turns;
        float tr = radius / (turns * 2f + 1f) * 1.08f;
        var v = new Vector3[(segs + 1) * Ring];
        var tris = new int[segs * Ring * 6];
        for (int i = 0; i <= segs; i++)
        {
            float s = (float)i / segs, ang = s * turns * Mathf.PI * 2f, r = tr + (radius - tr) * s;
            var c = new Vector3(Mathf.Cos(ang) * r, tr * .8f + tr * .7f * (1f - s), Mathf.Sin(ang) * r);
            var tangent = new Vector3(-Mathf.Sin(ang) * r + Mathf.Cos(ang) * (radius - tr) / (turns * Mathf.PI * 2f), 0, Mathf.Cos(ang) * r + Mathf.Sin(ang) * (radius - tr) / (turns * Mathf.PI * 2f)).normalized;
            var outward = Vector3.Cross(Vector3.up, tangent).normalized * -1f;
            for (int k = 0; k < Ring; k++)
            {
                float a = k * Mathf.PI * 2f / Ring;
                // taper the two ends so the log looks tucked in
                float taper = Mathf.Clamp01(Mathf.Min(s * segs / 6f, (1f - s) * segs / 10f) + .35f);
                v[i * Ring + k] = c + (outward * Mathf.Cos(a) * tr * 1.05f + Vector3.up * Mathf.Sin(a) * tr * .8f) * taper;
            }
        }
        int t = 0;
        for (int i = 0; i < segs; i++)
            for (int k = 0; k < Ring; k++)
            {
                int a = i * Ring + k, b = i * Ring + (k + 1) % Ring, c2 = a + Ring, d = b + Ring;
                tris[t++] = a; tris[t++] = c2; tris[t++] = b; tris[t++] = b; tris[t++] = c2; tris[t++] = d;
            }
        ar.dyn = new Mesh { name = "ReelCoil" };
        ar.dyn.vertices = v; ar.dyn.triangles = tris; ar.dyn.RecalculateNormals(); ar.dyn.RecalculateBounds();
        meshes.Add(ar.dyn);
        ar.full = v; ar.rings = segs; ar.ringVerts = Ring;
    }

    /// <summary>Colours the material the renderer uses now: the world-bend preview can swap in its own copy when an object activates.</summary>
    static void Tint(Transform t, Color c)
    {
        var r = t != null ? t.GetComponent<Renderer>() : null;
        var m = r != null ? r.sharedMaterial : null;
        if (m == null) return;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        m.color = c;
    }

    void TickCooking(AmbientRuntime ar, float time)
    {
        var s = ar.spec;
        float t0 = AmbientStart(s), lt = time - t0;
        switch (s.kind)
        {
            case HeritageReelDefinition.Ambient.Kind.PopIn:
            {
                if (ar.parts.Length == 0) break;
                float u = Mathf.Clamp01(lt / .35f);
                float sc = lt <= 0f ? 0f : u >= 1f ? 1f : Mathf.Sin(u * Mathf.PI * .5f) * (1f + .25f * Mathf.Sin(u * Mathf.PI));
                ar.parts[0].localScale = Vector3.one * Mathf.Max(.0001f, sc);
                break;
            }
            case HeritageReelDefinition.Ambient.Kind.Knead:
            {
                float g = 1f + s.rise * Smooth(lt / Mathf.Max(.1f, s.travelTime));
                float sq = Mathf.Sin(Mathf.Max(0f, lt) * 7f) * (lt < s.travelTime ? 1f : .2f);
                var p = ar.parts[0];
                p.localScale = new Vector3(s.size * (1.08f - .08f * sq), s.size * (.72f + .1f * sq), s.size * (1.08f - .08f * sq)) * g;
                p.localPosition = s.pos + Vector3.up * p.localScale.y * .45f;
                p.localRotation = Quaternion.Euler(0, lt * 40f, 6f * sq);
                break;
            }
            case HeritageReelDefinition.Ambient.Kind.RollOut:
            {
                Transform sheet = ar.parts[0], pin = ar.parts[1], log = ar.parts[2];
                float flat = Smooth(lt / Mathf.Max(.1f, s.travelTime));
                float butter = Smooth((lt - s.travelTime) / Mathf.Max(.1f, s.riseTime));
                float roll = Smooth((lt - s.travelTime - s.riseTime) / .9f);
                float w = s.size, dz = s.size * .6f;
                sheet.localScale = Vector3.Lerp(new Vector3(w * .32f, .08f, w * .32f), new Vector3(w, .014f, dz), flat);
                sheet.localScale = new Vector3(sheet.localScale.x, sheet.localScale.y, Mathf.Lerp(sheet.localScale.z, .02f, roll));
                sheet.localPosition = s.pos + new Vector3(0, sheet.localScale.y * .5f, -dz * .5f * roll);
                var bc = Color.Lerp(s.color, s.color2, butter);
                Tint(sheet, bc); Tint(log, bc);
                bool rolling = lt > 0f && flat < 1f;
                pin.gameObject.SetActive(rolling);
                float z = Mathf.Sin(lt * 5f) * dz * .32f * (1f - flat * .3f);
                float zRatio = Mathf.Clamp(z / Mathf.Max(.001f, sheet.localScale.z * .5f), -1f, 1f);
                float doughTop = sheet.localScale.y * .5f * (1f + Mathf.Sqrt(1f - zRatio * zRatio));
                pin.localPosition = s.pos + new Vector3(0, doughTop + .0275f, z);
                pin.localRotation = Quaternion.Euler(-z / .055f * Mathf.Rad2Deg, 0, 0);
                sheet.gameObject.SetActive(roll < .98f);
                log.localScale = roll > 0f ? new Vector3(.09f, w * .5f * roll, .09f) : Vector3.zero;
                log.localPosition = s.pos + new Vector3(0, .045f, -dz * .5f);
                break;
            }
            case HeritageReelDefinition.Ambient.Kind.Coil:
            {
                float draw = s.travelTime <= 0f ? 1f : Mathf.Clamp01(lt / s.travelTime);
                if (Mathf.Abs(draw - ar.lastU) > .001f)
                {
                    ar.lastU = draw;
                    int k = Mathf.Clamp(Mathf.RoundToInt(draw * ar.rings), 1, ar.rings);
                    var v = (Vector3[])ar.full.Clone();
                    for (int i = k + 1; i <= ar.rings; i++)
                        for (int j = 0; j < ar.ringVerts; j++) v[i * ar.ringVerts + j] = ar.full[k * ar.ringVerts + j];
                    ar.dyn.vertices = v; ar.dyn.RecalculateNormals();
                }
                float bake = Smooth((lt - Mathf.Max(0f, s.travelTime)) / Mathf.Max(.1f, s.riseTime));
                ar.parts[0].localScale = new Vector3(1f + s.rise * .3f * bake, 1f + s.rise * bake, 1f + s.rise * .3f * bake);
                var col = Color.Lerp(s.color, s.color2, bake);
                Tint(ar.parts[0], col);
                break;
            }
            case HeritageReelDefinition.Ambient.Kind.Dance:
            {
                // 9 Nov (DON): same moves as the in-game Singkaban troupe (SingkabanParade.Place), which DON likes: quick
                // hops in place on the road (~2.4 a second), a little body sway and roll, and a twirl every few seconds.
                // Pure function of reel time (Seek-safe). size = energy (1 parade, ~.35 spectators); count > 0 = twirls on.
                if (ar.dancers == null) break;
                float e = Mathf.Max(.05f, s.size);
                for (int i = 0; i < ar.dancers.Length; i++)
                {
                    var t = ar.dancers[i]; if (t == null) continue;
                    float phase = i * 1.3f, beat = time * 2.4f * Mathf.PI + phase;
                    float hop = Mathf.Abs(Mathf.Sin(beat)) * .26f * e;                             // in-game: .2 m; a touch higher to read on camera
                    float spinEvery = 2.6f + (i % 3) * .7f, cycle = Mathf.Repeat(time + phase, spinEvery), spinTime = .75f;
                    float spin = s.count > 0 && cycle < spinTime ? 360f * Mathf.SmoothStep(0f, 1f, cycle / spinTime) : 0f;
                    var c = ar.dancePivot[i];
                    if (float.IsNaN(c.x)) { t.localRotation = ar.danceRestRot[i]; t.localPosition = ar.danceRestPos[i] + new Vector3(0f, hop, 0f); continue; }
                    var q = Quaternion.Euler(0, (Mathf.Sin(beat * .5f) * 14f + spin) * Mathf.Min(1f, e * 1.5f), Mathf.Sin(beat) * 5f * e);
                    t.localRotation = q * ar.danceRestRot[i];
                    t.localPosition = c + q * (ar.danceRestPos[i] - c) + new Vector3(0f, hop, 0f);
                }
                break;
            }
            case HeritageReelDefinition.Ambient.Kind.Sprinkle:
            case HeritageReelDefinition.Ambient.Kind.Drop:
            {
                bool drop = s.kind == HeritageReelDefinition.Ambient.Kind.Drop;
                int n = ar.parts.Length;
                float fall = drop ? .55f : Mathf.Max(.45f, s.travelTime * .35f);
                for (int i = 0; i < n; i++)
                {
                    float start = drop ? i * (s.travelTime / Mathf.Max(1, n)) : (s.travelTime - fall) * ((i * 0.618f) % 1f);
                    float u = (lt - start) / fall;
                    var p = ar.parts[i];
                    if (u <= 0f) { p.gameObject.SetActive(false); continue; }
                    p.gameObject.SetActive(true);
                    var land = s.pos + ar.land[i];
                    float h = drop ? .35f : .5f;
                    float y = drop ? (1f - Bounce(u)) * h : (1f - Mathf.Clamp01(u) * Mathf.Clamp01(u)) * h;
                    float drift = (1f - Mathf.Clamp01(u)) * .05f;
                    p.localPosition = land + new Vector3(drift * Mathf.Sin(i * 1.7f), y, drift * Mathf.Cos(i * 2.3f));
                    p.localRotation = u >= 1f ? ar.spin[i] : ar.spin[i] * Quaternion.Euler(0, 0, (1f - u) * (drop ? 120f : 540f) * (i % 2 == 0 ? 1 : -1));
                }
                break;
            }
        }
    }
}
