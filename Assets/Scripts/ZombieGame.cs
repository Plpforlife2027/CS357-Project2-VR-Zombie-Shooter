using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Runs a round: starts when the rifle is picked up, ends when the zombies or the
/// player are gone, and then loads the scene again.
/// </summary>
public class ZombieGame : MonoBehaviour
{
    public XRGrabInteractable rifle;
    public PlayerHealth player;
    public PlayerHud hud;
    [Tooltip("The nearest zombie comes first, and the next one this much later.")]
    public float secondsBetweenZombies = 3.5f;
    public float secondsBeforeRestart = 6f;

    private ZombieBrain[] zombies;

    public int ZombiesLeft { get; private set; }
    public bool Started { get; private set; }
    public bool Over { get; private set; }

    void Awake()
    {
        zombies = FindObjectsByType<ZombieBrain>(FindObjectsSortMode.None);
        ZombiesLeft = zombies.Length;

        foreach (ZombieBrain zombie in zombies)
            zombie.GetComponent<ZombieHealth>().Died += OnZombieDied;

        player.Hurt += OnPlayerHurt;
        player.Died += OnPlayerDied;
    }

    void OnEnable() => rifle.selectEntered.AddListener(OnRifleGrabbed);
    void OnDisable() => rifle.selectEntered.RemoveListener(OnRifleGrabbed);

    void Start()
    {
        ShowStatus();
        hud.ShowMessage("GRAB THE RIFLE TO START");

        if (!DesktopPlayer.HeadsetFound)
            gameObject.AddComponent<DesktopPlayer>().Begin(rifle, player.head, hud.font);
    }

    void OnRifleGrabbed(SelectEnterEventArgs args)
    {
        if (Started)
            return;

        Started = true;
        hud.ShowMessage("");

        ZombieBrain[] nearestFirst = zombies
            .Where(zombie => zombie != null)
            .OrderBy(zombie => Vector3.Distance(zombie.transform.position, player.GroundPosition))
            .ToArray();
        for (int i = 0; i < nearestFirst.Length; i++)
            nearestFirst[i].Chase(player, i * secondsBetweenZombies);
    }

    void OnZombieDied()
    {
        ZombiesLeft--;
        ShowStatus();

        if (ZombiesLeft == 0)
            EndRound("YOU SURVIVED!");
    }

    void OnPlayerHurt()
    {
        ShowStatus();
        hud.FlashRed();
    }

    void OnPlayerDied() => EndRound("THE ZOMBIES GOT YOU");

    void ShowStatus() => hud.ShowStatus(player.Current, ZombiesLeft);

    void EndRound(string message)
    {
        if (Over)
            return;

        Over = true;
        hud.ShowMessage(message);
        foreach (ZombieBrain zombie in zombies)
        {
            // Fallen zombies may already be removed
            if (zombie != null)
                zombie.Stop();
        }

        StartCoroutine(Restart());
    }

    IEnumerator Restart()
    {
        yield return new WaitForSeconds(secondsBeforeRestart);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
