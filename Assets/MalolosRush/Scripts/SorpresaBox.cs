using UnityEngine;

/// <summary>21 Nov 2026: the sorpresa gift box (see RunChoices.cs). Own file so prefabs keep the script link.</summary>
public class SorpresaBox : MonoBehaviour
{
    Transform visual; bool opened; float phase;
    static readonly Color Gold = new Color(1f, .78f, .2f);

    void OnEnable()
    {
        opened = false; phase = Random.value * 6f;
        if (visual == null) visual = transform.Find("Visual");
        if (GetComponent<PickupShine>() == null) PickupShine.Attach(gameObject, Gold, visual, 3f);
        else GetComponent<PickupShine>().enabled = true;
    }

    void Update()
    {
        if (visual == null) return;
        float t = Time.time + phase;
        visual.localRotation = Quaternion.Euler(0f, t * 80f, 0f);
        visual.localPosition = Vector3.up * (.15f * Mathf.Sin(t * 3f));
    }

    void OnTriggerEnter(Collider other)
    {
        if (opened || !(other.CompareTag("Player") || other.GetComponent<PlayerController>() != null)) return;
        opened = true;
        var shine = GetComponent<PickupShine>(); if (shine != null) shine.enabled = false;
        Open(transform.position);
        if (RoadSpawner.Instance != null) RoadSpawner.Instance.CollectObject(gameObject); else gameObject.SetActive(false);
    }

    static void Open(Vector3 at)
    {
        var gm = GameManager.Instance;
        float roll = Random.value;
        if (roll < .35f)
        {
            gm?.AddCoinPickup(20, 0);
            RunFx.Shout("SWERTE! +20", Gold); RunFx.Burst(at, Gold, 40);
            AudioManager.PlayAccent(1.3f, .6f);
        }
        else if (roll < .45f)
        {
            gm?.AddCoinPickup(50, 0);
            RunFx.Shout("JACKPOT! +50", new Color(1f, .55f, .1f)); RunFx.Burst(at, new Color(1f, .55f, .1f), 60);
            RunFun.Fireworks(3);
            AudioManager.PlayAccent(1.5f, .7f);
        }
        else if (roll < .70f)
        {
            var pick = new[] { PowerUpType.CoinMagnet, PowerUpType.JumpBoots, PowerUpType.DoublePera, PowerUpType.CrowdEvasion };
            var type = pick[Random.Range(0, pick.Length)];
            PowerUpManager.Instance?.ActivatePowerUp(type);   // the badge fly-up and the power-up burst show what it was
            RunFx.Say("SORPRESA!", Gold);
        }
        else
        {
            gm?.AddCoinPickup(1, 0);
            RunFx.Say("WALA! +1", new Color(.75f, .82f, 1f));
            RunFx.Burst(at, new Color(.8f, .85f, .95f), 12);
            AudioManager.PlayAccent(.7f, .4f);
        }
        Lakas.Add(.25f, "sorpresa");
    }
}
