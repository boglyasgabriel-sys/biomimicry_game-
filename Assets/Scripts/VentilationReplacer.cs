using UnityEngine;

public class VentilationReplacer : MonoBehaviour
{
    [Header("Rue étroite sans courant d'air")]
    public GameObject withVentilation; // L'objet "withVentilation"

    [Header("Rue ventilée par les spirales (coquillage)")]
    public GameObject withoutVentilation; // L'objet "withoutVentilation"

    public bool isReplaced = false;

    void Start()
    {
        // Si le quiz n'a pas encore été résolu via la sauvegarde, on affiche la rue étouffante par défaut
        if (!isReplaced)
        {
            if (withVentilation != null) withVentilation.SetActive(true);
            if (withoutVentilation != null) withoutVentilation.SetActive(false);
        }
    }

    /// <summary>
    /// Bascule de la rue où l'air stagne vers la rue ventilée par les déflecteurs en spirale
    /// </summary>
    public void ReplaceVentilationEnvironment()
    {
        if (withVentilation == null || withoutVentilation == null) return;

        isReplaced = true;

        withVentilation.SetActive(false);
        withoutVentilation.SetActive(true);

        Debug.Log("Rue ventilée avec succès grâce aux spirales inspirées du coquillage !");
    }
}
