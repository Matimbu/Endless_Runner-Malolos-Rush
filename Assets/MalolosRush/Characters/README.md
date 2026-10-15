# Malolos Rush Characters (Unity 6, URP)

Two ready-to-use characters for an endless runner: the **School_Boy** (player) and the **Guard** (chaser).

## What's inside
```
Assets/MalolosRush/Characters/
  School_Boy/School_Boy.prefab   player - Humanoid rig, Animator already set up
  Guard/Guard.prefab             chasing guard - Animator already set up
  Reference/CharacterAnimationExample.cs   OPTIONAL example script (see below)
```

## How to use them
1. Drag **School_Boy.prefab** in as the visual child of your player object, and **Guard.prefab** as the child of your guard object.
2. Leave **Apply Root Motion off**. Your own code moves the characters; the animations only pose them.
3. Your code only needs to fire these **Animator triggers** on the School_Boy's Animator:

| Trigger   | What it plays |
|-----------|---------------|
| *(none)*  | **Run** - plays by default and loops |
| `Jump`    | Jump, then goes back to Run by itself. The jump height comes from your code, not the animation. |
| `Caught`  | Stumbles backwards and falls, then **holds on the ground**. Use it when the guard catches him or he crashes. |
| `Restart` | Back to Run (for retry or continue) |

The Guard has a looping **Run** (`Guard_Run`). A head-shake "caught" animation is planned for it.

**Tip:** if your game freezes time on Game Over (`Time.timeScale = 0`), wait about 2 seconds of real time first, so the fall can play.

## The example script (optional)
`Reference/CharacterAnimationExample.cs` shows the whole flow in one small file:
- jump
- caught / crash: the boy falls, and the guard walks up and stops behind him
- the delayed Game Over

(Its Space/C/R test keys use the old `Input` class. If your project uses only the new Input System, call `Jump()`, `Caught()` and `Restart()` from your own input code instead, or delete the `Update` key checks.)

**You don't need to use it.** It is only a reference for how it works. Copy the parts you need into your own player, guard and game-manager scripts. It does not touch any other script in your project.

## For AI coding assistants (e.g. Claude Code)
To integrate: find the project's player controller and call `animator.SetTrigger("Jump")` where the jump starts, and `animator.SetTrigger("Caught")` where the run ends (obstacle hit or guard catch). The Animator is on the School_Boy prefab instance, so get it with `GetComponentInChildren<Animator>()`. Optionally, move the guard to about 1.3 m behind the player after the catch, and delay any `Time.timeScale = 0` by about 2 s. `CharacterAnimationExample.cs` is a working reference for all of this, and it doesn't need to be added to any GameObject.
