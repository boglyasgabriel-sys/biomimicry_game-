using UnityEngine;

public class TrafficReplacer : MonoBehaviour
{
    [Header("Embouteillage")]
    public GameObject withTraffic; // L'objet "withTraffic"

    [Header("Trafic fluide (après la solution)")]
    public GameObject withoutTraffic; // L'objet "withoutTraffic"

    public bool isReplaced = false;

    void Start()
    {
        // Si le quiz n'a pas encore été résolu via la sauvegarde, on affiche l'embouteillage par défaut
        if (!isReplaced)
        {
            if (withTraffic != null) withTraffic.SetActive(true);
            if (withoutTraffic != null) withoutTraffic.SetActive(false);
        }
    }

    /// <summary>
    /// Bascule de l'embouteillage vers un trafic fluide (algorithme fourmis / blob)
    /// </summary>
    public void ReplaceTrafficEnvironment()
    {
        if (withTraffic == null || withoutTraffic == null) return;

        isReplaced = true;

        withTraffic.SetActive(false);
        withoutTraffic.SetActive(true);

        Debug.Log("Embouteillage remplacé avec succès par un trafic fluide !");
    }
}
