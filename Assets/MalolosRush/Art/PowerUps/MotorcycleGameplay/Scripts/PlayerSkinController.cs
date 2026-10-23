using UnityEngine;
using MalolosRush.Riding.SkinSwap;

[DefaultExecutionOrder(-50)]
public class PlayerSkinController : MonoBehaviour
{
    public Transform visualMount;
    public RiderSkinBinding initialSkin;
    public SkinDefinition defaultSkin;
    public SkinCatalog skinCatalog;
    [HideInInspector] public SkinDefinition[] availableSkins;
    public System.Collections.Generic.IReadOnlyList<SkinDefinition> CatalogSkins =>
        skinCatalog != null ? skinCatalog.skins : availableSkins;
    public RuntimeAnimatorController runningController;
    public RiderSkinBinding CurrentBinding { get; private set; }
    public SkinDefinition CurrentDefinition { get; private set; }
    public string LastError { get; private set; }

    PlayerController player;
    MotorcycleRideController ride;
    GameObject activeHeadwear;

    void Awake()
    {
        player = GetComponent<PlayerController>();
        ride = GetComponent<MotorcycleRideController>();
        CurrentBinding = initialSkin;
        CurrentDefinition = defaultSkin;
        if (CurrentBinding != null) player.SetCharacterAnimator(CurrentBinding.animator);
    }

    void OnEnable()
    {
        SkinShop.EquippedChanged += Equipped;
        HeadwearSelection.Changed += ApplyHeadwear;
    }
    void OnDisable()
    {
        SkinShop.EquippedChanged -= Equipped;
        HeadwearSelection.Changed -= ApplyHeadwear;
    }

    void Start()
    {
        string selectedId = SkinShop.GetEquippedId();
        if (CatalogSkins == null) { ApplyHeadwear(); return; }
        foreach (var skin in CatalogSkins)
            if (skin != null && skin.skinId == selectedId)
            { Equipped(skin); return; }
    }

    void Equipped(SkinDefinition selected)
    {
        if (selected == null) selected = defaultSkin;
        if (selected == CurrentDefinition) { ApplyHeadwear(); return; }
        if (!TryApplySkin(selected)) Debug.LogWarning(LastError, this);
    }

    public bool TryApplySkin(SkinDefinition selected)
    {
        LastError = null;
        if (selected == null || !SkinShop.IsOwned(selected))
        { LastError = "Skin is missing or not owned."; return false; }
        if (selected.visualPrefab == null)
        { LastError = selected.displayName + " has no character model yet; the current visual remains active."; return false; }
        var prefabBinding = selected.visualPrefab.GetComponent<RiderSkinBinding>();
        string error;
        if (prefabBinding == null || !prefabBinding.IsBaked || !prefabBinding.Validate(out error))
        { LastError = "Prepare and bake this visual skin before equipping it."; return false; }
        if (ride != null && ride.IsRiding && selected.motorcycleFit == null)
        { LastError = "A riding skin needs its fit profile."; return false; }

        var candidate = Instantiate(selected.visualPrefab, visualMount, false);
        candidate.SetActive(true);
        var binding = candidate.GetComponent<RiderSkinBinding>();
        candidate.transform.localRotation = Quaternion.FromToRotation(binding.modelForward, Vector3.forward);
        if (binding.animator != null)
        {
            binding.animator.runtimeAnimatorController = selected.animatorController != null
                ? selected.animatorController : runningController;
            binding.animator.applyRootMotion = false;
        }
        if (ride != null && ride.IsRiding && !ride.TryAttachSkin(binding, selected.motorcycleFit))
        { Destroy(candidate); LastError = ride.LastError; return false; }

        var previous = CurrentBinding;
        CurrentBinding = binding;
        CurrentDefinition = selected;
        player.SetCharacterAnimator(binding.animator);
        if (previous != null && previous != binding)
        { previous.gameObject.SetActive(false); Destroy(previous.gameObject); }
        ApplyHeadwear();
        return true;
    }

    void ApplyHeadwear()
    {
        if (activeHeadwear != null) Destroy(activeHeadwear);
        activeHeadwear = null;
        if (CurrentBinding == null || CurrentBinding.head == null || CurrentDefinition == null || skinCatalog == null) return;
        if (!HeadwearSelection.Supports(CurrentDefinition.skinId) || !HeadwearSelection.IsFlowersEquipped) return;
        if (skinCatalog.singkabanFloralHeadwear == null) return;
        activeHeadwear = Instantiate(skinCatalog.singkabanFloralHeadwear, CurrentBinding.head, false);
        activeHeadwear.name = "Equipped_Singkaban_Flowers";
        activeHeadwear.transform.localPosition = Vector3.zero;
        activeHeadwear.transform.localRotation = Quaternion.identity;
        activeHeadwear.transform.localScale = Vector3.one;
    }
}

