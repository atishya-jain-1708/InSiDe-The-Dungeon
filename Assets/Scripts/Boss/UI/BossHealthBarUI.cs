// Assets/Scripts/Boss/UI/BossHealthBarUI.cs
// Boss name + health bar along the bottom of the screen, and the title card when the fight starts.
// It builds its own UI when the game starts, so nothing has to be set up by hand.

using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class BossHealthBarUI : MonoBehaviour
{
    [SerializeField] private string bossName = "THE HOLLOW KING";
    [SerializeField] private string subtitle = "Lord of the Ossuary";
    [SerializeField] private Color phase1Color = new Color(0.62f, 0.25f, 0.85f);
    [SerializeField] private Color phase2Color = new Color(0.85f, 0.12f, 0.38f);

    private RectTransform fill, ghost;
    private Image fillImage;
    private GameObject barRoot;
    private Text titleText, subText;
    private Health health;
    private float ghostValue = 1f;

    private void Awake()
    {
        Build();
        barRoot.SetActive(false);
        titleText.enabled = false;
        subText.enabled = false;
    }

    public void Show(Health bossHealth)
    {
        if (health != null) health.onHealthChanged.RemoveListener(Refresh);
        health = bossHealth;
        if (health != null) health.onHealthChanged.AddListener(Refresh);
        barRoot.SetActive(true);
        ghostValue = 1f;
        Refresh();
        StopAllCoroutines();
        StartCoroutine(TitleCard());
    }

    public void Hide()
    {
        if (health != null) health.onHealthChanged.RemoveListener(Refresh);
        health = null;
        if (barRoot != null) barRoot.SetActive(false);
    }

    public void SetPhase2(bool on)
    {
        if (fillImage != null) fillImage.color = on ? phase2Color : phase1Color;
    }

    private void Refresh()
    {
        if (health == null || fill == null) return;
        float r = health.MaxHealth > 0 ? (float)health.CurrentHealth / health.MaxHealth : 0f;
        fill.anchorMax = new Vector2(r, 1f);
    }

    private void Update()
    {
        if (ghost == null || fill == null || !barRoot.activeSelf) return;
        // the pale "recent damage" bar drains slowly behind the real one
        ghostValue = Mathf.Max(fill.anchorMax.x, Mathf.MoveTowards(ghostValue, fill.anchorMax.x, Time.deltaTime * 0.35f));
        ghost.anchorMax = new Vector2(ghostValue, 1f);
    }

    private IEnumerator TitleCard()
    {
        titleText.enabled = true;
        subText.enabled = true;
        for (float t = 0f; t < 3.2f; t += Time.deltaTime)
        {
            float a = t < 0.6f ? t / 0.6f : (t > 2.4f ? 1f - (t - 2.4f) / 0.8f : 1f);
            titleText.color = new Color(0.93f, 0.85f, 1f, a);
            subText.color = new Color(0.75f, 0.65f, 0.85f, a);
            yield return null;
        }
        titleText.enabled = false;
        subText.enabled = false;
    }

    // ------------------------------------------------------------ UI construction
    private void Build()
    {
        var canvasGo = new GameObject("BossUI_Canvas");
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        barRoot = new GameObject("BossBar", typeof(RectTransform));
        barRoot.transform.SetParent(canvasGo.transform, false);
        var root = (RectTransform)barRoot.transform;
        root.anchorMin = new Vector2(0.5f, 0f);
        root.anchorMax = new Vector2(0.5f, 0f);
        root.pivot = new Vector2(0.5f, 0f);
        root.anchoredPosition = new Vector2(0f, 60f);
        root.sizeDelta = new Vector2(1000f, 22f);

        Stretch(MakeImage("Frame", root, new Color(0.05f, 0.03f, 0.07f, 0.9f)), -4f);
        Stretch(MakeImage("Back", root, new Color(0.16f, 0.1f, 0.2f, 1f)), 0f);
        ghost = MakeImage("Ghost", root, new Color(1f, 0.85f, 0.9f, 0.55f));
        Stretch(ghost, 0f);
        fill = MakeImage("Fill", root, phase1Color);
        Stretch(fill, 0f);
        fillImage = fill.GetComponent<Image>();

        Text nameText = MakeText("Name", root, font, bossName, 26, TextAnchor.LowerCenter);
        RectTransform nr = nameText.rectTransform;
        nr.anchorMin = new Vector2(0f, 1f);
        nr.anchorMax = new Vector2(1f, 1f);
        nr.pivot = new Vector2(0.5f, 0f);
        nr.anchoredPosition = new Vector2(0f, 6f);
        nr.sizeDelta = new Vector2(0f, 34f);
        nameText.color = new Color(0.9f, 0.82f, 1f);

        RectTransform canvasRect = (RectTransform)canvasGo.transform;
        titleText = MakeText("Title", canvasRect, font, bossName, 84, TextAnchor.MiddleCenter);
        SetBand(titleText.rectTransform, 0.55f, 0.75f);
        subText = MakeText("Subtitle", canvasRect, font, subtitle, 36, TextAnchor.MiddleCenter);
        SetBand(subText.rectTransform, 0.47f, 0.56f);
    }

    private static RectTransform MakeImage(string name, RectTransform parent, Color c)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = c;
        return (RectTransform)go.transform;
    }

    private static void Stretch(RectTransform rt, float pad)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(pad, pad);
        rt.offsetMax = new Vector2(-pad, -pad);
    }

    private static void SetBand(RectTransform rt, float yMin, float yMax)
    {
        rt.anchorMin = new Vector2(0f, yMin);
        rt.anchorMax = new Vector2(1f, yMax);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static Text MakeText(string name, RectTransform parent, Font font, string text, int size, TextAnchor anchor)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        Text t = go.GetComponent<Text>();
        t.font = font;
        t.text = text;
        t.fontSize = size;
        t.alignment = anchor;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }
}
