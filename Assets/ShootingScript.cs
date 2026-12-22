
using UnityEngine;

public class ShootingScript : MonoBehaviour
{
    [Header("Gun Settings")]
    public Transform muzzlePoint;
    [Tooltip("Where the hand holds the gun.")]
    public Transform gripPoint;
    [Tooltip("The player's own collider, so bullets can't hit it.")]
    public Collider playerBody;
    public BulletProjectile bulletPrefab;
    public float fireCooldown = 0.2f;
    public float spawnOffset = 0.15f;

    [Header("Gun Sound")]
    public AudioSource audioSource;
    public AudioClip gunshotSound;

    private float nextFireTime;

    public void Shoot()
    {
        if (Time.time < nextFireTime)
            return;

        if (muzzlePoint == null)
        {
            Debug.LogWarning("MuzzlePoint is missing!");
            return;
        }

        if (bulletPrefab == null)
        {
            Debug.LogWarning("Bullet Prefab is missing!");
            return;
        }

        nextFireTime = Time.time + fireCooldown;

        // Create bullet in front of gun barrel
        BulletProjectile bullet = Instantiate(
            bulletPrefab,
            BulletStart(),
            muzzlePoint.rotation
        );

        // Launch the bullet forward
        bullet.Launch(
            muzzlePoint.forward,
            GetComponentsInChildren<Collider>()
        );

        if (playerBody != null)
        {
            Physics.IgnoreCollision(
                bullet.GetComponent<Collider>(),
                playerBody
            );
        }

        // Play shooting sound
        if (audioSource != null && gunshotSound != null)
        {
            audioSource.PlayOneShot(gunshotSound);
        }

        Debug.Log("Bang! Bullet fired!");
    }

    // Normally just in front of the muzzle. But the rifle is long, so a zombie that
    // is close enough to attack stands behind the muzzle, and the bullet would start
    // past it. Then the bullet starts right in front of that zombie instead.
    Vector3 BulletStart()
    {
        Vector3 start =
            muzzlePoint.position +
            muzzlePoint.forward * spawnOffset;

        if (gripPoint == null)
            return start;

        // Look from a bit behind the hand, because a ray that begins inside a zombie's
        // collider doesn't notice it
        Vector3 direction = (start - gripPoint.position).normalized;
        Vector3 origin = gripPoint.position - direction * 0.6f;
        float nearest = Vector3.Distance(origin, start);

        foreach (RaycastHit hit in Physics.RaycastAll(
            origin, direction, nearest))
        {
            if (hit.distance < nearest &&
                hit.collider.GetComponentInParent<ZombieHealth>() != null)
            {
                nearest = hit.distance;
                start = hit.point - direction * 0.3f;
            }
        }

        return start;
    }
}
