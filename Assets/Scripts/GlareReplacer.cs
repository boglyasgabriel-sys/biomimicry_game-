using UnityEngine;

/// <summary>
/// Solution biomimétique "œil de papillon de nuit" pour le quiz Glare (City_Summer) :
///  - supprime le reflet éblouissant (QuizBuildings/reflets/Reflet : lens flare)
///  - active un fin film à alvéoles hexagonales sombres sur les façades vitrées de cb-apartment-F
///  - remplace le matériau des vitres par une version anti-reflet (mate, plus sombre)
/// Appelé par QuizManager à la bonne réponse et au rechargement de la scène si le quiz est déjà réussi.
/// </summary>
public class GlareReplacer : MonoBehaviour
{
    [Header("Reflet à supprimer")]
    public GameObject reflection; // QuizBuildings/reflets/Reflet

    [Header("Motif hexagonal (désactivé par défaut)")]
    public GameObject hexPattern; // MothEyeHexFilm

    [Header("Vitres anti-reflet")]
    public Renderer targetBuilding;      // cb-apartment-F
    public int windowMaterialIndex = 1;  // slot du matériau des vitres
    public Material antiReflectGlass;

    public bool isApplied = false;

    void Start()
    {
        if (!isApplied && hexPattern != null) hexPattern.SetActive(false);
    }

    public void ApplyGlareSolution()
    {
        if (isApplied) return;
        isApplied = true;

        if (reflection != null) reflection.SetActive(false);
        if (hexPattern != null) hexPattern.SetActive(true);

        if (targetBuilding != null && antiReflectGlass != null)
        {
            Material[] mats = targetBuilding.sharedMaterials;
            if (windowMaterialIndex >= 0 && windowMaterialIndex < mats.Length)
            {
                mats[windowMaterialIndex] = antiReflectGlass;
                targetBuilding.sharedMaterials = mats;
            }
        }

        Debug.Log("Glare : reflet supprimé, film hexagonal 'œil de papillon' appliqué.");
    }
}
