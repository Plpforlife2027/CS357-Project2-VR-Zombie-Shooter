# VR Zombie Shooter

A VR survival game in Unity 6: grab the rifle off the ground, aim with your hands,
and stop nine zombies before they reach you.

![Three zombies walk up to the player one after another. Each one stumbles when it is hit and falls after the third shot.](docs/gameplay.webp)

*Real gameplay at normal speed, seen by the player. A test script does the aiming and shooting.*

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
- **Point-blank shots count.** The rifle is long, so a zombie at arm's length stands
  behind the muzzle, and a bullet would start past it. The rifle checks along its
  barrel first, and starts the bullet in front of that zombie instead.
- **Zombies hunt you** ([`ZombieBrain`](Assets/Scripts/ZombieBrain.cs)). They wait
  until you pick up the rifle, then come one after another, walking around obstacles
  with Unity's NavMesh. They raise their arms before they hit, so stepping back in
  time makes them miss. They take three hits
  ([`ZombieHealth`](Assets/ZombieHealth.cs)), and each one makes them stumble.
- **Animated in code** ([`ZombieAnimation`](Assets/Scripts/ZombieAnimation.cs)). The
  model came without animations, so a script turns its bones to walk, attack,
  stumble and fall. Steps are tied to the distance walked: the standing foot drifts
  less than 1 cm per second.
- **Health and messages** float in front of you as part of the 3D world, because a
  headset doesn't show screen overlays. A round ends when the zombies or you are
  gone, and then starts over ([`ZombieGame`](Assets/Scripts/ZombieGame.cs)).
- **Moving around** (walking, turning and teleporting) comes from the toolkit's
  starter rig.

## Try it

No headset needed. The models and sounds come from free Unity Asset Store packs,
which I can't share here. Without them the project opens, but those objects are missing.

1. On the Asset Store, add these to your assets:
   [Guns Pack: Low Poly Guns Collection](https://assetstore.unity.com/packages/slug/192553),
   [3D Characters Zombie City Streets (Lite)](https://assetstore.unity.com/packages/slug/277409),
   [Free Pack - Bullets](https://assetstore.unity.com/packages/slug/302702),
   [Brawl/Battle Arena Freebie](https://assetstore.unity.com/packages/slug/307330),
   [Free Weapon Sound Effects](https://assetstore.unity.com/packages/slug/388474) and
   [FREE Battle Music Pack](https://assetstore.unity.com/packages/slug/54023).
2. Open the project in **Unity 6000.3** (6.3 LTS). In **Window > Package Manager >
   My Assets**, download and import each one. They land in the folders the scene
   expects.
3. If anything is pink, run **Window > Rendering > Render Pipeline Converter**.
4. Open `Assets/Scenes/VRROBOTSHOOTER.unity` and press Play.
5. Move the hands with the on-screen **XR Interaction Simulator**, grab the rifle,
   and pull the trigger.

The project is also set up for Meta Quest, through OpenXR on Android.

## What I'd do next

- Tune the difficulty with real players. So far, only test scripts have played it.
- A score, and new waves.
- Zombie sounds.

## Credits

The code linked above is mine. Models and sounds come from the packs listed under
"Try it". The font is [BoldPixels](https://yukipixels.itch.io/boldpixels) by Yūki,
under [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/).
Built with Unity's
[XR Interaction Toolkit](https://docs.unity3d.com/Packages/com.unity.xr.interaction.toolkit@3.3/manual/index.html)
and its samples.
