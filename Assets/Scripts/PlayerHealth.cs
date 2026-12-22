using System;
using UnityEngine;

/// <summary>
/// The player's health. Sits on the XR Origin.
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    public int maxHealth = 100;
    [Tooltip("The headset camera: where the player really stands.")]
    public Transform head;

    public int Current { get; private set; }

    public event Action Hurt;
    public event Action Died;

    /// <summary>
    /// The spot under the player's head. In VR the player can walk around the room,
    /// so this can be meters away from the XR Origin.
    /// </summary>
    public Vector3 GroundPosition =>
        new Vector3(head.position.x, transform.position.y, head.position.z);

    void Awake()
    {
        Current = maxHealth;
    }

    public void TakeDamage(int damage)
    {
        if (Current <= 0)
            return;

        Current = Mathf.Max(0, Current - damage);
        Hurt?.Invoke();

        if (Current == 0)
            Died?.Invoke();
    }
}
