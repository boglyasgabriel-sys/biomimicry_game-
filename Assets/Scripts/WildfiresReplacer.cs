using UnityEngine;

public class WildfiresReplacer : MonoBehaviour
{
    [Header("Forêt en feu")]
    public GameObject withWildfires; // L'objet "withWildfires"

    [Header("Forêt saine surveillée par les capteurs (insectes pyrophiles)")]
    public GameObject withoutWildfires; // L'objet "withoutWildfires"

    public bool isReplaced = false;

    void Start()
    {
        // Si le quiz n'a pas encore été résolu via la sauvegarde, on affiche l'incendie par défaut
        if (!isReplaced)
        {
            if (withWildfires != null) withWildfires.SetActive(true);
            if (withoutWildfires != null) withoutWildfires.SetActive(false);
        }
    }

    /// <summary>
    /// Bascule de la forêt en feu vers la forêt saine équipée de détecteurs précoces
    /// </summary>
    public void ReplaceWildfiresEnvironment()
    {
        if (withWildfires == null || withoutWildfires == null) return;

        isReplaced = true;

        withWildfires.SetActive(false);
        withoutWildfires.SetActive(true);

        Debug.Log("Incendie remplacé avec succès par une forêt surveillée par des détecteurs biomimétiques !");
    }
}
