#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using MalolosRush.Riding.SkinSwap;

public class MotorcycleIntegrationChecks : MonoBehaviour
{
    public PlayerController player;
    public PowerUpManager manager;
    public GameObject pickupPrefab;
    public SkinDefinition guardTest;
    public string outputDirectory;
    PlayerSkinController skins;
    MotorcycleRideController ride;
    CharacterController capsule;
    List<string> report = new List<string>();
    float maximumContactError;
    bool finished, hadSelection;
    string originalSelection;
    int originalCoins;

    void Start()
    {
        hadSelection = PlayerPrefs.HasKey("EquippedSkin");
        originalSelection = SkinShop.GetEquippedId();
        originalCoins = SkinShop.GetCoins();
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        var steps = Steps();
        while (true)
        {
            bool next; object value;
            try { next = steps.MoveNext(); value = next ? steps.Current : null; }
            catch (Exception e) { Finish(false, e.ToString()); yield break; }
            if (!next) break;
            yield return value;
        }
        Finish(true, "All motorcycle gameplay integration checks passed.");
    }

    void Require(bool condition, string message)
    { if (!condition) throw new Exception(message); }
    void Contact()
    {
        maximumContactError = Mathf.Max(maximumContactError, ride.bikeRig.MaxContactError);
        Require(ride.IsRiding && ride.bikeRig.MaxContactError < .02f, "Riding contacts exceed 20 mm");
    }
    GameObject SpawnPickup()
    {
        var pickup = Instantiate(pickupPrefab, player.transform.position + player.ForwardDirection * 2 + Vector3.up, Quaternion.LookRotation(player.ForwardDirection));
        var body = pickup.AddComponent<Rigidbody>(); body.isKinematic = true; body.useGravity = false;
        return pickup;
    }

