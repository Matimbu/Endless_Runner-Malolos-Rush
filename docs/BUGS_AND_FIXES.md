# Malolos Rush: bugs found and fixes

A running log of bugs, what caused them and how they were fixed. Newest first.
(For now this covers the guard "caught right after Play" fixes, 20–21 Oct 2026; the full history from earlier
sessions gets added later.)

---

## 21 Oct 2026: guard catches you right after pressing Play

**What happened.** Sometimes the run ended within the first second with "caught by the guard", even though the
guard was still 2.5 m+ behind and nobody had touched anything. It only happened on some runs.

**Cause.** At the start of a run the game hitches while the scene finishes loading: one frame takes 0.15–0.33 s
instead of ~0.02 s. The Player has an extra solid BoxCollider next to its CharacterController, and Unity updates
that box's physics position a step late. After a long frame the box can sit metres behind the runner, so the guard's
catch trigger "touched" it while the real gap was still 2.5 m or more. Any touch counted as a catch.

**Fix** (`GuardController.cs`).
- A trigger touch now only counts when the real gap is under **Touch Catch Gap** (1.3 m). Phantom touches are ignored.
- During a hitch frame (longer than 0.1 s) the guard just keeps pace with the runner instead of applying a third of
  a second of catch-up in one jump. Before this, he lurched from 3.7 m to 2.5 m in a single frame.

**How it was tested.** A temporary test forced a worst-case 0.33 s hitch on the third frame. Before the fix the guard
jumped to 2.5 m. After it the gap held at 4.64 m through the hitch, the closest he got all run was 4.48 m, and the
only catch was the intended one (a second fail inside the 5 s window).

---

## 20 Oct 2026 (in v0.4.2): guard start distance was random

**What happened.** On some runs the guard started right on the runner's heels and caught them at once. On others
he started far back.

**Cause.** The start-show distance was measured from wherever the scene placed the guard on his first frame. That
reading depended on whether the player had already moved that frame: anything from 1.5 m to 9 m.

**Fix.** The guard is now placed at a fixed **Intro Gap** (5 m) on the first frame. That's head and shoulders at
the bottom of the screen, as designed.

---

## 20 Oct 2026 (in v0.4.2): guard rushes in too close after a stumble

**What happened.** After a side bump or pothole stumble the guard ran right up to the runner (about 1.1–2.5 m)
instead of coming back into view at the start-show distance. Two bumps close together felt like an instant catch.

**Cause.** The guard paced himself on the runner's *base* speed and ignored the stumble slow-down, so every stumble
made him overshoot. There was also no breather: a second fail at any point in the 5 s window was a catch.

**Fix.**
- New `PlayerController.EffectiveForwardSpeed` (stumble slow-down and boosts included); the guard paces on it.
- After a fail the guard comes back at **Stumble Gap** 4.8 m, the same view as the start of the run.
- **Fail Grace Seconds** (1.5 s): a second fail while the runner is still flashing doesn't count.
- **Min Chase Gap** (2.5 m): the chase itself never gets closer, so catching is only the second-fail rule's job.

---

## 21 Oct 2026: camera a bit lower

Not a bug, a tuning change. The camera offset went from (0, 4.4, −5.8) to **(0, 3.8, −5.8)**: same distance behind,
looking down 12° instead of 15°. The guard's start and after-fail view still shows head and shoulders at the bottom of
the screen.

## 8 Nov 2026: Pause did not pause the music; camera closer

**Bug (DON):** pressing Pause froze the game but the gameplay music kept playing. The music only paused through a time-scale
check that compared the playing clip with `AudioManager.gameplayMusic`. Fix: `AudioManager.SetMusicPaused(bool)`, called by
`GameManager.OnPauseButtonPressed` (pause) and at the end of the resume countdown (play on from the same spot). Checked in
Play mode; the main-menu path DON used was not reproduced, but the new call pauses whatever track is playing.

**Tuning:** camera offset (0, 3.8, −5.8) → **(0, 3.3, −5.1)**, look-ahead 6 → 7, look height 1.3 → 1.5, so obstacles and
vehicles fill more of the screen (DON: "boring to look at").
