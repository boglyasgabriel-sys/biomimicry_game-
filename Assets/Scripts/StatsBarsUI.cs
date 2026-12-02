using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Affiche en haut de l'écran les jauges "Satisfaction" et "Money" lues depuis le GameManager.
/// Les Images de remplissage doivent être en Image Type = Filled (Horizontal).
/// Les jauges sont masquées pendant un quiz, pendant l'écran d'intro / changement de scène
/// et pendant le Game Over.
/// </summary>
public class StatsBarsUI : MonoBehaviour
{
    public static StatsBarsUI Instance { get; private set; }

    [Header("Satisfaction des habitants")]
    public Image satisfactionFill;
    public TextMeshProUGUI satisfactionValueText;

    [Header("Argent")]
    public Image moneyFill;
    public TextMeshProUGUI moneyValueText;

    [Header("Animation")]
    public float fillSpeed = 2f;
    public float fadeSpeed = 6f;

    private float targetSatisfaction = 0f;
    private float targetMoney = 1f;

    private CanvasGroup canvasGroup;
    private IntroController intro;
    private bool hiddenForSceneChange = false;

    void Awake()
    {
        Instance = this;
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.alpha = 0f; // caché tant que l'intro de la scène n'est pas terminée
    }

    void Start()
    {
        intro = FindAnyObjectByType<IntroController>();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnStatsChanged += HandleStatsChanged;
            targetSatisfaction = GameManager.Instance.Satisfaction;
            targetMoney = GameManager.Instance.Money;
        }
        else
        {
            Debug.LogWarning("StatsBarsUI : aucun GameManager trouvé, les jauges ne seront pas mises à jour.");
        }

        // Valeurs immédiates au chargement de la scène (pas d'animation)
        if (satisfactionFill != null) satisfactionFill.fillAmount = targetSatisfaction;
        if (moneyFill != null) moneyFill.fillAmount = targetMoney;
        RefreshTexts();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (GameManager.Instance != null)
            GameManager.Instance.OnStatsChanged -= HandleStatsChanged;
    }

    /// <summary>Cache immédiatement les jauges (appelé juste avant un changement de scène).</summary>
    public void HideForSceneChange()
    {
        hiddenForSceneChange = true;
        if (canvasGroup != null) canvasGroup.alpha = 0f;
    }

    void HandleStatsChanged(float satisfaction, float money)
    {
        targetSatisfaction = satisfaction;
        targetMoney = money;
        RefreshTexts();
    }

    bool ShouldBeVisible()
    {
        if (hiddenForSceneChange) return false;
        if (intro != null && intro.isActiveAndEnabled) return false;      // écran d'intro de la scène
        // Cachées pendant les images de contexte / solution, visibles pendant la question
        // pour voir l'évolution des jauges en direct
        if (QuizManager.Instance != null && QuizManager.Instance.IsContextOrSolutionOpen) return false;
        if (GameIntroUI.IsShowing) return false;                             // présentation / tuto au lancement
        if (GameManager.Instance != null && (GameManager.Instance.IsGameOver || GameManager.Instance.IsGameWon)) return false;
        return true;
    }

    void Update()
    {
        float step = fillSpeed * Time.unscaledDeltaTime;
        if (satisfactionFill != null)
            satisfactionFill.fillAmount = Mathf.MoveTowards(satisfactionFill.fillAmount, targetSatisfaction, step);
        if (moneyFill != null)
            moneyFill.fillAmount = Mathf.MoveTowards(moneyFill.fillAmount, targetMoney, step);

        float targetAlpha = ShouldBeVisible() ? 1f : 0f;
        canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, targetAlpha, fadeSpeed * Time.unscaledDeltaTime);
    }

    void RefreshTexts()
    {
        if (satisfactionValueText != null)
            satisfactionValueText.text = Mathf.RoundToInt(targetSatisfaction * 100f) + "%";
        if (moneyValueText != null)
            moneyValueText.text = Mathf.RoundToInt(targetMoney * 100f) + "%";
    }
}
