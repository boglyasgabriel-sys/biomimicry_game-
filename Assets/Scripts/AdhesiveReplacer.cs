using UnityEngine;

public class AdhesiveReplacer : MonoBehaviour
{
    [Header("Chantier aux colles chimiques (déchets + émanations)")]
    public GameObject withAdhesive; // L'objet "withAdhesive"

    [Header("Chantier à fixations sèches réversibles (gecko)")]
    public GameObject withoutAdhesive; // L'objet "withoutAdhesive"

    public bool isReplaced = false;

    void Start()
    {
        // Si le quiz n'a pas encore été résolu via la sauvegarde, on affiche le chantier pollué par défaut
        if (!isReplaced)
        {
            if (withAdhesive != null) withAdhesive.SetActive(true);
            if (withoutAdhesive != null) withoutAdhesive.SetActive(false);
        }
    }

    /// <summary>
    /// Bascule du chantier pollué vers la façade modulaire démontable (adhésifs secs type patte de gecko)
    /// </summary>
    public void ReplaceAdhesiveEnvironment()
    {
        if (withAdhesive == null || withoutAdhesive == null) return;

        isReplaced = true;

        withAdhesive.SetActive(false);
        withoutAdhesive.SetActive(true);

        Debug.Log("Chantier remplacé avec succès par une façade à fixations sèches réversibles !");
    }
}
