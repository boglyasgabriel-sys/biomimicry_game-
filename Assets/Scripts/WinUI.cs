using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using System.Collections;

/// <summary>
/// Écran de victoire ("YOU WIN" + argent dépensé + bouton "RETRY").
/// Construit entièrement par code : fonctionne dans City_Summer comme dans City_Winter.
/// Le GameManager appelle WinUI.Show() quand la satisfaction atteint 100 % ;
/// l'écran apparaît dès que la fenêtre de solution du dernier quiz est fermée.
/// </summary>
public class WinUI : MonoBehaviour
{
    const string TitleFontPath = "Fonts & Materials/Electronic Highway Sign SDF";
    const string TextFontPath = "Fonts & Materials/Bangers SDF";

    static WinUI current;
    CanvasGroup group;

    public static void Show()
    {
        if (current != null) return;
        GameObject root = new GameObject("WinUI");
        DontDestroyOnLoad(root);
        current = root.AddComponent<WinUI>();
        current.Build();
    }

    void Build()
    {
        if (EventSystem.current == null && FindAnyObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();
        group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        Image bg = CreateUI<Image>("Background", transform);
        Stretch(bg.rectTransform);
        bg.color = new Color(0.02f, 0.06f, 0.03f, 0.94f);

        TMP_FontAsset titleFont = Resources.Load<TMP_FontAsset>(TitleFontPath);
        TMP_FontAsset textFont = Resources.Load<TMP_FontAsset>(TextFontPath);

        TextMeshProUGUI title = Text("Title", new Vector2(0, 170), new Vector2(1600, 300), "YOU WIN", 230, titleFont, new Color(0.25f, 0.95f, 0.35f));
        title.characterSpacing = 8;

        Text("Subtitle", new Vector2(0, -10), new Vector2(1400, 80),
             "The citizens are 100% satisfied with your biomimetic city!", 48, textFont, new Color(0.9f, 0.95f, 0.9f));

        float spent = GameManager.Instance != null ? GameManager.Instance.MoneySpent : 0f;
        Text("MoneySpent", new Vector2(0, -95), new Vector2(1400, 80),
             "Money spent: " + Mathf.RoundToInt(spent * 100f) + "%", 56, textFont, new Color(1f, 0.82f, 0.25f));

        // Bouton Retry
        Image btnImg = CreateUI<Image>("RetryButton", transform);
        RectTransform brt = btnImg.rectTransform;
        brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0.5f);
        brt.anchoredPosition = new Vector2(0, -240);
        brt.sizeDelta = new Vector2(380, 110);
        btnImg.color = new Color(0.3f, 0.85f, 0.35f);
        Button button = btnImg.gameObject.AddComponent<Button>();
        ColorBlock cb = button.colors;
        cb.highlightedColor = new Color(0.55f, 1f, 0.6f);
        cb.pressedColor = new Color(0.15f, 0.6f, 0.2f);
        button.colors = cb;
        button.onClick.AddListener(OnRetry);

        TextMeshProUGUI btnText = CreateUI<TextMeshProUGUI>("Text", btnImg.transform);
        Stretch(btnText.rectTransform);
        if (textFont != null) btnText.font = textFont;
        btnText.text = "RETRY";
        btnText.fontSize = 64;
        btnText.alignment = TextAlignmentOptions.Center;
        btnText.color = Color.black;
        btnText.raycastTarget = false;

        StartCoroutine(FadeIn());
    }

    TextMeshProUGUI Text(string name, Vector2 pos, Vector2 size, string text, float fontSize, TMP_FontAsset font, Color color)
    {
        TextMeshProUGUI t = CreateUI<TextMeshProUGUI>(name, transform);
        RectTransform rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = fontSize;
        t.alignment = TextAlignmentOptions.Center;
        t.color = color;
        t.raycastTarget = false;
        return t;
    }

    IEnumerator FadeIn()
    {
        // attend que le joueur ait fermé la fenêtre de solution du dernier quiz
        while (QuizManager.Instance != null && QuizManager.Instance.IsQuizOpen) yield return null;
        yield return new WaitForSecondsRealtime(0.3f);

        // l'argent dépensé est relu au moment de l'affichage
        TextMeshProUGUI money = transform.Find("MoneySpent").GetComponent<TextMeshProUGUI>();
        if (GameManager.Instance != null)
            money.text = "Money spent: " + Mathf.RoundToInt(GameManager.Instance.MoneySpent * 100f) + "%";

        group.blocksRaycasts = true;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / 0.6f;
            group.alpha = Mathf.Clamp01(t);
            yield return null;
        }
        group.interactable = true;
        Time.timeScale = 0f;
    }

    void OnRetry()
    {
        Time.timeScale = 1f;
        current = null;
        Destroy(gameObject);
        if (GameManager.Instance != null) GameManager.Instance.RestartFromBeginning();
    }

    static T CreateUI<T>(string name, Transform parent) where T : Component
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.AddComponent<T>();
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
