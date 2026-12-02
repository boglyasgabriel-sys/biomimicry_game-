using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using System.Collections;

/// <summary>
/// Écran Game Over (fond noir + "GAME OVER" + bouton "Play Again").
/// Construit entièrement par code, donc aucune configuration de scène n'est nécessaire :
/// le GameManager appelle GameOverUI.Show() quand l'argent tombe à 0.
/// </summary>
public class GameOverUI : MonoBehaviour
{
    // Polices "jeu vidéo" fournies avec les exemples TextMesh Pro (dossier Resources)
    const string TitleFontPath = "Fonts & Materials/Electronic Highway Sign SDF";
    const string ButtonFontPath = "Fonts & Materials/Bangers SDF";

    static GameOverUI current;

    CanvasGroup group;

    public static void Show()
    {
        if (current != null) return;

        GameObject root = new GameObject("GameOverUI");
        DontDestroyOnLoad(root);
        current = root.AddComponent<GameOverUI>();
        current.Build();
    }

    void Build()
    {
        EnsureEventSystem();

        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000; // au-dessus de tout (quiz, HUD...)
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();
        group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;

        // Fond noir plein écran (bloque aussi les clics sur l'UI derrière)
        Image bg = CreateUI<Image>("BlackScreen", transform);
        Stretch(bg.rectTransform);
        bg.color = Color.black;

        TMP_FontAsset titleFont = Resources.Load<TMP_FontAsset>(TitleFontPath);
        TMP_FontAsset buttonFont = Resources.Load<TMP_FontAsset>(ButtonFontPath);

        // Titre
        TextMeshProUGUI title = CreateUI<TextMeshProUGUI>("Title", transform);
        RectTransform trt = title.rectTransform;
        trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 0.5f);
        trt.anchoredPosition = new Vector2(0, 110);
        trt.sizeDelta = new Vector2(1600, 300);
        if (titleFont != null) title.font = titleFont;
        title.text = "GAME OVER";
        title.fontSize = 220;
        title.characterSpacing = 8;
        title.alignment = TextAlignmentOptions.Center;
        title.color = new Color(1f, 0.18f, 0.18f);
        title.raycastTarget = false;

        // Sous-titre
        TextMeshProUGUI subtitle = CreateUI<TextMeshProUGUI>("Subtitle", transform);
        RectTransform srt = subtitle.rectTransform;
        srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
        srt.anchoredPosition = new Vector2(0, -50);
        srt.sizeDelta = new Vector2(1400, 80);
        if (buttonFont != null) subtitle.font = buttonFont;
        subtitle.text = "The city has run out of money!";
        subtitle.fontSize = 48;
        subtitle.alignment = TextAlignmentOptions.Center;
        subtitle.color = new Color(0.85f, 0.85f, 0.85f);
        subtitle.raycastTarget = false;

        // Bouton Play Again
        Image btnImg = CreateUI<Image>("PlayAgainButton", transform);
        RectTransform brt = btnImg.rectTransform;
        brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0.5f);
        brt.anchoredPosition = new Vector2(0, -200);
        brt.sizeDelta = new Vector2(420, 110);
        btnImg.color = new Color(1f, 0.82f, 0.2f);
        Button button = btnImg.gameObject.AddComponent<Button>();
        ColorBlock cb = button.colors;
        cb.highlightedColor = new Color(1f, 0.92f, 0.55f);
        cb.pressedColor = new Color(0.8f, 0.6f, 0.1f);
        button.colors = cb;
        button.onClick.AddListener(OnPlayAgain);

        TextMeshProUGUI btnText = CreateUI<TextMeshProUGUI>("Text", btnImg.transform);
        Stretch(btnText.rectTransform);
        if (buttonFont != null) btnText.font = buttonFont;
        btnText.text = "PLAY AGAIN";
        btnText.fontSize = 60;
        btnText.alignment = TextAlignmentOptions.Center;
        btnText.color = Color.black;
        btnText.raycastTarget = false;

        StartCoroutine(FadeIn());
    }

    IEnumerator FadeIn()
    {
        yield return new WaitForSecondsRealtime(0.4f); // laisse voir la barre se vider
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / 0.6f;
            group.alpha = Mathf.Clamp01(t);
            yield return null;
        }
        Time.timeScale = 0f; // fige le train, les particules, etc.
    }

    void OnPlayAgain()
    {
        Time.timeScale = 1f;
        current = null;
        Destroy(gameObject);
        if (GameManager.Instance != null) GameManager.Instance.ResetGame();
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

    static void EnsureEventSystem()
    {
        if (EventSystem.current != null || FindAnyObjectByType<EventSystem>() != null) return;
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }
}