    IEnumerator Steps()
    {
        yield return null; yield return null;
        skins = player.GetComponent<PlayerSkinController>();
        ride = player.GetComponent<MotorcycleRideController>();
        capsule = player.GetComponent<CharacterController>();
        float height = capsule.height, radius = capsule.radius;
        var controller = skins.runningController;
        Require(skins.CurrentBinding.animator.avatar.isHuman, "Student running avatar is not Humanoid");
        Require(!ride.IsRiding && !ride.bikeRig.gameObject.activeSelf, "Bike visible before collection");

        var trigger = SpawnPickup().GetComponent<Collider>();
        Vector3 triggerPosition = trigger.transform.position;
        float timeout = Time.realtimeSinceStartup + 4;
        while (!manager.IsMotorcycleActive && Time.realtimeSinceStartup < timeout)
        {
            if (trigger != null) Require(Vector3.Distance(trigger.transform.position, triggerPosition) < .0001f, "Hover moved pickup trigger");
            yield return null;
        }
        Require(manager.IsMotorcycleActive && ride.IsRiding && player.IsInvincible, "Physics pickup did not start riding");
        Require(Mathf.Abs(player.ActiveSpeedMultiplier - 1.6f) < .001f, "Motorcycle speed boost wrong");
        Require(!skins.CurrentBinding.animator.enabled, "Animator fights seated pose");
        Contact(); Snapshot("Student_Riding");
        report.Add("Actual CharacterController/trigger collection starts the selected Student, bike, 1.6x speed and invincibility; pickup trigger remains stationary.");

        Vector3 before = player.transform.position;
        Quaternion wheel = ride.bikeRig.GetComponent<MotorcycleWheelMotion>().frontWheel.localRotation;
        player.SendMessage("ChangeLane", 1, SendMessageOptions.RequireReceiver);
        float end = Time.time + .35f;
        float peakLean = 0;
        while (Time.time < end)
        {
            Contact();
            peakLean = Mathf.Max(peakLean, Quaternion.Angle(Quaternion.identity, ride.bikeRig.transform.Find("LeanVisual").localRotation));
            yield return null;
        }
        Require(player.CurrentLaneIndex == 2 && Vector3.Dot(player.transform.position - before, player.RightDirection) > 2, "Lane input stopped while mounted");
        Require(Quaternion.Angle(wheel, ride.bikeRig.GetComponent<MotorcycleWheelMotion>().frontWheel.localRotation) > 1, "Wheels do not rotate");
        Require(peakLean > .1f, "Lane change does not lean (peak " + peakLean + " degrees)");
        Require(Vector3.Dot(player.transform.position - before, player.ForwardDirection) > 4, "Forward movement stopped");
        report.Add("Existing lane-input method and forward movement remain active; wheel rotation and shared rider/bike lean respond to movement.");

        float remaining = manager.GetRemainingDuration(PowerUpType.Motorcycle);
        Time.timeScale = 0;
        yield return new WaitForSecondsRealtime(.12f);
        Require(Mathf.Abs(manager.GetRemainingDuration(PowerUpType.Motorcycle) - remaining) < .002f, "Pause consumed timer");
        Time.timeScale = 1;
        int objects = player.GetComponentsInChildren<BikeRiderRig>(true).Length;
        SpawnPickup();
        end = Time.time + .25f;
        while (Time.time < end) { Contact(); yield return null; }
        Require(manager.GetRemainingDuration(PowerUpType.Motorcycle) > remaining, "Recollection did not refresh timer");
        Require(player.GetComponentsInChildren<BikeRiderRig>(true).Length == objects, "Recollection spawned duplicate bike");
        report.Add("Pause preserves duration; a second physics pickup refreshes the timer without duplicating the bike.");

        Require(SkinShop.TryEquip(guardTest), "Guard test skin cannot be selected");
        yield return null; yield return null;
        Require(skins.CurrentDefinition == guardTest && skins.CurrentBinding.animator == player.CharacterAnimator, "Shop selection did not swap active visual references");
        Contact(); Snapshot("Guard_Riding");
        player.TurnAtCorner(90, new Vector3(player.transform.position.x, 0, player.transform.position.z));
        yield return null; Contact();
        Require(Vector3.Dot(ride.bikeRig.transform.forward, player.ForwardDirection) > .99f, "Bike does not follow route turn");
        Require(capsule.height == height && capsule.radius == radius, "Skin/bike swap altered player capsule");
        report.Add("Actual recovered Guard skin swaps while riding via the shop equip event, retains contacts across a 90-degree route turn, and keeps the player capsule unchanged. Guard is a test asset, not a new shop offering.");

        Require(SkinShop.TryEquip(skins.defaultSkin), "Student could not be restored while mounted");
        yield return null; Contact();
        var invalid = ScriptableObject.CreateInstance<SkinDefinition>();
        invalid.skinId = "_InvalidTest"; invalid.ownedByDefault = true;
        var current = skins.CurrentBinding;
        Require(!skins.TryApplySkin(invalid) && skins.CurrentBinding == current && ride.IsRiding, "Invalid skin replaced active rider");
        Destroy(invalid);

        Field(manager, "motorcycleDuration", .35f);
        Field(manager, "cobraDuration", 2f);
        manager.ActivatePowerUp(PowerUpType.CobraEnergyDrink);
        manager.ActivatePowerUp(PowerUpType.Motorcycle);
        timeout = Time.realtimeSinceStartup + 10;
        while (manager.IsMotorcycleActive && Time.realtimeSinceStartup < timeout) yield return null;
        Require(!manager.IsMotorcycleActive && !ride.IsRiding && !ride.bikeRig.gameObject.activeSelf, "Natural expiry did not hide motorcycle");
        Require(!player.IsInvincible && manager.IsCobraActive && Mathf.Abs(player.ActiveSpeedMultiplier - 1.4f) < .001f, "Expiry did not retain remaining energy effect correctly");
        Require(skins.CurrentBinding.transform.parent == skins.visualMount && skins.CurrentBinding.gameObject.activeInHierarchy, "Returned player hidden with bike");
        Require(player.CharacterAnimator.enabled && player.CharacterAnimator.runtimeAnimatorController == controller, "Running Animator not restored");
        yield return new WaitForSeconds(.2f);
        Require(player.CharacterAnimator.GetCurrentAnimatorStateInfo(0).IsName("Run"), "Player did not return to Run state");
        Snapshot("Student_Returned_To_Run");
        timeout = Time.realtimeSinceStartup + 10;
        while (manager.IsCobraActive && Time.realtimeSinceStartup < timeout) yield return null;
        Require(!manager.IsCobraActive && Mathf.Abs(player.ActiveSpeedMultiplier - 1f) < .001f, "Last boost stuck after expiry");
        report.Add("Natural expiry returns the selected visual to running with its original controller. Motorcycle expiry retains a still-active 1.4x energy boost; final expiry restores 1x speed and removes invincibility.");

        Require(SkinShop.TryEquip(guardTest), "Guard could not be selected while running");
        manager.ActivatePowerUp(PowerUpType.Motorcycle);
        yield return null; Contact();
        timeout = Time.realtimeSinceStartup + 10;
        while (manager.IsMotorcycleActive && Time.realtimeSinceStartup < timeout) yield return null;
        yield return new WaitForSeconds(.2f);
        Require(skins.CurrentDefinition == guardTest && skins.CurrentBinding.transform.parent == skins.visualMount && player.CharacterAnimator.enabled, "Guard did not return from bike");
        Require(player.CharacterAnimator.GetCurrentAnimatorStateInfo(0).IsName("Run"), "Guard test avatar does not retarget running animation");
        Snapshot("Guard_Returned_To_Run");
        report.Add("The second real rig also mounts from running and naturally returns to the running animation; no manual limb posing is needed.");

        manager.ActivatePowerUp(PowerUpType.Motorcycle);
        player.StopForCatch();
        yield return null; yield return null;
        Require(!ride.IsRiding && !manager.IsMotorcycleActive && !player.IsInvincible && player.CharacterAnimator.enabled, "Game-over cleanup left a mounted/disabled player");
        Require(Mathf.Abs(player.ActiveSpeedMultiplier - 1f) < .001f, "Game-over left a boost active");
        report.Add("Catch/game-over clears riding before the fall animation and clears active speed/shield effects.");
        Require(SkinShop.GetCoins() == originalCoins, "Validation changed coin balance");
    }

