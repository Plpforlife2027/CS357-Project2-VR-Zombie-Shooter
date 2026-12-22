using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>
/// Health, zombies left and messages, on a panel that floats in front of the player.
/// It is part of the 3D world because a headset doesn't show screen overlays.
/// </summary>
public class PlayerHud : MonoBehaviour
{
    public Transform head;
    public Font font;

    private const float Distance = 1f;
    private const float PixelsPerMeter = 1000f;
    private const float FlashSeconds = 0.5f;

    private Text status;
    private Text message;
    private Image flash;
    private float flashLeft;

    void Awake()
    {
        GameObject panel = new GameObject("HUD", typeof(Canvas));
        panel.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        panel.transform.SetParent(head, false);
        panel.transform.localPosition = new Vector3(0f, 0f, Distance);
        panel.transform.localScale = Vector3.one / PixelsPerMeter;

        // Much wider than the view, so its edges never show
        flash = Add<Image>(panel, "Flash", Vector2.zero, new Vector2(6000f, 6000f));
        flash.color = Color.clear;
        flash.raycastTarget = false;

        message = AddText(panel, "Message", new Vector2(0f, 60f), 60);
        message.color = new Color(1f, 0.9f, 0.25f);
        status = AddText(panel, "Status", new Vector2(0f, -330f), 36);
    }

    void Update()
    {
        if (flashLeft <= 0f)
            return;

        flashLeft -= Time.deltaTime;
        flash.color = new Color(0.8f, 0f, 0f, 0.45f * Mathf.Max(0f, flashLeft) / FlashSeconds);
    }

    public void ShowStatus(int health, int zombiesLeft)
    {
        status.text = $"HEALTH {health}    ZOMBIES {zombiesLeft}";
        status.color = health > 40 ? Color.white : new Color(1f, 0.35f, 0.3f);
    }

    public void ShowMessage(string text) => message.text = text;

    public void FlashRed() => flashLeft = FlashSeconds;

    Text AddText(GameObject panel, string name, Vector2 position, int size)
    {
        Text text = Add<Text>(panel, name, position, new Vector2(1000f, 100f));
        text.font = font;
        text.fontSize = size;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        text.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(3f, -3f);
        return text;
    }

    static T Add<T>(GameObject panel, string name, Vector2 position, Vector2 size) where T : Graphic
    {
        GameObject item = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
        item.transform.SetParent(panel.transform, false);

        RectTransform area = item.GetComponent<RectTransform>();
        area.anchoredPosition = position;
        area.sizeDelta = size;

        // Draw on top of everything, so a zombie or the rifle can't hide the text
        T graphic = item.AddComponent<T>();
        graphic.material = new Material(graphic.defaultMaterial);
        graphic.material.SetInt("unity_GUIZTestMode", (int)CompareFunction.Always);
        return graphic;
    }
}
