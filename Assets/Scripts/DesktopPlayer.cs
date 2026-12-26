using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Management;

/// <summary>
/// Lets you play with a keyboard and mouse when there is no headset. It takes
/// over the VR rig: the camera becomes your head, and one hand holds the rifle.
/// </summary>
public sealed class DesktopPlayer : MonoBehaviour
{
    private const float WalkSpeed = 2.5f, Turn = 0.1f, EyeHeight = 1.65f, Reach = 2.5f;

    // How far you can step past the ground that zombies walk on, so you can't hide from them.
    private const float PastZombieGround = 0.4f;

    // Aiming at something closer than this would turn the long rifle sideways.
    private const float NearestAim = 4f, FarthestAim = 40f;

    private static readonly Vector3 GripPlace = new(0.28f, -0.3f, 0.75f);
    private const float RifleSize = 0.5f; // At full size it hides half the screen.

    private const string Key = "<color=#FFFFFF>";
    private const string Controls =
        Key + "WASD</color>  WALK\n" + Key + "MOUSE</color>  LOOK AND AIM\n"
        + Key + "LEFT BUTTON</color>  PICK UP THE RIFLE, THEN SHOOT\n"
        + Key + "STEP BACK</color>  WHEN A ZOMBIE RAISES ITS ARMS";

    private static bool introduced; // The controls open by themselves only before the first round.

    private XRGrabInteractable rifle;
    private ShootingScript gun;
    private Transform head, rig;
    private CharacterController body;
    private DesktopHand hand;
    private GameObject panel, crosshair;
    private Text panelText;
    private float yaw, pitch;
    private bool triggerReady, paused;

