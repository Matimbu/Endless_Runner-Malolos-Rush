using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Attach to a coin GameObject (needs a Collider set to "Is Trigger").
/// Works for individual coins (coinValue = 1) or a fused multi-coin mesh (coinValue = 5, etc).
/// On pickup: adds to the player's coin total via GameManager, plays optional effects, destroys itself.
/// </summary>
[RequireComponent(typeof(Collider))]
public class CoinCollectible : MonoBehaviour
{
    [Tooltip("How many coins this pickup is worth. Use 1 for individual coins, or more if this is a fused/grouped mesh.")]
    [SerializeField] private int coinValue = 1;

    private bool collected = false;

    // 21 Nov 2026 (risky vs safe lanes): a GOLD coin is worth 3, a third bigger, tinted orange-gold, and feeds the Lakas meter a little.
    private int baseValue = -1; private Vector3 baseScale; private bool golden; private Renderer[] rends;
    private static MaterialPropertyBlock goldBlock;
    public bool IsGolden => golden;
    public void SetGolden(bool on)
    {
        if (baseValue < 0) { baseValue = coinValue; baseScale = transform.localScale; rends = GetComponentsInChildren<Renderer>(true); }
        if (on == golden) return;
        golden = on;
        coinValue = on ? baseValue * 3 : baseValue;
        transform.localScale = on ? baseScale * 1.35f : baseScale;
        if (goldBlock == null)
        {
            goldBlock = new MaterialPropertyBlock();
            goldBlock.SetColor("_BaseColor", new Color(1f, .55f, .12f, 1f));
            goldBlock.SetColor("_Color", new Color(1f, .55f, .12f, 1f));
        }
        foreach (var r in rends) if (r != null) r.SetPropertyBlock(on ? goldBlock : null);
    }
    private Transform playerTransform; // cached for Coin Magnet pull-toward logic
    private PlayerController playerController; // cached to read current run speed
    private bool magnetLocked = false; // once true, keeps chasing even if the player pulls ahead of the radius
    private CoinSpin coinSpin; // disabled while magnet-locked - its Y bob otherwise fights the magnet's pull

    // True while the Coin Magnet has latched onto this coin - RoadSpawner should not despawn it mid-pull
    public bool IsBeingPulled => magnetLocked;

    private void Reset()
    {
        // Auto-configure the collider as a trigger when this script is first added
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    private void Awake()
    {
        coinSpin = GetComponent<CoinSpin>();
    }

    private void Update()
    {
        // Coin Magnet: if active and player is within range, pull this coin toward them
        if (collected) return;
        if (PowerUpManager.Instance == null || !PowerUpManager.Instance.IsCoinMagnetActive)
        {
            if (magnetLocked && coinSpin != null) coinSpin.enabled = true; // magnet expired mid-chase - resume normal bob
            magnetLocked = false;
            return;
        }

        if (playerTransform == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                playerTransform = playerObj.transform;
                playerController = playerObj.GetComponent<PlayerController>();
            }
            else return;
        }

        float distance = Vector3.Distance(transform.position, playerTransform.position);

        // Coins behind the player get a wider latch-on radius than coins still ahead, so a
        // just-missed coin off to one side still gets caught without the magnet reaching
        // unnaturally far out in front of the player. "Behind" is relative to the player's
        // CURRENT path direction, not world Z, so this still reads correctly after a corner turn.
        Vector3 forward = playerController != null ? playerController.ForwardDirection : Vector3.forward;
        bool isBehindPlayer = Vector3.Dot(transform.position - playerTransform.position, forward) < 0f;
        float latchRadius = isBehindPlayer
            ? PowerUpManager.Instance.CoinMagnetBehindRadius
            : PowerUpManager.Instance.CoinMagnetRadius;

        // Latch on once within radius; once latched, keep chasing regardless of distance so a
        // coin that falls behind a fast/accelerating player is never abandoned mid-pull.
        if (!magnetLocked && distance <= latchRadius)
        {
            magnetLocked = true;

            // CoinSpin's bob effect resets the coin's Y position every frame, which otherwise
            // fights the magnet's pull on that same axis and keeps the coin permanently
            // hovering at spawn height - never actually reaching the player to be collected.
            if (coinSpin != null) coinSpin.enabled = false;
        }

        if (magnetLocked)
        {
            // Close the gap faster than the player can run away: chase speed is the player's
            // current forward speed plus the configured pull speed, guaranteeing catch-up.
            float playerSpeed = playerController != null ? playerController.CurrentForwardSpeed : 0f;
            float chaseSpeed = playerSpeed + PowerUpManager.Instance.CoinMagnetPullSpeed;

            // Aim at the runner's chest, not the feet, and collect on arrival instead of waiting for the physics
            // trigger. Otherwise a coin can reach the pivot, sit inside the body and never vanish.
            Vector3 target = playerTransform.position + Vector3.up * 0.9f;
            transform.position = Vector3.MoveTowards(transform.position, target, chaseSpeed * Time.deltaTime);
            if ((target - transform.position).sqrMagnitude < 0.5f * 0.5f) Collect();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (collected) return;

        // Assumes your Player object (or its CharacterController) is tagged "Player"
        // If not tagged yet, this checks for PlayerController component instead as a fallback
        if (other.CompareTag("Player") || other.GetComponent<PlayerController>() != null)
        {
            Collect();
        }
    }

    /// <summary>28 Nov (Karatig Jeepney Rush): every coin pickup, with where it was (events count their own trail coins).</summary>
    public static event System.Action<Vector3> Collected;

    private void Collect()
    {
        collected = true;
        Collected?.Invoke(transform.position);
        magnetLocked = false;

        int bonus = PowerUpManager.Instance != null && PowerUpManager.Instance.IsCobraActive
            ? PowerUpManager.Instance.CobraBonusScorePerCoin : 0;
        if (GameManager.Instance != null) GameManager.Instance.AddCoinPickup(coinValue, bonus);
        if (golden) Lakas.Add(.08f, "gold coin");   // 21 Nov: the risky lane builds the combo

        AudioManager.Play(AudioManager.Sfx.Coin);
        JuiceManager.PlayCoinPickup(transform.position);
        RunFx.Coin(transform.position, coinValue * ((PowerUpManager.Instance != null && PowerUpManager.Instance.IsDoublePeraActive) || Bilis.Active || RunMechanics.FeverActive ? 2 : 1));   // 21 Nov: sparkles + "+1" + counter bounce

        // Return to RoadSpawner's pool (the system that actually spawned this coin),
        // so it can be reused later (mobile performance) instead of destroyed.
        collected = false; // reset for next reuse

        if (RoadSpawner.Instance != null)
        {
            RoadSpawner.Instance.CollectObject(gameObject);
        }
        else
        {
            // Not spawned by RoadSpawner (e.g. hand-placed in scene for testing) —
            // nothing to return it to, so just clean it up.
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }

    /// <summary>28 Nov (coin streak / Relic Fever): every coin on the road, and whether the streak has judged it yet.</summary>
    public static readonly List<CoinCollectible> Live = new List<CoinCollectible>();
    [System.NonSerialized] public bool streakJudged;
    public bool IsCollected => collected;
    private void OnDisable() { Live.Remove(this); }

    // Called automatically by RoadSpawner / OnEnable each time this coin is reused from the pool
    private void OnEnable()
    {
        Live.Add(this); streakJudged = false;
        collected = false;
        magnetLocked = false;
        if (coinSpin != null) coinSpin.enabled = true;
    }
}