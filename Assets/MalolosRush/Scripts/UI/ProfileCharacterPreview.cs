using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using MalolosRush.Riding.SkinSwap;

/// <summary>Isolated, full-body wardrobe visual. Never reads or writes the equipped save.</summary>
[RequireComponent(typeof(RawImage))]
[ExecuteAlways]
public sealed class ProfileCharacterPreview : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    const int Layer = 31;
    GameObject stage, turntable;
    Camera cam;
    RenderTexture texture;
    Transform chest, head, previewVisual;
    AnimationClip previewIdleClip;
    float armOut;
    public bool UsingHighDefinition { get; private set; }
    Vector3 chestScale;
    Quaternion headRotation;
    float displayedYaw, turnVelocity, coastVelocity, idleTime;
    Vector3 parkedPosition;
    bool dragging;
    float nextRender;
    public float Yaw { get; private set; }
    public float DisplayedYaw => displayedYaw;
    public string PreviewSkinId { get; private set; }
    public bool PreviewFlowers { get; private set; }
    /// <summary>Set before Initialize for the tighter Details framing.</summary>
    public bool CloseUp;
    /// <summary>Set before Initialize to hang the head near the top of the frame and show this fraction of the body height.</summary>
    public float FrameFraction;

    public void Initialize(SkinDefinition skin, SkinCatalog catalog, bool showFlowers = false, float initialYaw = 0)
    {
        if (skin == null || skin.visualPrefab == null) return;
        PreviewSkinId = skin.skinId;
        PreviewFlowers = showFlowers && HeadwearSelection.Supports(skin.skinId);
        Yaw = displayedYaw = initialYaw;
        idleTime = 0;
        stage = new GameObject("ME_PreviewStage");
        stage.hideFlags = HideFlags.HideAndDontSave;
        parkedPosition = new Vector3(10000f + Mathf.Abs(GetInstanceID() % 1000) * 4f, 0, 0);
        // Fit and pose near the origin; sub-millimetre idle motion loses precision far away.
        stage.transform.position = Vector3.zero;
        turntable = new GameObject("Turntable");
        turntable.transform.SetParent(stage.transform, false);
        var source = string.IsNullOrEmpty(skin.previewResourcePath) ? null : Resources.Load<GameObject>(skin.previewResourcePath);
        UsingHighDefinition = source != null;
        var visual = Instantiate(source != null ? source : skin.visualPrefab, turntable.transform, false);
        previewVisual = visual.transform;
        visual.SetActive(true);
        foreach (var script in visual.GetComponentsInChildren<MonoBehaviour>(true)) script.enabled = false;
        foreach (var animator in visual.GetComponentsInChildren<Animator>(true))
        {
            if (UsingHighDefinition && animator.runtimeAnimatorController != null)
                foreach (var clip in animator.runtimeAnimatorController.animationClips)
                    if (clip != null && clip.name.Contains("StandingIdle")) { previewIdleClip = clip; break; }
            animator.enabled = false;
        }
        // A preview-only pose (DON 8 Nov: Singkaban F) takes the idle's place here; gameplay never reads it.
        if (skin.previewPoseClip != null) previewIdleClip = skin.previewPoseClip;
        foreach (var collider in visual.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
        foreach (var body in visual.GetComponentsInChildren<Rigidbody>(true)) body.isKinematic = true;
        // Preview poses (DON 8 Nov) are Humanoid clips: borrow the gameplay rig's avatar when the HD preview model has none,
        // and remember the standing height so a sitting pose keeps the same zoom as everyone else.
        float standHeight = 0;
        armOut = skin.previewPoseArmOut;
        if (skin.previewPoseClip != null)
        {
            var poseAnimator = visual.GetComponentInChildren<Animator>(true);
            var rigSource = skin.visualPrefab.GetComponentInChildren<Animator>(true);
            if (poseAnimator != null && poseAnimator.avatar == null && rigSource != null) poseAnimator.avatar = rigSource.avatar;
        }
        var binding = visual.GetComponentInChildren<RiderSkinBinding>(true);
        if (binding != null)
        {
            binding.RestoreBind();
            visual.transform.localRotation = Quaternion.FromToRotation(binding.modelForward, Vector3.forward);
            if (skin.previewPoseClip != null) standHeight = MeasureBounds(visual, out _).size.y;
            if (previewIdleClip == null)
            {
                RelaxArm(binding.leftUpperArm, binding.leftForearm, binding.leftHand, true);
                RelaxArm(binding.rightUpperArm, binding.rightForearm, binding.rightHand, false);
            }
            else { previewIdleClip.SampleAnimation(visual, 0); LiftArms(); }
            chest = binding.chest != null ? binding.chest : binding.spine;
            head = binding.head;
            if (chest != null) chestScale = chest.localScale;
            if (head != null) headRotation = head.localRotation;
            if (PreviewFlowers && binding.head != null && catalog != null && catalog.singkabanFloralHeadwear != null)
                Instantiate(catalog.singkabanFloralHeadwear, binding.head, false);
        }
        // A preview-only model (e.g. a Mixamo export in its pose) has no gameplay binding: still apply its pose.
        else if (skin.previewPoseClip != null && previewIdleClip != null) previewIdleClip.SampleAnimation(visual, 0);
        var bounds = MeasureBounds(visual, out bool found);
        if (!found) bounds = new Bounds(stage.transform.position + Vector3.up * .85f, new Vector3(1, 1.7f, 1));
        var offset = bounds.center - stage.transform.position;
        visual.transform.localPosition -= new Vector3(offset.x, bounds.min.y - stage.transform.position.y, offset.z);
        var rect = GetComponent<RectTransform>().rect;
        float aspect = Mathf.Clamp(rect.width / Mathf.Max(1, rect.height), .4f, 2f);
        int previewWidth = UsingHighDefinition ? 1024 : 640;
        texture = AcquireTexture(previewWidth, Mathf.RoundToInt(previewWidth / aspect), UsingHighDefinition ? 4 : 1);
        var image = GetComponent<RawImage>(); image.texture = texture; image.raycastTarget = true;
        var cameraGO = new GameObject("ME_PreviewCamera", typeof(Camera));
        cameraGO.transform.SetParent(stage.transform, false);
        float centerY = bounds.size.y * .5f;
        cameraGO.transform.localPosition = new Vector3(0, centerY, 4);
        cameraGO.transform.LookAt(stage.transform.position + Vector3.up * centerY);
        cam = cameraGO.GetComponent<Camera>();
        cam.orthographic = true;
        cam.allowMSAA = true;
        // Fit the full model at every yaw, including its widest sleeves and head accessory.
        float radius = new Vector2(bounds.extents.x, bounds.extents.z).magnitude;
        cam.orthographicSize = Mathf.Max(bounds.size.y * .56f, radius / aspect * 1.12f);
        // Ground the feet at a stable screen position even when a wide outfit limits the zoom.
        float groundCenter = cam.orthographicSize * .88f;
        if (CloseUp)
        {
            // Details window: knees up, so the outfit reads big; turning may clip the widest sleeves.
            cam.orthographicSize = bounds.size.y * .4f;
            groundCenter = bounds.size.y * .6f;
        }
        if (FrameFraction > 0)
        {
            float height = Mathf.Max(bounds.size.y, standHeight);
            cam.orthographicSize = height * FrameFraction * .5f;
            groundCenter = height * 1.04f - cam.orthographicSize;
        }
        cam.transform.localPosition = new Vector3(0, groundCenter, 4);
        cam.nearClipPlane = .01f; cam.farClipPlane = 20;
        cam.aspect = aspect; cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0, 0, 0, 0); cam.cullingMask = 1 << Layer;
        cam.targetTexture = texture; cam.enabled = false;
        var lightGO = new GameObject("ME_PreviewLight", typeof(Light));
        lightGO.transform.SetParent(stage.transform, false); lightGO.transform.localRotation = Quaternion.Euler(30, 145, 0);
        var light = lightGO.GetComponent<Light>(); light.type = LightType.Directional;
        light.intensity = 1.6f; light.cullingMask = 1 << Layer; light.shadows = LightShadows.None;
        foreach (var t in stage.GetComponentsInChildren<Transform>(true)) { t.gameObject.layer = Layer; t.gameObject.hideFlags = HideFlags.DontSave; }
        stage.transform.position = parkedPosition;
        RenderPreview();
    }

    static Bounds MeasureBounds(GameObject visual, out bool found)
    {
        found = false;
        Bounds bounds = new Bounds();
        foreach (var renderer in visual.GetComponentsInChildren<Renderer>())
        {
            if (!renderer.enabled) continue;
            Bounds b = renderer.bounds;
            if (renderer is SkinnedMeshRenderer skinned)
            {
                skinned.updateWhenOffscreen = true;
                var baked = new Mesh();
                skinned.BakeMesh(baked);
                baked.RecalculateBounds();
                var local = baked.bounds;
                // BakeMesh includes this imported rig's effective scale. Apply rotation/translation only.
                b = new Bounds(skinned.transform.position + skinned.transform.rotation * local.center, Vector3.zero);
                for (int i = 0; i < 8; i++)
                    b.Encapsulate(skinned.transform.position + skinned.transform.rotation * (local.center + Vector3.Scale(local.extents,
                        new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1))));
                DestroyOwned(baked);
            }
            if (!found) { bounds = b; found = true; } else bounds.Encapsulate(b);
        }
        return bounds;
    }

    // One shared, reused preview texture: creating/freeing a 1024x2048 4xMSAA target on every outfit tap was a visible hitch.
    static RenderTexture shared;
    static RenderTexture AcquireTexture(int w, int h, int aa)
    {
        if (shared != null && (shared.width != w || shared.height != h || shared.antiAliasing != aa)) ReleaseSharedTexture();
        if (shared == null)
        {
            shared = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = aa, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            shared.Create();
        }
        return shared;
    }
    /// <summary>Frees the shared preview texture (call when the outfit/profile pages close).</summary>
    public static void ReleaseSharedTexture()
    {
        if (shared == null) return;
        shared.Release(); DestroyOwned(shared); shared = null;
    }

    static void RelaxArm(Transform upper, Transform forearm, Transform hand, bool left)
    {
        if (upper == null || forearm == null || hand == null) return;
        float side = left ? -1 : 1;
        upper.rotation = Quaternion.FromToRotation((forearm.position - upper.position).normalized,
            new Vector3(side * .28f, -1, .08f).normalized) * upper.rotation;
        forearm.rotation = Quaternion.FromToRotation((hand.position - forearm.position).normalized,
            new Vector3(-side * .06f, -1, .12f).normalized) * forearm.rotation;
    }

    public void Turn(float degrees, bool smooth = true)
    {
        Yaw = Mathf.Repeat(Yaw + degrees, 360); coastVelocity = 0;
        if (!smooth) { displayedYaw = Yaw; turnVelocity = 0; }
        RenderPreview();
    }
    public void OnBeginDrag(PointerEventData data) { dragging = true; coastVelocity = turnVelocity = 0; }
    public void OnDrag(PointerEventData data)
    {
        var canvas = GetComponentInParent<Canvas>();
        // Design-root scaling may differ from Canvas.scaleFactor: use screen-space corners.
        var corners = new Vector3[4]; GetComponent<RectTransform>().GetWorldCorners(corners);
        Camera uiCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        float width = Mathf.Abs(RectTransformUtility.WorldToScreenPoint(uiCamera, corners[2]).x - RectTransformUtility.WorldToScreenPoint(uiCamera, corners[0]).x);
        float delta = -data.delta.x / Mathf.Max(1, width) * 360;
        Turn(delta, false);
        coastVelocity = Mathf.Clamp(delta / Mathf.Max(.016f, Time.unscaledDeltaTime), -150, 150);
    }
    public void OnEndDrag(PointerEventData data) { dragging = false; }
    public void SampleIdle(float seconds)
    {
        if (previewIdleClip != null && previewVisual != null)
        {
            previewIdleClip.SampleAnimation(previewVisual.gameObject, Mathf.Repeat(seconds, Mathf.Max(.01f, previewIdleClip.length)));
            LiftArms();
            return;
        }
        float breath = Mathf.Sin(seconds * 1.7f);
        if (chest != null) chest.localScale = Vector3.Scale(chestScale, new Vector3(1, 1 + .006f * breath, 1 + .004f * breath));
        if (head != null) head.localRotation = headRotation * Quaternion.Euler(.45f * Mathf.Sin(seconds * .9f),
            .9f * Mathf.Sin(seconds * .63f), .4f * Mathf.Sin(seconds * .8f));
    }
    // DON 8 Nov: in some poses the hands on the hips sink into the clothes. Lift both upper arms a few degrees away from
    // the body, after the pose is sampled; nothing else on the outfit moves.
    void LiftArms()
    {
        if (armOut == 0 || previewVisual == null) return;
        var animator = previewVisual.GetComponentInChildren<Animator>(true);
        if (animator == null || animator.avatar == null || !animator.avatar.isHuman) return;
        var left = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        var right = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        var forward = previewVisual.forward;
        if (left != null) left.rotation = Quaternion.AngleAxis(-armOut, forward) * left.rotation;
        if (right != null) right.rotation = Quaternion.AngleAxis(armOut, forward) * right.rotation;
    }

    public void RenderPreview()
    {
        if (turntable == null || cam == null) return;
        turntable.transform.localRotation = Quaternion.Euler(0, displayedYaw, 0);
        // The isolated camera renders synchronously, then the stage is parked away
        // before any gameplay camera can render it. Bones and camera share a precise origin.
        var parked = stage.transform.position;
        try
        {
            stage.transform.position = Vector3.zero;
            cam.Render();
        }
        finally { if (stage != null) stage.transform.position = parked; }
    }
    void LateUpdate()
    {
        if (Application.isPlaying) AdvancePreview(Mathf.Min(Time.unscaledDeltaTime, .05f), Time.unscaledTime);
        // The idle motion is gentle: render the (large, anti-aliased) preview at ~30 fps, but every frame while the player turns it.
        if (Application.isPlaying && !dragging && Mathf.Abs(coastVelocity) < 1f && Time.unscaledTime < nextRender) return;
        nextRender = Time.unscaledTime + 1f / 30f;
        RenderPreview();
    }
    public void AdvancePreview(float dt, float seconds)
    {
        if (!dragging)
        {
            Yaw = Mathf.Repeat(Yaw + coastVelocity * dt, 360);
            coastVelocity *= Mathf.Exp(-6f * dt);
            displayedYaw = Mathf.SmoothDampAngle(displayedYaw, Yaw, ref turnVelocity, .12f, Mathf.Infinity, dt);
        }
        idleTime = Mathf.Repeat(idleTime + Mathf.Max(0, dt), 3600f);
        SampleIdle(idleTime);
    }
    void OnDisable() { if (stage != null) stage.SetActive(false); }
    void OnEnable() { if (stage != null) stage.SetActive(true); }
    static void DestroyOwned(Object item) { if (Application.isPlaying) Destroy(item); else DestroyImmediate(item); }
    void OnDestroy()
    {
        DisposePreview();
    }
    public void DisposePreview()
    {
        if (cam != null) cam.targetTexture = null;
        if (texture != null && texture != shared) { texture.Release(); DestroyOwned(texture); }
        texture = null;
        if (stage != null) DestroyOwned(stage);
        cam = null; texture = null; stage = null; turntable = null;
        previewVisual = null; previewIdleClip = null; UsingHighDefinition = false;
    }
}