    static void Field(object target, string name, object value)
    { target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value); }

    void Snapshot(string name)
    {
        Directory.CreateDirectory(outputDirectory);
        using (var writer = new StreamWriter(Path.Combine(outputDirectory, name + ".obj")))
        {
            int start = 1;
            foreach (var renderer in player.GetComponentsInChildren<Renderer>())
            {
                var skin = renderer as SkinnedMeshRenderer;
                var filter = renderer.GetComponent<MeshFilter>();
                var mesh = skin != null ? skin.sharedMesh : filter != null ? filter.sharedMesh : null;
                if (mesh == null || !renderer.enabled) continue;
                var matrices = skin != null ? new Matrix4x4[skin.bones.Length] : null;
                if (skin != null) for (int i = 0; i < matrices.Length; i++) matrices[i] = skin.bones[i].localToWorldMatrix * mesh.bindposes[i];
                writer.WriteLine("o " + (skin != null ? "Rider" : "Bike") + "_" + renderer.name);
                var vertices = mesh.vertices; var weights = skin != null ? mesh.boneWeights : null;
                for (int i = 0; i < vertices.Length; i++)
                {
                    var v = vertices[i]; Vector3 world;
                    if (skin != null)
                    {
                        var w = weights[i];
                        world = matrices[w.boneIndex0].MultiplyPoint3x4(v) * w.weight0 + matrices[w.boneIndex1].MultiplyPoint3x4(v) * w.weight1 + matrices[w.boneIndex2].MultiplyPoint3x4(v) * w.weight2 + matrices[w.boneIndex3].MultiplyPoint3x4(v) * w.weight3;
                    }
                    else world = renderer.transform.TransformPoint(v);
                    v = player.transform.InverseTransformPoint(world);
                    writer.WriteLine(FormattableString.Invariant($"v {-v.x:R} {-v.z:R} {v.y:R}"));
                }
                foreach (var uv in mesh.uv) writer.WriteLine(FormattableString.Invariant($"vt {uv.x:R} {uv.y:R}"));
                var triangles = mesh.triangles;
                for (int i = 0; i < triangles.Length; i += 3)
                { int a = start + triangles[i], b = start + triangles[i+1], c = start + triangles[i+2]; writer.WriteLine($"f {a}/{a} {c}/{c} {b}/{b}"); }
                start += vertices.Length;
            }
        }
    }

    void RestorePreferences()
    {
        if (hadSelection) PlayerPrefs.SetString("EquippedSkin", originalSelection);
        else PlayerPrefs.DeleteKey("EquippedSkin");
        PlayerPrefs.Save();
        Time.timeScale = 1;
    }
    void Finish(bool success, string message)
    {
        if (finished) return; finished = true; RestorePreferences();
        report.Add(message);
        report.Add("Maximum virtual contact error: " + (maximumContactError*1000).ToString("F3") + " mm. Original equipped save key restored; coin bank unchanged.");
        Directory.CreateDirectory(outputDirectory);
        File.WriteAllLines(Path.Combine(outputDirectory, "Gameplay_Validation.txt"), report);
        if (success) Debug.Log("MOTORCYCLE_GAMEPLAY_VERIFIED"); else Debug.LogError(message);
        // Final runtime imports do not retain CPU-readable mesh copies.
        foreach (string path in new[]{"Assets/MalolosRush/Art/Characters/Skins/Outfits/Default/Male/Models/School_Boy_Rounded_Humanoid.fbx", "Assets/MalolosRush/Art/PowerUps/MotorcycleGameplay/Models/Guard_Recovered.fbx", "Assets/MalolosRush/Art/PowerUps/MotorcycleSkins/Models/Motorcycle_Body.fbx", "Assets/MalolosRush/Art/PowerUps/MotorcycleSkins/Models/Motorcycle_FrontWheel.fbx", "Assets/MalolosRush/Art/PowerUps/MotorcycleSkins/Models/Motorcycle_RearWheel.fbx"})
        { var importer = (ModelImporter)AssetImporter.GetAtPath(path); importer.isReadable = false; importer.SaveAndReimport(); }
        EditorApplication.Exit(success ? 0 : 1);
    }
}
#endif
