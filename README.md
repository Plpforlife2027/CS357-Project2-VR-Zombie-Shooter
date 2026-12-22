# VR Zombie Shooter

A VR target-practice game in Unity 6: grab the rifle off the ground, aim with your
hands, and take down nine zombies in a purple low-poly arena.

![The view at the start: zombies standing around the arena, with the rifle within reach on the right](docs/game.png)

*Rendered from the player's starting position in the Unity editor.*

Made for CS 357 (Project 2) at Pace University.

## How it works

- **Grab and shoot.** The rifle is an XR Interaction Toolkit grab object that
  either hand can pick up. Pulling the trigger while holding it calls
  [`ShootingScript`](Assets/ShootingScript.cs), which allows up to five shots a second.
- **Real bullets, not instant hits.** Each shot is a physics object that flies at
  25 m/s ([`BulletProjectile`](Assets/BulletProjectile.cs)). It uses continuous
  collision detection, so a fast bullet can't skip through a target between two
  physics steps, and it ignores the gun's own colliders, so you can't shoot your rifle.
- **One bullet, one hit.** A bullet can touch several colliders at once, so it
  remembers that it has already hit something. Unused bullets remove themselves
  after 3 seconds.
- **Zombies take three hits** ([`ZombieHealth`](Assets/ZombieHealth.cs)).
- **Moving around** (walking, turning and teleporting) comes from the toolkit's
  starter rig.

## Try it

No headset needed:

1. Open the project in **Unity 6000.3** (6.3 LTS).
2. Open `Assets/Scenes/VRROBOTSHOOTER.unity` and press Play.
3. Move the hands with the on-screen **XR Interaction Simulator**, grab the rifle,
   and pull the trigger.

The project is also set up for Meta Quest, through OpenXR on Android.

## What I'd do next

- Zombies that walk toward you and attack. Right now they stand still.
- A score, and new waves.
- Instructions placed in the world: the current text is drawn on the screen, which
  a headset doesn't show.

## Credits

The code linked above is mine. Models, sounds and the font come from asset packs:
3D Characters Zombie City Streets Lowpoly Pack (Lite), Brawl Arena, Low Poly Guns,
Bullets Pack by DuNguyn, FreeWeaponSFX, Battle Music Pack (demo) and BoldPixels.
Built with Unity's
[XR Interaction Toolkit](https://docs.unity3d.com/Packages/com.unity.xr.interaction.toolkit@3.3/manual/index.html)
and its samples.
