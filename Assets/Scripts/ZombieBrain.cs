using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Decides what a zombie does: wait, walk to the player, attack or fall over.
/// </summary>
[RequireComponent(typeof(NavMeshAgent), typeof(ZombieHealth), typeof(ZombieAnimation))]
public class ZombieBrain : MonoBehaviour
{
    public enum State { Waiting, Chasing, Attacking, Dead }

    [Header("Walking")]
    public float walkSpeed = 0.8f;
    [Tooltip("Each zombie is up to this much faster or slower (0.2 = 20%).")]
    public float speedVariation = 0.2f;

    [Header("Attack")]
    public float attackRange = 1.6f;
    public int attackDamage = 20;
    [Tooltip("Seconds between raising the arms and the hit: the time to step back.")]
    public float windUp = 0.7f;
    public float attackLength = 1.6f;

    [Header("When hit")]
    public float stumbleSeconds = 0.5f;

    private const float RepathEvery = 0.25f;
    private const float TurnSpeed = 240f;
    private const float BodyStaysFor = 2.5f;

    private NavMeshAgent agent;
    private ZombieHealth health;
    private ZombieAnimation body;
    private PlayerHealth player;
    private float startsAt;
    private float stumblesUntil;
    private float nextRepath;
    private float attackTime;
    private bool hasStruck;

    public State Current { get; private set; } = State.Waiting;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        health = GetComponent<ZombieHealth>();
        body = GetComponent<ZombieAnimation>();

        agent.speed = walkSpeed * Random.Range(1f - speedVariation, 1f + speedVariation);
        agent.stoppingDistance = attackRange * 0.8f;
        health.Hit += Stumble;
        health.Died += FallOver;
    }

    /// <summary>Go after the player, once the delay (in seconds) is over.</summary>
    public void Chase(PlayerHealth target, float delay)
    {
        if (Current == State.Dead)
            return;

        player = target;
        startsAt = Time.time + delay;
    }

    /// <summary>Stand still again, for example when the game is over.</summary>
    public void Stop()
    {
        if (Current == State.Dead)
            return;

        player = null;
        Current = State.Waiting;
        body.AttackProgress = 0f;
        agent.ResetPath();
    }

    void Update()
    {
        body.Speed = Current == State.Dead ? 0f : agent.velocity.magnitude;

        if (Time.time < stumblesUntil)
            return;

        if (Current == State.Waiting && player != null && Time.time >= startsAt)
            Current = State.Chasing;

        if (Current == State.Chasing)
            UpdateChase();
        else if (Current == State.Attacking)
            UpdateAttack();
    }

    void UpdateChase()
    {
        if (DistanceToPlayer() <= attackRange)
        {
            Current = State.Attacking;
            attackTime = 0f;
            hasStruck = false;
            agent.ResetPath();
            return;
        }

        // Finding a path costs time, so do it a few times a second, not every frame
        if (Time.time >= nextRepath)
        {
            nextRepath = Time.time + RepathEvery;
            agent.SetDestination(player.GroundPosition);
        }
    }

    void UpdateAttack()
    {
        attackTime += Time.deltaTime;
        body.AttackProgress = AttackPose(attackTime);
        FacePlayer();

        if (!hasStruck && attackTime >= windUp)
        {
            hasStruck = true;

            // Stepping back during the wind-up makes the attack miss
            if (DistanceToPlayer() <= attackRange)
                player.TakeDamage(attackDamage);
        }

        // The player may be gone if that hit ended the game
        if (Current == State.Attacking && attackTime >= attackLength)
        {
            body.AttackProgress = 0f;
            Current = State.Chasing;
        }
    }

    /// <summary>0 to 1 while the arms go up, 1 to 2 as they come down, then back to 0.</summary>
    float AttackPose(float time)
    {
        const float strike = 0.15f;

        float raise = windUp - strike;
        if (time < raise)
            return Mathf.SmoothStep(0f, 1f, time / raise);
        if (time < windUp)
            return 1f + (time - raise) / strike;

        return Mathf.SmoothStep(2f, 3f, (time - windUp) / (attackLength - windUp));
    }

    float DistanceToPlayer()
    {
        Vector3 offset = player.GroundPosition - transform.position;
        offset.y = 0f;
        return offset.magnitude;
    }

    void FacePlayer()
    {
        Vector3 direction = player.GroundPosition - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.01f)
            return;

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            Quaternion.LookRotation(direction),
            TurnSpeed * Time.deltaTime);
    }

    /// <summary>A hit stops the zombie for a moment, and also stops its attack.</summary>
    void Stumble()
    {
        stumblesUntil = Time.time + stumbleSeconds;
        body.Stumble(stumbleSeconds);
        body.AttackProgress = 0f;
        agent.ResetPath();
        agent.velocity = Vector3.zero;
        nextRepath = 0f;

        // Shooting a zombie that still waits wakes it up
        if (player != null)
            Current = State.Chasing;
    }

    void FallOver()
    {
        Current = State.Dead;
        agent.enabled = false;

        // Later bullets fly over the body
        foreach (Collider part in GetComponentsInChildren<Collider>())
            part.enabled = false;

        body.FallOver();
        Destroy(gameObject, BodyStaysFor);
    }
}
