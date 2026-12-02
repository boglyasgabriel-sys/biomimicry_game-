using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

/// <summary>
/// Séquence de lancement du jeu (une seule fois par partie, jamais aux changements de saison) :
///  1. image de présentation pendant 2 s
///  2. image de tuto, qui reste jusqu'au clic sur le bouton "OK" (en haut à droite)
/// À placer sur un objet de chaque scène (avec les deux sprites) : si la séquence a déjà été jouée,
/// l'objet se détruit. L'écran de transition des saisons (IntroController) est ignoré au lancement.
/// </summary>
public class GameIntroUI : MonoBehaviour
{
    const string ButtonFontPath = "Fonts & Materials/Bangers SDF";

    [Header("Images")]
    public Sprite presentationSprite;
    public Sprite tutorialSprite;

    [Header("Timing")]
    public float presentationDuration = 4f;
    public float fadeDuration = 0.4f;

    /// <summary>Vrai tant que la présentation ou le tuto est à l'écran.</summary>
    public static bool IsShowing { get; private set; }
    static bool hasPlayed;

    // Remet les statiques à zéro à chaque lancement (même si le rechargement de domaine est désactivé)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        hasPlayed = false;
        IsShowing = false;
    }

    /// <summary>Rejoue la présentation et le tuto au prochain chargement de scène (bouton Retry).</summary>
    public static void AllowReplay() { hasPlayed = false; }

    CanvasGroup presentationGroup;
    CanvasGroup tutorialGroup;

    void Awake()
    {
        if (hasPlayed) { Destroy(gameObject); return; }
        hasPlayed = true;
        IsShowing = true;
        Build();
    }

    void Start()
    {
        StartCoroutine(Sequence());
    }

    void OnDestroy()
    {
        // Seule l'instance qui affiche la séquence peut la marquer comme terminée
        if (presentationGroup != null) IsShowing = false;
    }

    void Build()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900; // au-dessus du jeu et du HUD, sous le Game Over
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        Image black = CreateUI<Image>("Background", transform);
        Stretch(black.rectTransform);
        black.color = Color.black;

        presentationGroup = CreateScreen("Presentation", presentationSprite);
        tutorialGroup = CreateScreen("Tutorial", tutorialSprite);
        tutorialGroup.alpha = 0f;
        tutorialGroup.interactable = false;
        tutorialGroup.blocksRaycasts = false;

        // Bouton OK en haut à droite du tuto
        Image btnImg = CreateUI<Image>("OkButton", tutorialGroup.transform);
        RectTransform brt = btnImg.rectTransform;
        brt.anchorMin = brt.anchorMax = brt.pivot = new Vector2(1f, 1f);
        brt.anchoredPosition = new Vector2(-40f, -40f);
        brt.sizeDelta = new Vector2(220f, 90f);
        btnImg.color = new Color(1f, 0.82f, 0.2f);
        Button button = btnImg.gameObject.AddComponent<Button>();
        ColorBlock cb = button.colors;
        cb.highlightedColor = new Color(1f, 0.92f, 0.55f);
        cb.pressedColor = new Color(0.8f, 0.6f, 0.1f);
        button.colors = cb;
        button.onClick.AddListener(OnOk);

        TextMeshProUGUI txt = CreateUI<TextMeshProUGUI>("Text", btnImg.transform);
        Stretch(txt.rectTransform);
        TMP_FontAsset font = Resources.Load<TMP_FontAsset>(ButtonFontPath);
        if (font != null) txt.font = font;
        txt.text = "OK";
        txt.fontSize = 60;
        txt.alignment = TextAlignmentOptions.Center;
        txt.color = Color.black;
        txt.raycastTarget = false;
    }

    CanvasGroup CreateScreen(string name, Sprite sprite)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
        go.transform.SetParent(transform, false);
        Stretch((RectTransform)go.transform);

        // L'image couvre tout l'écran en gardant ses proportions
        Image img = CreateUI<Image>("Image", go.transform);
        img.sprite = sprite;
        img.raycastTarget = true; // bloque les clics sur la ville derrière
        AspectRatioFitter fitter = img.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = sprite != null ? sprite.rect.width / sprite.rect.height : 16f / 9f;

        return go.GetComponent<CanvasGroup>();
    }

    IEnumerator Sequence()
    {
        yield return new WaitForSecondsRealtime(presentationDuration);

        // Fondu présentation -> tuto
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / fadeDuration;
            tutorialGroup.alpha = Mathf.Clamp01(t);
            presentationGroup.alpha = 1f - Mathf.Clamp01(t);
            yield return null;
        }
        presentationGroup.gameObject.SetActive(false);
        tutorialGroup.interactable = true;
        tutorialGroup.blocksRaycasts = true;
    }

    void OnOk()
    {
        tutorialGroup.interactable = false;
        StartCoroutine(Close());
    }

    IEnumerator Close()
    {
        CanvasGroup all = gameObject.AddComponent<CanvasGroup>();
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / fadeDuration;
            all.alpha = 1f - Mathf.Clamp01(t);
            yield return null;
        }
        IsShowing = false;
        Destroy(gameObject);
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