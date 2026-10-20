# Motorcycle riding — quick start

Import `Malolos_Motorcycle_SkinSwap_Rig_URP.unitypackage`. Package root: `Assets/MalolosRush/MotorcycleSkinSwapStyle03`.

1. Drag `Prefabs/SchoolBoy_AutoFit_Riding_Demo.prefab` into a scene and press Play to view the supplied fit.
2. For game integration use `Motorcycle_Empty_SkinSwap_Rig.prefab` under the moving player root. Keep the player's collider and controller on that root.
3. Assign the normal player visual parent to the bike's **Return Mount**, outside the bike.
4. In the bike Inspector assign a visual prefab, click **Prepare skin copy**, choose a fit profile and **Swap to prepared skin**. Restore the preview before saving. The supplied `School_Boy_RideSkin.prefab` is already prepared.
5. New proportions or shoes: duplicate `Profiles/SchoolBoy_Default.asset`, preview, adjust and save. New geometry/skeleton: bake that binding once again.

```csharp
using MalolosRush.Riding.SkinSwap;

// Existing player visual: baked binding on its root.
bikeRig.returnMount = normalPlayerVisualMount;
if (!bikeRig.AttachSkin(currentSkinBinding, selectedFitProfile))
    Debug.LogError(bikeRig.LastError);

// While riding, replace it with a prepared visual prefab.
if (bikeRig.SwapSkin(selectedPreparedPrefab, selectedFitProfile))
{
    currentSkinBinding = bikeRig.skin;
    playerAnimator = currentSkinBinding.animator;
}

// End effect before hiding the motorcycle.
bikeRig.ExitRide();
bikeRig.gameObject.SetActive(false);
```

The selected visual returns to its saved normal parent and its Animator is re-enabled if it was enabled before riding. Existing hidden old visuals remain your skin manager's responsibility; the rig only destroys prefab instances that it owns.

Use `RiderVisualLean.SetSteer(-1..1)` for restrained riding lean. For a scrolling world, feed travelled metres to `MotorcycleWheelMotion.ApplyDistance()` instead of relying on world movement. These are visual controls; they do not implement lane movement or effect duration.

Humanoid and Mixamo rigs auto-map. Other skeletons need manual bone fields before **Auto-map and bake this skin**. Each real new skin still needs a quick pose check. Full details, evidence and design preferences are in `README.md`.
