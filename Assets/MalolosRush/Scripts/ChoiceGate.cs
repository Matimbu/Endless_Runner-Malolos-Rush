using UnityEngine;

/// <summary>21 Nov 2026: the BILIS / INGAT arch (see RunChoices.cs). Own file so prefabs keep the script link.</summary>
public class ChoiceGate : MonoBehaviour
{
    public enum Kind { Bilis, Ingat }
    public Kind kind;
    bool used;

    void OnEnable() { used = false; }

    void OnTriggerEnter(Collider other)
    {
        if (used || !(other.CompareTag("Player") || other.GetComponent<PlayerController>() != null)) return;
        used = true;
        if (kind == Kind.Bilis)
        {
            Bilis.Begin();
            RunFx.Shout("BILIS! x2 COINS", new Color(1f, .45f, .15f));
            RunFx.Burst(transform.position + Vector3.up * 1.5f, new Color(1f, .45f, .15f), 30);
            RunFeedback.FovPunch(8f);
            Lakas.Add(.3f, "bilis");
        }
        else
        {
            PowerUpManager.Instance?.ActivatePowerUp(PowerUpType.CrowdEvasion);
            RunFx.Shout("INGAT! MAY SHIELD", new Color(.35f, .9f, .55f));
            RunFx.Burst(transform.position + Vector3.up * 1.5f, new Color(.35f, .9f, .55f), 30);
            Lakas.Add(.2f, "ingat");
        }
        AudioManager.PlayAccent(kind == Kind.Bilis ? 1.4f : 1.1f, .55f);
    }
}
