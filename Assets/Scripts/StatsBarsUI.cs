using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Affiche en haut de l'écran les jauges "Satisfaction" et "Money" lues depuis le GameManager.
/// Les Images de remplissage doivent être en Image Type = Filled (Horizontal).
/// </summary>
public class StatsBarsUI : MonoBehaviour
{
    [Header("Satisfaction des habitants")]
    public Image satisfactionFill;
    public TextMeshProUGUI satisfactionValueText;

    [Header("Argent")]
    public Image moneyFill;
    public TextMeshProUGUI moneyValueText;

    [Header("Animation")]
    public float fillSpeed = 2f;

    private float targetSatisfaction = 0f;
    private float targetMoney = 1f;

    void Start()
    {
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
        if (GameManager.Instance != null)
            GameManager.Instance.OnStatsChanged -= HandleStatsChanged;
    }

    void HandleStatsChanged(float satisfaction, float money)
    {
        targetSatisfaction = satisfaction;
        targetMoney = money;
        RefreshTexts();
    }

    void Update()
    {
        float step = fillSpeed * Time.unscaledDeltaTime;
        if (satisfactionFill != null)
            satisfactionFill.fillAmount = Mathf.MoveTowards(satisfactionFill.fillAmount, targetSatisfaction, step);
        if (moneyFill != null)
            moneyFill.fillAmount = Mathf.MoveTowards(moneyFill.fillAmount, targetMoney, step);
    }

    void RefreshTexts()
    {
        if (satisfactionValueText != null)
            satisfactionValueText.text = Mathf.RoundToInt(targetSatisfaction * 100f) + "%";
        if (moneyValueText != null)
            moneyValueText.text = Mathf.RoundToInt(targetMoney * 100f) + "%";
    }
}
