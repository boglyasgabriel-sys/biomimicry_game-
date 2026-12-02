using UnityEngine;

public class WindowStrikesReplacer : MonoBehaviour
{
    [Header("Façade vitrée qui piège les oiseaux")]
    public GameObject withWindowStrikes; // L'objet "withWindowStrikes"

    [Header("Façade à motifs toile d'araignée")]
    public GameObject withoutWindowStrikes; // L'objet "withoutWindowStrikes"

    public bool isReplaced = false;

    void Start()
    {
        // Si le quiz n'a pas encore été résolu via la sauvegarde, on affiche les collisions par défaut
        if (!isReplaced)
        {
            if (withWindowStrikes != null) withWindowStrikes.SetActive(true);
            if (withoutWindowStrikes != null) withoutWindowStrikes.SetActive(false);
        }
    }

    /// <summary>
    /// Bascule de la façade dangereuse vers la façade à motifs visibles par les oiseaux (toile d'araignée)
    /// </summary>
    public void ReplaceWindowStrikesEnvironment()
    {
        if (withWindowStrikes == null || withoutWindowStrikes == null) return;

        isReplaced = true;

        withWindowStrikes.SetActive(false);
        withoutWindowStrikes.SetActive(true);

        Debug.Log("Façade équipée avec succès de motifs inspirés de la toile d'araignée !");
    }
}