    public static bool HeadsetFound
    {
        get
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return true;
#else
            XRGeneralSettings settings = XRGeneralSettings.Instance;
            return settings != null && settings.Manager != null && settings.Manager.activeLoader != null;
#endif
        }
    }

    public void Begin(XRGrabInteractable rifle, Transform head, Font font)
    {
        (this.rifle, this.head) = (rifle, head);
        gun = rifle.GetComponent<ShootingScript>();
        TakeOverRig();
        hand = new GameObject("Desktop Hand").AddComponent<DesktopHand>();
        hand.transform.SetParent(head, false);
        hand.transform.localPosition = GripPlace;
        CreateScreen(font);
        FindAnyObjectByType<WorldInstructionPanel>().Hide(); // The controls say the same
        SetPaused(!introduced);
        introduced = true;
    }

    private void TakeOverRig()
    {
        Transform offset = head.parent;
        rig = offset.parent;
        foreach (Transform part in offset)
            if (part != head)
                part.gameObject.SetActive(false); // The VR hands
        foreach (Transform part in rig)
            if (part != offset)
                part.gameObject.SetActive(false); // Walking and turning with thumbsticks
        foreach (MonoBehaviour script in rig.GetComponents<MonoBehaviour>())
            if (script is not PlayerHealth)
                script.enabled = false;
        if (head.TryGetComponent(out TrackedPoseDriver tracking))
            tracking.enabled = false;

        offset.localPosition = Vector3.zero;
        head.localPosition = Vector3.up * EyeHeight;
        head.GetComponent<Camera>().fieldOfView = 65f;
        yaw = rig.eulerAngles.y;

        body = rig.GetComponent<CharacterController>();
        body.enabled = true;
        body.height = 1.75f;
        body.center = Vector3.up * 0.9f;
        foreach (Collider part in rifle.colliders)
            Physics.IgnoreCollision(body, part);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;
        if (keyboard == null || mouse == null)
            return;

        if (paused)
        {
            if (keyboard.escapeKey.wasPressedThisFrame)
                Application.Quit();
            else if (mouse.leftButton.wasPressedThisFrame)
                SetPaused(false);
            return;
        }
        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            SetPaused(true);
            return;
        }

        Look(mouse.delta.ReadValue() * Turn);
        Walk(keyboard);

        bool holding = rifle.isSelected;
        crosshair.SetActive(holding);
        if (holding)
            Aim();

        if (!mouse.leftButton.isPressed)
            triggerReady = true; // The click that picks up the rifle doesn't shoot.
        else if (triggerReady && holding)
            gun.Shoot(); // The rifle limits how fast this goes.
        else if (triggerReady && (rifle.transform.position - head.position).magnitude < Reach)
        {
            rifle.transform.localScale *= RifleSize; // First, because the grab keeps the size it finds.
            hand.StartManualInteraction((IXRSelectInteractable)rifle);
            triggerReady = false;
        }
    }

    private void Look(Vector2 turn)
    {
        yaw += turn.x;
        pitch = Mathf.Clamp(pitch - turn.y, -80f, 80f);
        rig.rotation = Quaternion.Euler(0f, yaw, 0f);
        head.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    private void Walk(Keyboard keyboard)
    {
        var step = new Vector3(
            keyboard.dKey.ReadValue() - keyboard.aKey.ReadValue(), 0f,
            keyboard.wKey.ReadValue() - keyboard.sKey.ReadValue());
        body.Move((rig.rotation * Vector3.ClampMagnitude(step, 1f) * WalkSpeed + Vector3.down * 2f) * Time.deltaTime);

        if (!NavMesh.SamplePosition(rig.position, out NavMeshHit ground, 3f, NavMesh.AllAreas))
            return;
        Vector3 past = rig.position - ground.position;
        past.y = 0f;
        if (past.magnitude > PastZombieGround)
        {
            Vector3 edge = ground.position + past.normalized * PastZombieGround;
            rig.position = new Vector3(edge.x, rig.position.y, edge.z);
        }
    }

    /// <summary>Points the barrel, not the hand, at whatever is under the crosshair.</summary>
    private void Aim()
    {
        float distance = FarthestAim;
        foreach (RaycastHit hit in Physics.RaycastAll(head.position, head.forward, FarthestAim))
            if (hit.collider != body && !rifle.colliders.Contains(hit.collider))
                distance = Mathf.Min(distance, hit.distance);
        Vector3 target = head.position + head.forward * Mathf.Max(distance, NearestAim);

        Vector3 barrel = Quaternion.Inverse(gun.gripPoint.rotation) * gun.muzzlePoint.forward;
        Vector3 up = Quaternion.Inverse(gun.gripPoint.rotation) * gun.muzzlePoint.up;
        hand.transform.rotation = Quaternion.LookRotation(target - gun.muzzlePoint.position, head.up)
            * Quaternion.Inverse(Quaternion.LookRotation(barrel, up));
    }

    // ---------- The controls, shown before the first round and with Esc ----------

    private void SetPaused(bool pause)
    {
        paused = pause;
        triggerReady = false;
        panelText.text = "<size=70>" + (introduced ? "PAUSED" : "VR ZOMBIE SHOOTER") + "</size>\n\n"
            + $"STOP ALL THE ZOMBIES BEFORE THEY STOP YOU\n\n{Controls}\n\n"
            + Key + "CLICK</color>  PLAY\n" + Key + "ESC</color>  QUIT";
        panel.SetActive(pause);
        Time.timeScale = pause ? 0f : 1f;
        AudioListener.pause = pause;
        Cursor.lockState = pause ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = pause;
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused && panel != null)
            SetPaused(true);
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void CreateScreen(Font font)
    {
        Transform screen = CreateCanvas("Desktop Screen", 20).transform;
        crosshair = new GameObject("Crosshair", typeof(RectTransform));
        crosshair.transform.SetParent(screen, false);
        // A dark edge keeps it visible in front of anything.
        AddDot(crosshair.transform, 12f, new Color(0f, 0f, 0f, 0.7f));
        AddDot(crosshair.transform, 6f, Color.white);
        crosshair.SetActive(false);

        panel = CreateCanvas("Controls", 30);
        Fill(new GameObject("Shade").AddComponent<Image>()).color = new Color(0.02f, 0.03f, 0.05f);
        panelText = Fill(new GameObject("Text").AddComponent<Text>());
        panelText.font = font;
        panelText.fontSize = 42;
        panelText.lineSpacing = 1.15f;
        panelText.color = new Color(1f, 0.9f, 0.25f);
        panelText.alignment = TextAnchor.MiddleCenter;
    }

    private static GameObject CreateCanvas(string name, int order)
    {
        var canvas = new GameObject(name, typeof(Canvas), typeof(CanvasScaler));
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.GetComponent<Canvas>().sortingOrder = order;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;
        return canvas;
    }

    private static void AddDot(Transform parent, float size, Color color)
    {
        var dot = new GameObject("Dot").AddComponent<Image>();
        dot.transform.SetParent(parent, false);
        dot.rectTransform.sizeDelta = Vector2.one * size;
        dot.color = color;
    }

    private T Fill<T>(T graphic) where T : Graphic
    {
        graphic.rectTransform.SetParent(panel.transform, false);
        graphic.rectTransform.anchorMin = Vector2.zero;
        graphic.rectTransform.anchorMax = Vector2.one;
        graphic.rectTransform.offsetMin = graphic.rectTransform.offsetMax = Vector2.zero;
        return graphic;
    }
}
