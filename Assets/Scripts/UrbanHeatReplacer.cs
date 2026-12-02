using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Solution biomimétique "termitière" pour le quiz UrbanHeat (City_Summer) :
///  - coupe la fumée de chaleur au-dessus des bâtiments (QuizBuildings/HotSuburbs)
///  - active les cheminées de ventilation sur les toits (objet TermiteChimneys)
///  - remplace les matériaux des façades par des versions claires / terre crue (albédo élevé)
/// Appelé par QuizManager à la bonne réponse et au rechargement de la scène si le quiz est déjà réussi.
/// </summary>
public class UrbanHeatReplacer : MonoBehaviour
{
    [System.Serializable]
    public class MaterialSwap
    {
        public Material original;
        public Material cool;
    }

    [Header("Fumée de chaleur à supprimer")]
    [Tooltip("Parent des fumées (QuizBuildings/HotSuburbs) : seuls ses ParticleSystem sont désactivés")]
    public GameObject smokeRoot;

    [Header("Cheminées type termitière (désactivées par défaut)")]
    public GameObject termiteChimneys;

    [Header("Bâtiments ciblés")]
    public List<Renderer> targetBuildings = new List<Renderer>();

    [Header("Matériaux clairs / terre crue")]
    [Tooltip("Correspondance matériau d'origine -> matériau clair")]
    public List<MaterialSwap> materialSwaps = new List<MaterialSwap>();
    [Tooltip("Utilisé pour tout matériau absent de la liste ci-dessus (optionnel)")]
    public Material fallbackCoolMaterial;

    public bool isApplied = false;

    void Start()
    {
        if (!isApplied && termiteChimneys != null) termiteChimneys.SetActive(false);
    }

    public void ApplyUrbanHeatSolution()
    {
        if (isApplied) return;
        isApplied = true;

        // 1. Supprime la fumée (seulement les systèmes de particules : les bâtiments restent)
        if (smokeRoot != null)
        {
            foreach (ParticleSystem ps in smokeRoot.GetComponentsInChildren<ParticleSystem>(true))
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ps.gameObject.SetActive(false);
            }
        }

        // 2. Cheminées de ventilation sur les toits
        if (termiteChimneys != null) termiteChimneys.SetActive(true);

        // 3. Façades claires
        // Recherche par nom : les scripts qui utilisent renderer.material (ex: Chaleur_batiment)
        // remplacent le matériau partagé par une copie "Nom (Instance)"
        Dictionary<string, Material> map = new Dictionary<string, Material>();
        foreach (MaterialSwap swap in materialSwaps)
            if (swap.original != null && swap.cool != null && !map.ContainsKey(swap.original.name))
                map.Add(swap.original.name, swap.cool);

        foreach (Renderer r in targetBuildings)
        {
            if (r == null) continue;

            // L'effet de chaleur rouge (émission animée) n'a plus lieu d'être
            Chaleur_batiment heat = r.GetComponent<Chaleur_batiment>();
            if (heat != null) heat.enabled = false;

            Material[] mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                string key = mats[i] != null ? mats[i].name.Replace(" (Instance)", "") : null;
                if (key != null && map.TryGetValue(key, out Material cool)) mats[i] = cool;
                else if (fallbackCoolMaterial != null) mats[i] = fallbackCoolMaterial;
            }
            r.sharedMaterials = mats;
        }

        Debug.Log("UrbanHeat : cheminées termitière + façades claires appliquées.");
    }
}
