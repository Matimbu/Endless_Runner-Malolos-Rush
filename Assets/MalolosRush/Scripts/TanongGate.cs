using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 15 Nov 2026, gameplay pack 2: "Tanong Gate" (DON's Knowunity idea: a question, three answers, and the runner decides by choosing a lane).
/// RoadSpawner.TanongGateStep places this pooled gate across all three lanes. A banner at the top of the screen shows the question while the gate
/// is ahead; each lane has one answer sign on posts over the road (the runner passes between the posts, nothing solid). The lane the runner is in
/// when passing the gate is the answer: right = coins (more for a streak), wrong = no coins, never a crash.
/// Built by Editor/TanongGateBuilder.cs (boards "Board0..2" with a TextMeshPro "Label" child). Questions are only from sourced facts
/// (docs/REELS_LANDMARK_RESEARCH.md, OK items); answers are kept short so they read on a phone.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class TanongGate : MonoBehaviour
{
    public struct Q
    {
        public string tag, question, source; public string[] a;   // a[0] is the right answer; shuffled onto the signs when the gate appears
        public Q(string tag, string question, string source, params string[] a) { this.tag = tag; this.question = question; this.source = source; this.a = a; }
    }

    // Only OK items from docs/REELS_LANDMARK_RESEARCH.md (15 Nov: 39 questions across Barasoain, the Cathedral, Casa Real, the Bautista House, the Women of Malolos
    // and Malolos itself; DON: "make the mix not only Barasoain, and don't reduce, add more"). Keep every answer under about 18 characters.
    // The mix never asks the same landmark twice in a row (see NextQuestion).
    public static readonly Q[] Pool =
    {
        // ---- Barasoain
        new Q("barasoain", "Who took the oath as President at Barasoain?", "Wikipedia: Barasoain Church", "Aguinaldo", "Mabini", "Luna"),
        new Q("barasoain", "The 1898 Malolos Congress met in which church?", "barasoainchurch.org", "Barasoain", "San Agustin", "Manila Cathedral"),
        new Q("barasoain", "Barasoain is named after a town in which country?", "Wikipedia: Barasoain Church", "Spain", "Mexico", "Portugal"),
        new Q("barasoain", "Which bill once showed Barasoain's facade?", "Wikipedia: Barasoain Church", "200 pesos", "20 pesos", "1000 pesos"),
        new Q("barasoain", "What did the Republic open at Barasoain in 1898?", "Wikipedia: Universidad Literaria de Filipinas", "A university", "A hospital", "A market"),
        new Q("barasoain", "The Malolos Congress separated church and state by how many votes?", "Aguilar 2015, Kyoto SEAS", "One vote", "Ten votes", "Twenty votes"),
        new Q("barasoain", "How many times did Barasoain burn before today's church?", "Wikipedia: Barasoain Church (parish history)", "Twice", "Never", "Five times"),
        new Q("barasoain", "Who wrote the draft of the Malolos Constitution?", "Aguilar 2015, Kyoto SEAS", "Felipe Calderon", "Emilio Jacinto", "Del Pilar"),
        new Q("barasoain", "Who argued that the Congress had no power to write a constitution?", "Aguilar 2015, Kyoto SEAS", "Mabini", "Aguinaldo", "Luna"),
        new Q("barasoain", "The Malolos Republic is called the first ___ republic in Asia.", "Wikipedia: First Philippine Republic", "Constitutional", "Biggest", "Oldest"),
        new Q("barasoain", "In 2025 a famous wedding photo showed Barasoain full of what?", "AP photo; World Press Photo 2026", "Floodwater", "Snow", "Sand"),
        // ---- Malolos Cathedral
        new Q("cathedral", "Whose Presidential Palace was the Cathedral's convent in 1898?", "Wikipedia: Malolos Cathedral; NHCP marker", "Aguinaldo's", "Rizal's", "MacArthur's"),
        new Q("cathedral", "Whose division entered Malolos on 31 March 1899?", "Britannica; Wikipedia: Capture of Malolos", "MacArthur's", "Dewey's", "Aguinaldo's"),
        new Q("cathedral", "Whose father, Arthur MacArthur Jr., captured Malolos?", "Britannica; Wikipedia: Capture of Malolos", "Douglas MacArthur", "Jose Rizal", "Gen. Luna"),
        new Q("cathedral", "The Kalayaan tree stands in front of which landmark?", "Malolos city government", "The Cathedral", "Barasoain", "Casa Real"),
        new Q("cathedral", "Which tree survived the 1899 fire at the Cathedral?", "Malolos city government; Inquirer", "Siar tree", "Mango tree", "Balete tree"),
        new Q("cathedral", "Who met under the Kalayaan tree during the First Republic?", "Malolos city government", "Aguinaldo's officials", "Spanish friars", "US soldiers"),
        new Q("cathedral", "Which image did Pope Benedict XVI approve for coronation?", "Diocese of Malolos", "Immaculate Conception", "Santo Nino", "Our Lady of Peace"),
        new Q("cathedral", "In which year was Malolos' Immaculate Conception image crowned?", "Diocese of Malolos", "2012", "1899", "1965"),
        new Q("cathedral", "In 1999 the Malolos Cathedral became a what?", "Wikipedia: Malolos Cathedral", "A basilica", "A museum", "A school"),
        // ---- Casa Real
        new Q("casareal", "In 1965 most of Casa Real was demolished for what?", "Executive Order 173 (1965); NHCP", "A gas station", "A mall", "A stadium"),
        new Q("casareal", "In which year was Casa Real rebuilt?", "NHCP: Today in Philippine Political History", "1980", "1898", "1999"),
        new Q("casareal", "What did the Republic's first printing press at Casa Real print?", "Executive Order 173 (1965)", "Newspapers", "Lottery tickets", "Movie posters"),
        new Q("casareal", "Casa Real is now part of which museum?", "Wikipedia: Museum of Philippine Political History", "Political History", "Space Museum", "Toy Museum"),
        // ---- Bautista House (Caryatid House)
        new Q("bautista", "What holds up the Bautista House's upper floor?", "Bluprint: Bautista-Santos ancestral houses", "Hardwood posts", "Steel beams", "Stone walls"),
        new Q("bautista", "The Bautista House has statues of women called what?", "Bluprint; Traveler on Foot", "Caryatids", "Gargoyles", "Angels"),
        new Q("bautista", "Which hero met Bulakenos at the Bautista House in 1892?", "Bluprint; Inquirer", "Jose Rizal", "Bonifacio", "Antonio Luna"),
        new Q("bautista", "Antonio S. Bautista, born in the house, was whose aide?", "City of Malolos marker (2014)", "Aguinaldo's", "Rizal's", "MacArthur's"),
        // ---- Women of Malolos
        new Q("women", "In 1888 about how many young women asked for a night school?", "Wikipedia: Uitangcoy-Santos; Casa Real exhibit", "About 20", "About 2", "About 200"),
        new Q("women", "Which governor-general did the Malolos women petition?", "Casa Real exhibit; Wikipedia", "Weyler", "Dewey", "Otis"),
        new Q("women", "In 1888 the women wanted a night school to learn which language?", "Women of Malolos exhibit, Casa Real", "Spanish", "English", "Latin"),
        new Q("women", "Rizal's letter to the women of Malolos was sent through whom?", "Women of Malolos exhibit, Casa Real", "Del Pilar", "Luna", "Mabini"),
        new Q("women", "In which year did Rizal write his letter to the women?", "Women of Malolos exhibit, Casa Real", "1889", "1898", "1892"),
        // ---- Malolos itself
        new Q("malolos", "Malolos is called the Banking Capital of what?", "Malolos city government", "Bulacan", "Pampanga", "Cavite"),
        new Q("malolos", "\"Malolos\" probably comes from \"paluslos\", which means?", "Malolos city government", "Downstream", "Mountain", "Market"),
        new Q("malolos", "\"Kalayaan\" means what?", "Filipino word", "Freedom", "Harvest", "Friendship"),
        new Q("malolos", "Who was Aguinaldo's chief adviser, with an office in Malolos?", "Malolos city government", "Mabini", "Rizal", "Del Pilar"),
        new Q("malolos", "Mabini's office in Malolos was in which mansion?", "Malolos city government", "Reyes Mansion", "Casa Real", "Barasoain"),
        new Q("malolos", "How many banks line Paseo del Congreso?", "Malolos city government", "41", "4", "400"),
    };

    // ---- the mix: a shuffled "bag" so every question comes up once before any repeats, and never the same landmark twice in a row
    static readonly System.Collections.Generic.List<int> bag = new System.Collections.Generic.List<int>();
    static string lastTag;
    public static Q NextQuestion()
    {
        if (bag.Count == 0)
        {
            for (int i = 0; i < Pool.Length; i++) bag.Add(i);
            for (int i = bag.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (bag[i], bag[j]) = (bag[j], bag[i]); }
        }
        int pick = 0;
        for (int i = 0; i < bag.Count; i++) if (Pool[bag[i]].tag != lastTag) { pick = i; break; }
        var q = Pool[bag[pick]]; bag.RemoveAt(pick); lastTag = q.tag;
        return q;
    }

    public const int CoinsRight = 12, StreakBonus = 4, StreakBonusMax = 12;
    public const float BannerDistance = 30f;   // DON: the question only shows when the slow-mo starts (same distance as SlowDistance)
    static int streak;

    Transform[] boards = new Transform[3];
    TextMeshPro[] labels = new TextMeshPro[3];
    Renderer[] boardRenderers = new Renderer[3];
    Material[] baseMaterials = new Material[3];
    [SerializeField] Material rightMaterial, wrongMaterial;
    Q q; int rightIndex; bool answered, bannerShown;
    /// <summary>10 Dec (DEMO): true once the gate's question or slow-mo has begun; DEMO only removes gates that have not.</summary>
    public bool DemoStarted => answered || bannerShown;
    PlayerController player;
    float lane = 2.4f;

    void Awake()
    {
        for (int i = 0; i < 3; i++)
        {
            boards[i] = transform.Find("Board" + i);
            if (boards[i] == null) continue;
            labels[i] = boards[i].GetComponentInChildren<TextMeshPro>(true);
            var face = boards[i].Find("Face");
            boardRenderers[i] = face != null ? face.GetComponent<Renderer>() : null;
            if (boardRenderers[i] != null) baseMaterials[i] = boardRenderers[i].sharedMaterial;
            // DON: "give effects, shining, an alerting vibe": a gold sunburst behind each answer sign (same effect as the power-up pickups)
            PickupShine.Attach(boards[i].gameObject, new Color(1f, .84f, .3f), face, 3.6f);
        }
    }

    float nextSparkAt, zoomK;
    void Alert()
    {
        // signs breathe a little and throw gold sparkles while the gate is the thing to look at
        // DON: when the slow-mo starts the cards zoom in a little (about 15%, eased over 0.45 s real time)
        zoomK = Mathf.MoveTowards(zoomK, slowActive ? 1f : 0f, Time.unscaledDeltaTime / .45f);
        float zoom = Mathf.Lerp(1f, 1.15f, zoomK * zoomK * (3f - 2f * zoomK));
        float pulse = zoom * (1f + .03f * Mathf.Sin(Time.unscaledTime * 7f));
        for (int i = 0; i < 3; i++) if (boards[i] != null) boards[i].localScale = new Vector3(pulse, pulse, 1f);
        if (Time.unscaledTime >= nextSparkAt)
        {
            nextSparkAt = Time.unscaledTime + .35f;
            int b = Random.Range(0, 3);
            if (boards[b] != null)
                PickupShine.Burst(boards[b].position + boards[b].up * (2.6f + Random.value * 1.3f) + boards[b].right * Random.Range(-.9f, .9f) - boards[b].forward * .2f, new Color(1f, .9f, .45f));
        }
    }

    // 7 Dec (bug check): the gates on the road right now, so a Heritage Photo never starts with a gate in its stretch
    static readonly System.Collections.Generic.List<TanongGate> live = new System.Collections.Generic.List<TanongGate>();
    /// <summary>True when an unanswered gate stands between 'from' and 'to' metres ahead of 'pos' along 'forward'.</summary>
    public static bool AnyAhead(Vector3 pos, Vector3 forward, float from, float to)
    {
        foreach (var g in live) { if (g == null || g.answered) continue; float d = Vector3.Dot(g.transform.position - pos, forward); if (d > from && d < to) return true; }
        return false;
    }

    void OnEnable()
    {
        if (!live.Contains(this)) live.Add(this);
        answered = false; bannerShown = false; zoomK = 0f;
        for (int i = 0; i < 3; i++) if (boards[i] != null) boards[i].localScale = Vector3.one;
        player =FindFirstObjectByType<PlayerController>();
        if (player != null) lane = player.LaneDistance;
        q = NextQuestion();
        rightIndex = Random.Range(0, 3);
        // the right answer sits on rightIndex; the two wrong ones fill the other signs in order
        int wrongAt = 1;
        for (int i = 0; i < 3; i++)
        {
            if (boards[i] == null) continue;
            boards[i].localPosition = new Vector3((i - 1) * lane, boards[i].localPosition.y, boards[i].localPosition.z);
            if (boardRenderers[i] != null && baseMaterials[i] != null) boardRenderers[i].sharedMaterial = baseMaterials[i];
            string text = i == rightIndex ? q.a[0] : q.a[Mathf.Min(wrongAt++, q.a.Length - 1)];
            if (labels[i] != null) labels[i].text = text;
        }
        FitArch();
    }

    // 21 Nov (DON: "make the gates fancy"): the Singkaban arch built by TanongGateBuilder (pillars at +-ArchPillarX for 2.4 m lanes).
    // Pillars follow the real lane distance; the beam (and its banderitas) stretches between them.
    const float BuilderPillarX = 2.4f + 1.5f;   // keep equal to TanongGateBuilder.ArchPillarX (Editor-only class)
    Transform pillarL, pillarR, beam;
    void FitArch()
    {
        if (beam == null)
        {
            var arch = transform.Find("Arch"); if (arch == null) return;
            pillarL = arch.Find("PillarL"); pillarR = arch.Find("PillarR"); beam = arch.Find("Beam");
            if (beam == null) return;
        }
        float x = lane + 1.5f;
        if (pillarL != null) pillarL.localPosition = new Vector3(-x, 0f, 0f);
        if (pillarR != null) pillarR.localPosition = new Vector3(x, 0f, 0f);
        beam.localScale = new Vector3(x / BuilderPillarX, 1f, 1f);
    }

    // DON (15 Nov): "slow-mo when the gate appears, and a timer slider above". The world slows to SlowScale for AnswerSeconds (real seconds) with a draining bar.
    // The slow-mo starts that far from the gate, so the runner reaches the signs just as the bar empties.
    // DON, later the same day: the first version slowed down 60 m away, too far to read the signs. Now the slow-mo only starts when the signs are readable.
    public const float SlowDistance = 30f; public static float AnswerSeconds => AgeBand.GateAnswerSeconds;   // DON: "maybe 8 seconds" (the 13-17 band); younger bands get longer, see AgeBand; "maybe 8 seconds" - the slow-mo is as slow as it must be to make the last 30 m last 8 s
    bool slowActive, slowDone; float slowStartReal, slowSeconds = 8f, slowScale = .2f, nextSpark;

    void BeginSlow(float ahead, float speed)
    {
        slowActive = true; slowStartReal = Time.unscaledTime; PlayerController.LaneIgnoresSlowMo = true;
        // Hint Candle (15 Nov): the right sign lights up green as the slow-mo starts, and the candle is used up
        var pm = PowerUpManager.Instance;
        if (pm != null && pm.IsHintActive)
        {
            if (rightMaterial != null && boardRenderers[rightIndex] != null) boardRenderers[rightIndex].sharedMaterial = rightMaterial;
            pm.ConsumeHint();
        }
        slowScale = Mathf.Clamp(ahead / (Mathf.Max(8f, speed) * AnswerSeconds), .1f, .5f);
        slowSeconds = Mathf.Clamp(ahead / (Mathf.Max(8f, speed) * slowScale), 1.5f, 12f);   // real seconds the runner needs to reach the signs at the slowed speed
        if (Time.timeScale > 0f) Time.timeScale = slowScale; TanongHud.SetTimer(1f);
    }
    void EndSlow()
    {
        if (!slowActive) return;
        slowActive = false; slowDone = true; PlayerController.LaneIgnoresSlowMo = false;
        if (Time.timeScale > 0f) Time.timeScale = 1f;
        TanongHud.HideTimer();
    }

    void OnDisable()
    {
        live.Remove(this);
        EndSlow();
        if (bannerShown) TanongHud.HideBanner(this);
        bannerShown = false;
    }

    void Update()
    {
        if (answered || player == null || player.IsGameOver) { EndSlow(); if (bannerShown && player != null && player.IsGameOver) { TanongHud.HideBanner(this); bannerShown = false; } return; }
        float ahead = Vector3.Dot(transform.position - player.transform.position, player.ForwardDirection);
        if (!bannerShown && ahead < BannerDistance && ahead > 0f) { TanongHud.ShowBanner(this, q.question); bannerShown = true; slowDone = false; }
        else if (bannerShown && ahead < -4f) { EndSlow(); TanongHud.HideBanner(this); bannerShown = false; streak = 0; }   // somehow missed it
        if (!bannerShown) return;
        if (ahead < 60f) Alert();
        if (!slowActive && !slowDone)
        {
            float speed = Mathf.Max(8f, player.CurrentForwardSpeed * player.ActiveSpeedMultiplier);
            if (ahead < SlowDistance) BeginSlow(ahead, speed);
        }
        if (slowActive)
        {
            float left = slowSeconds - (Time.unscaledTime - slowStartReal);
            if (left <= 0f) EndSlow();                                  // time is up: normal speed again, the runner still passes through a lane
            else { TanongHud.SetTimer(left / slowSeconds); if (Time.timeScale > 0f) Time.timeScale = slowScale; }
        }
    }

    void OnTriggerEnter(Collider other) => Answer(other);
    void OnTriggerStay(Collider other) => Answer(other);

    void Answer(Collider other)
    {
        if (answered || other == null || Time.timeScale <= 0f) return;
        var p = other.GetComponentInParent<PlayerController>();
        if (p == null || p.IsGameOver) return;
        answered = true;
        EndSlow();
        for (int i = 0; i < 3; i++) if (boards[i] != null) boards[i].localScale = Vector3.one;
        float x =transform.InverseTransformPoint(p.transform.position).x;
        int pick = x < -lane * .5f ? 0 : x > lane * .5f ? 2 : 1;
        bool right = pick == rightIndex;
        RunHighlights.Gate(right);
        if (right) streak++; else streak = 0;
        int coins = 0;
        if (right)
        {
            coins = CoinsRight + Mathf.Min(streak - 1, 3) * StreakBonus;
            coins = Mathf.Min(coins, CoinsRight + StreakBonusMax);
            var gm = GameManager.Instance;
            if (gm != null) gm.AddCoinPickup(coins, 0);
            PickupShine.Burst(boards[pick] != null ? boards[pick].position : transform.position, new Color(.45f, 1f, .55f));
        }
        // the right sign always turns green, a wrong pick turns red
        if (rightMaterial != null && boardRenderers[rightIndex] != null) boardRenderers[rightIndex].sharedMaterial = rightMaterial;
        if (!right && wrongMaterial != null && boardRenderers[pick] != null) boardRenderers[pick].sharedMaterial = wrongMaterial;
        bannerShown = false;
        if (right) RunGoals.Add(RunGoals.Kind.Gate);   // 15 Nov: run goals
        if (right) { Lakas.Add(.4f, "gate"); if (streak >= 2) RunFun.Crowd(); if (streak >= 3) RunFun.Fireworks(4); }   // 21 Nov
        if (right) { AudioManager.Play(AudioManager.Sfx.PowerUp); TanongHud.Celebrate(coins, streak, p.transform.position + Vector3.up * .35f + p.ForwardDirection * 1.3f); }
        TanongHud.ShowResult(this, right, right ?"TAMA!  +" + coins + (streak > 1 ? "   x" + streak + " streak" : "") : "MALI. It was " + q.a[0], q.source);
    }
}

/// <summary>The screen banner for the Tanong Gate. Created on first use, never blocks touches.</summary>
public class TanongHud : MonoBehaviour
{
    static TanongHud inst;
    static readonly Color Cream = new Color32(250, 244, 230, 255), Navy = new Color32(14, 22, 34, 235), Gold = new Color32(244, 196, 80, 255);
    static readonly Color Green = new Color32(96, 190, 110, 255), Red = new Color32(222, 92, 92, 255);
    TMP_Text title, body, source; Image panel; TanongGate owner; float hideAt;
    RectTransform barBack, barFill; Image barFillImage;
    const float BarWidth = 700f;

    // ---- DON (15 Nov): "confetti, Singkaban effects, something for kids to enjoy". A right answer rains festival-coloured paper (screen UI, so no
    // shader can go missing in a build), pops a big "+coins" and plays the power-up chime. Colours are the Singkaban / banderitas palette.
    struct Piece { public RectTransform rt; public Image img; public Vector2 pos, vel; public float rot, rotVel, age, life, flip; public bool on; }
    Piece[] pieces; RectTransform confettiRoot; TMP_Text pop; float popAge = 99f;
    static readonly Color32[] Party =
    {
        new Color32(237, 28, 36, 255), new Color32(255, 201, 14, 255), new Color32(0, 162, 232, 255),
        new Color32(34, 177, 76, 255), new Color32(255, 105, 180, 255), new Color32(255, 127, 39, 255), new Color32(250, 244, 230, 255),
    };
    const int ConfettiPool = 160;

    void EnsureConfetti()
    {
        if (pieces != null) return;
        var canvasRect = (RectTransform)transform;
        confettiRoot = MalolosUI.Rect(canvasRect, "Confetti"); MalolosUI.Stretch(confettiRoot);
        pieces = new Piece[ConfettiPool];
        for (int i = 0; i < ConfettiPool; i++)
        {
            var img = MalolosUI.Img(confettiRoot, "p" + i, null, Color.white);
            img.preserveAspect = false;
            var rt = img.rectTransform; rt.anchorMin = rt.anchorMax = new Vector2(.5f, .5f); rt.pivot = new Vector2(.5f, .5f);
            img.gameObject.SetActive(false);
            pieces[i] = new Piece { rt = rt, img = img };
        }
        pop = MalolosUI.Text(confettiRoot, "", 130, MalolosUI.TitleFont, Gold);
        MalolosUI.Outlined(pop, .3f, 1f);
        var prt = pop.rectTransform; prt.anchorMin = prt.anchorMax = new Vector2(.5f, .5f); prt.pivot = new Vector2(.5f, .5f); prt.sizeDelta = new Vector2(900f, 180f);
        pop.gameObject.SetActive(false);
    }

    /// <summary>DON: the confetti pops up from the player (just in front of them) and flies out to both sides. 'origin' is a world point at the runner.</summary>
    public static void Celebrate(int coins, int streak, Vector3 origin)
    {
        var h = Get(); h.gameObject.SetActive(true); h.EnsureConfetti();
        if (h.owner == null) { h.panel.gameObject.SetActive(false); h.hideAt = Time.unscaledTime + 2.6f; }   // a goal celebration has no question panel behind it
        var cam = Camera.main; Vector2 start = new Vector2(0f, -250f);
        if (cam != null)
        {
            var cv = h.GetComponent<Canvas>();
            Vector2 sp = cam.WorldToScreenPoint(origin);
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(h.confettiRoot, sp, cv != null ? cv.worldCamera : null, out var local)) start = local;
        }
        int count = streak >= 3 ? 150 : 100, made = 0;
        for (int i = 0; i < ConfettiPool && made < count; i++)
        {
            if (h.pieces[i].on) continue;
            var p = h.pieces[i];
            p.on = true; made++; p.age = 0f; p.life = Random.Range(1.5f, 2.3f);
            float side = (i & 1) == 0 ? -1f : 1f;   // half goes left, half right
            p.pos = start + new Vector2(Random.Range(-30f, 30f), Random.Range(-20f, 20f));
            p.vel = new Vector2(side * Random.Range(180f, 760f), Random.Range(450f, 1250f));   // pops up, then arcs out to the side and falls
            p.rot = Random.Range(0f, 360f); p.rotVel = Random.Range(-420f, 420f); p.flip = Random.Range(6f, 13f);
            bool strip = Random.value < .6f;
            p.rt.sizeDelta = strip ? new Vector2(Random.Range(12f, 18f), Random.Range(26f, 40f)) : new Vector2(Random.Range(16f, 24f), Random.Range(16f, 24f));
            p.img.color = Party[Random.Range(0, Party.Length)];
            p.rt.anchoredPosition = p.pos; p.rt.gameObject.SetActive(true);
            h.pieces[i] = p;
        }
        h.pop.text = "+" + coins + (streak > 1 ? "  x" + streak + "!" : "!");
        h.popAge = 0f; h.pop.gameObject.SetActive(true);
    }

    void TickConfetti()
    {
        if (pieces == null) return;
        float dt = Time.unscaledDeltaTime;
        for (int i = 0; i < pieces.Length; i++)
        {
            if (!pieces[i].on) continue;
            var p = pieces[i];
            p.age += dt;
            if (p.age >= p.life) { p.on = false; p.rt.gameObject.SetActive(false); pieces[i] = p; continue; }
            p.vel.y -= 1100f * dt; p.vel.x *= 1f - .7f * dt;
            p.pos += p.vel * dt; p.rot += p.rotVel * dt;
            p.rt.anchoredPosition = p.pos;
            p.rt.localRotation = Quaternion.Euler(0f, 0f, p.rot);
            p.rt.localScale = new Vector3(Mathf.Max(.25f, Mathf.Abs(Mathf.Cos(p.flip * p.age))), 1f, 1f);   // the paper flips as it falls
            var c = p.img.color; c.a = Mathf.Clamp01((p.life - p.age) / .4f); p.img.color = c;
            pieces[i] = p;
        }
        if (pop != null && pop.gameObject.activeSelf)
        {
            popAge += dt;
            float k = popAge < .18f ? popAge / .18f * 1.35f : popAge < .35f ? Mathf.Lerp(1.35f, 1f, (popAge - .18f) / .17f) : 1f;
            pop.rectTransform.localScale = Vector3.one * k;
            pop.rectTransform.anchoredPosition = new Vector2(0f, 330f + Mathf.Max(0f, popAge - .5f) * 90f);
            pop.alpha = Mathf.Clamp01((1.6f - popAge) / .5f);
            if (popAge > 1.6f) pop.gameObject.SetActive(false);
        }
    }

    /// <summary>fraction 1..0 of the answer time left; shows the bar</summary>
    public static void SetTimer(float fraction)
    {
        var h = Get(); if (h.barBack == null) return;
        fraction = Mathf.Clamp01(fraction);
        h.barBack.gameObject.SetActive(true);
        h.barFill.sizeDelta = new Vector2(BarWidth * fraction, h.barFill.sizeDelta.y);
        h.barFillImage.color = fraction > .35f ? Gold : Red;
        if (!h.gameObject.activeSelf) h.gameObject.SetActive(true);
    }
    public static void HideTimer() { if (inst != null && inst.barBack != null) inst.barBack.gameObject.SetActive(false); }

    static TanongHud Get()
    {
        if (inst != null) return inst;
        var go = new GameObject("TanongHud");
        var canvas = ShowcaseQuiz.MakeCanvas(go); canvas.sortingOrder = 200;
        var raycaster = go.GetComponent<GraphicRaycaster>(); if (raycaster != null) raycaster.enabled = false;   // never eat a swipe
        float h; var design = MalolosUI.DesignRoot(canvas.transform as RectTransform, "Design", out h, 1340f);
        inst = go.AddComponent<TanongHud>();
        inst.panel = MalolosUI.Img(design, "Panel", MalolosUI.Rounded, Navy);
        MalolosUI.PlaceC(inst.panel.rectTransform, 380f, 330f, 700f, 170f);
        var rim = inst.panel.gameObject.AddComponent<Outline>();   // 21 Nov: gold rim, same trim as the gate arch
        rim.effectColor = Gold; rim.effectDistance = new Vector2(3.5f, -3.5f);
        inst.title = MalolosUI.Text(inst.panel.transform, "TANONG GATE", 18, MalolosUI.TitleFont, Gold); MalolosUI.PlaceC(inst.title.rectTransform, 350f, 38f, 660f, 26f);
        inst.body = MalolosUI.Text(inst.panel.transform, "", 30, MalolosUI.BodyFont, Cream); inst.body.textWrappingMode = TextWrappingModes.Normal; inst.body.fontStyle = FontStyles.Bold;
        MalolosUI.PlaceC(inst.body.rectTransform, 350f, 96f, 660f, 90f);
        inst.source = MalolosUI.Text(inst.panel.transform, "", 15, MalolosUI.BodyFont, new Color32(170, 180, 195, 255)); inst.source.textWrappingMode = TextWrappingModes.Normal;
        MalolosUI.PlaceC(inst.source.rectTransform, 350f, 146f, 660f, 30f);
        // countdown bar (DON: "a timer slider above"): sits along the top edge of the banner
        var back = MalolosUI.Img(inst.panel.transform, "TimerBack", MalolosUI.Rounded, new Color32(255, 255, 255, 50));
        inst.barBack = back.rectTransform; MalolosUI.PlaceC(inst.barBack, 350f, 9f, BarWidth, 18f);   // DON: the timer sits ON the edge of the question card, like the Knowunity bar
        var fill = MalolosUI.Img(inst.barBack, "TimerFill", MalolosUI.Rounded, Gold);
        inst.barFill = fill.rectTransform; inst.barFillImage = fill;
        inst.barFill.anchorMin = inst.barFill.anchorMax = new Vector2(0f, .5f); inst.barFill.pivot = new Vector2(0f, .5f);
        inst.barFill.anchoredPosition = Vector2.zero; inst.barFill.sizeDelta = new Vector2(BarWidth, 18f);
        inst.barBack.gameObject.SetActive(false);
        go.SetActive(false);
        return inst;
    }

    public static void ShowBanner(TanongGate gate, string question)
    {
        var h = Get(); h.owner = gate; h.hideAt = 0f; h.panel.gameObject.SetActive(true);
        h.gameObject.SetActive(true);
        h.panel.color = Navy; h.title.text = "TANONG GATE  -  RUN TO THE RIGHT ANSWER"; h.title.color = Gold;
        h.body.text = question; h.body.color = Cream; h.source.text = "";
    }

    public static void HideBanner(TanongGate gate)
    {
        if (inst == null || inst.owner != gate || inst.hideAt > 0f) return;   // a result in progress hides itself
        inst.gameObject.SetActive(false); inst.owner = null;
    }

    public static void ShowResult(TanongGate gate, bool right, string message, string source)
    {
        var h = Get(); h.owner = gate; h.panel.gameObject.SetActive(true);
        h.gameObject.SetActive(true);
        h.panel.color = right ? new Color32(30, 90, 50, 240) : new Color32(110, 40, 40, 240);
        h.title.text = right ? "RIGHT" : "WRONG - NO HARM DONE"; h.title.color = right ? Green : Red;
        h.body.text = message; h.body.color = Cream; h.source.text = "Source: " + source;
        h.hideAt = Time.unscaledTime + 2.6f;
    }

    void Update()
    {
        TickConfetti();
        if (hideAt > 0f && Time.unscaledTime >= hideAt) { hideAt = 0f; owner = null; gameObject.SetActive(false); }
    }
}
