using UnityEngine;
using UnityEngine.SceneManagement;

public class SeasonManager : MonoBehaviour
{
    // Charge la scène d'Hiver
    public void LoadWinterScene()
    {
        LoadSeason("City_Winter");
    }

    // Charge la scène d'Été
    public void LoadSummerScene()
    {
        LoadSeason("City_Summer");
    }

    void LoadSeason(string sceneName)
    {
        // Cache les jauges pendant la transition (elles réapparaissent après l'intro de la nouvelle scène)
        if (StatsBarsUI.Instance != null) StatsBarsUI.Instance.HideForSceneChange();
        SceneManager.LoadScene(sceneName);
    }
}
