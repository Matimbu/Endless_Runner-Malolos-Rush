using UnityEngine;

/// <summary>
/// Attach to a power-up item in the world (needs a trigger Collider).
/// Set the Power Up Type in the Inspector to match which of the 5 power-ups this is.
/// Tag this prefab "PowerUp" â€” NOT "Obstacle" (PlayerController triggers instant
/// game-over on anything tagged "Obstacle").
/// </summary>
[RequireComponent(typeof(Collider))]
public class PowerUpPickup : MonoBehaviour
{
    [SerializeField] private PowerUpType powerUpType;

    private bool collected = false;
    public PowerUpType Type => powerUpType;
    void Awake()
    {
        // 8 Nov (DON: "there's an inipit used in the reels, use that model with the green plate"): the Inipit Rush pickup is the reel's
        // three-stack inipit on its banana-leaf plate (Art/Reels/Resources/ReelModels), fitted to the pickup size below
        string path = powerUpType == PowerUpType.CobraEnergyDrink ? "ReelModels/inipit_three_stack/Reel_Inipit_ThreeStack"
            : powerUpType == PowerUpType.Motorcycle ? "KalesaCore/Kalesa_Visual_v01"
            : powerUpType == PowerUpType.Ambulance ? "SingkabanParade_v01/Singkaban_Pickup" // old band pickup kept at PowerUpThemes_v01/4
            : "PowerUpThemes_v01/" + (int)powerUpType;
        var prefab = Resources.Load<GameObject>(path);
        if (prefab == null) return;
        foreach (var renderer in GetComponentsInChildren<Renderer>(true))
            if (renderer is MeshRenderer || renderer is SkinnedMeshRenderer) renderer.enabled = false;
        var visual = Instantiate(prefab, transform, false); visual.name = "Malolos_ThemedVisual";
        if (powerUpType == PowerUpType.Motorcycle) visual.transform.localScale = Vector3.one * .3f;
        if (powerUpType == PowerUpType.CobraEnergyDrink) FitInipit(visual.transform);
        // 8 Nov (DON: "make the pickups bigger, with a gold shine"): the model 1.6x (the trigger keeps its size, so no grabbing from the
        // next lane) and a sunburst in its own warm colour behind it
        visual.transform.localScale *= VisualScale;
        PickupShine.Attach(gameObject, ShineColor(powerUpType), null, ShineSize);
    }

    // 10 Nov 2026 (DON + tester: power-ups on the road too small to tell apart): 1.6 -> 2.2, shine 2.8 -> 3.6 m
    const float VisualScale = 2.2f, ShineSize = 3.6f;

    /// <summary>The reel inipit is a real-size 0.34 m plate: grow it to about 1 m across, centred, tipped a little toward the camera
    /// so the three pieces and the green leaf read from behind the runner.</summary>
    void FitInipit(Transform v)
    {
        var rends = v.GetComponentsInChildren<Renderer>(true);
        if (rends.Length == 0) return;
        v.localScale = Vector3.one; v.localPosition = Vector3.zero;
        Bounds b = rends[0].bounds; foreach (var r in rends) b.Encapsulate(r.bounds);
        float size = Mathf.Max(b.size.x, b.size.z) / Mathf.Max(transform.lossyScale.x, 1e-4f);
        float k = size > 1e-4f ? 1.05f / size : 1f;
        v.localScale = Vector3.one * k;
        Vector3 c = transform.InverseTransformPoint(b.center);
        v.localPosition = -c * k;
        v.localRotation = Quaternion.Euler(-28f, 0f, 0f) * v.localRotation;
    }

    /// <summary>8 Nov: each power-up's shine, a warm gold family taken from its HUD icon (Singkaban keeps its festive pink).</summary>
    public static Color ShineColor(PowerUpType t)
    {
        switch (t)
        {
            case PowerUpType.CoinMagnet: return new Color(1f, .82f, .28f);         // ensaymada: gold
            case PowerUpType.CobraEnergyDrink: return new Color(1f, .58f, .18f);   // inipit rush: orange gold
            case PowerUpType.Motorcycle: return new Color(1f, .7f, .22f);          // kalesa: amber
            case PowerUpType.CrowdEvasion: return new Color(1f, .72f, .5f);        // salakot: peach gold
            default: return new Color(1f, .45f, .62f);                             // Singkaban festival: pink gold
        }
    }

    private void Reset()
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    private void OnEnable()
    {
        collected = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        TryCollect(other);
    }

    // Pooled pickups may activate while already overlapping the runner. Also
    // accept colliders on the player's children, not just the tagged root.
    private void OnTriggerStay(Collider other) => TryCollect(other);

    private void TryCollect(Collider other)
    {
        if (collected || other == null || Time.timeScale <= 0f || SceneLoader.IsGameplaySuspended) return;
        var player = other.GetComponentInParent<PlayerController>();
        if (player == null || player.IsGameOver) return;
        Collect();
    }

    private void Collect()
    {
        collected = true;
        PickupShine.Burst(transform.position, ShineColor(powerUpType));   // 8 Nov: the collect flash

        if (PowerUpManager.Instance != null)
        {
            PowerUpManager.Instance.ActivatePowerUp(powerUpType);
        }
        if (GameManager.IsGuardModeEnabled && GuardController.Instance != null) GuardController.Instance.PushBack();

        // Return to RoadSpawner's pool (the system that actually spawned this),
        // not the old ObjectPooler â€” that mismatch was causing this object to be
        // destroyed while RoadSpawner still held a reference to it, risking a
        // null-reference crash next despawn pass.
        if (RoadSpawner.Instance != null)
        {
            RoadSpawner.Instance.CollectObject(gameObject);
        }
        else
        {
            // Not spawned by RoadSpawner (e.g. hand-placed in scene for testing) â€”
            // nothing to return it to, so just clean it up.
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
