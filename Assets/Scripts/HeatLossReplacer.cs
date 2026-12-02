using UnityEngine;

public class HeatLossReplacer : MonoBehaviour
{
    [Header("Bâtiment qui perd sa chaleur")]
    public GameObject withHeatLoss; // L'objet "withHeatLoss"

    [Header("Bâtiment isolé façon ours polaire")]
    public GameObject withoutHeatLoss; // L'objet "withoutHeatLoss"

    public bool isReplaced = false;

    void Start()
    {
        // Si le quiz n'a pas encore été résolu via la sauvegarde, on affiche la version qui perd sa chaleur
        if (!isReplaced)
        {
            if (withHeatLoss != null) withHeatLoss.SetActive(true);
            if (withoutHeatLoss != null) withoutHeatLoss.SetActive(false);
        }
    }

    /// <summary>
    /// Bascule du bâtiment mal isolé vers l'habillage biomimétique (peau noire + poils creux translucides)
    /// </summary>
    public void ReplaceHeatLossEnvironment()
    {
        if (withHeatLoss == null || withoutHeatLoss == null) return;

        isReplaced = true;

        withHeatLoss.SetActive(false);
        withoutHeatLoss.SetActive(true);

        Debug.Log("Bâtiment isolé avec succès grâce à l'inspiration de l'ours polaire !");
    }
}
