# Gameplay runner — 29 October 2026

DON requests matching the original Mixamo student's model size and fixing awkward feet/sliding. He additionally requested slightly faster **forward movement**, explicitly clarified rather than animation-only speed. Target: +8%, from 18–38 to 19.44–41.04 world units/s at the same distance ramp.

Claude Code is currently working on the cutscene. Codex's scope is gameplay runner presentation and forward pace only. Preserve shared source clips, School_Boy.controller, cutscene code/timing, scene hand edits, player saves and all unrelated changes. Implementation and isolated Editor validation are complete. Full gameplay feel/on-device confirmation remains pending; no Play-mode transition was initiated for these checks.

Measured: original student 1.4608 m tall; male outfit models 1.410–1.435 m, with shorter legs and different strides. The default student's baked riding-facing vector points sideways and must not be used as animated Humanoid forward. Run was fixed at 1x at every forward speed. Some outfits' baked shoe contact samples penetrate the root ground plane by up to 9 cm during a run.

## Installed

- `PlayerController.forwardPaceMultiplier = 1.08` multiplies the authored 18/38 speeds once in Awake, preserving the distance ramp and reset/revive behavior. Keep the serialized base speeds at 18/38 to avoid applying the increase twice.
- `Resources/GameplayRunner.controller` separately copies the current source controller, retaining clip references and all action speeds/transitions. Only Run enables foot IK and uses the new `RunCadence` float (default 1). The shared source controller and FBX imports are unchanged. Future changes to gameplay state structure should also update this separate controller.
- `GameplayRunnerAnimation` fits a new gameplay visual once and adjusts Run cadence by forward speed and Humanoid proportions. Base student cadence is 1.188 at 19.44 units/s; shorter-legged male outfits are about 1.41–1.58. Cadence caps at 2.2 for the exaggerated arcade world speeds; this reduces visible sliding without making a claim of physically exact planted-foot matching at 41 units/s.
- `SkinDefinition.runningScaleMultiplier` and `runningGroundOffset` are calibrated for nine prepared skins. Bind-pose geometry matches the original student's 1.4608 m height within 0.2 mm. Shoe contact clearance with foot IK is 5–6.5 mm above the local ground plane over a sampled run cycle. These fields are applied by gameplay only; menu previews and cutscene prefabs retain their authored scale.
- `PlayerSkinController` chooses the separate controller for normal gameplay, keeps explicit custom-controller overrides, corrects animated Humanoid facing to +Z, and fits candidates before riding attachment. Failed riding attachment leaves the previous cadence target intact. Existing Kalesa fitting restores the fitted running scale, position and rotation on exit.

## Validation and boundaries

`Tools > Malolos Rush > Validation > Gameplay Runner Animation` runs `RunnerAnimationValidation.Validate()` in an isolated preview scene. Latest report: `docs/RUNNER_ANIMATION_VALIDATION_2026-10-29.txt`.

All nine prepared skins passed height, 128-sample foot clearance, facing, stationary local root, boosted cadence and Kalesa attach/pose/exit-transform restoration checks. Start/top forward speeds and original Jump/Slide/Caught clips and speeds passed. Unity compiled successfully; targeted Git whitespace checks passed. No scene was saved and no PlayerPrefs/purchase/equip operation was used. The open GamePlay scene remains dirty; preserve it. Existing unrelated code changes, including Claude's work, were retained. No commit or APK build.
