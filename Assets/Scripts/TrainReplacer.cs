using UnityEngine;

public class TrainReplacer : MonoBehaviour
{
    [Header("Train d'origine (wagon de tête)")]
    public GameObject oldTrain; // Le wagon de tête (wagon1)

    [Header("Nouveau train (Bec du Martin Pêcheur)")]
    public GameObject newTrain; // L'objet "replace_train"

    public bool isReplaced = false;

    void Start()
    {
        // Si le train n'a pas encore été remplacé par la sauvegarde, on masque le nouveau modèle
        if (!isReplaced && newTrain != null)
        {
            newTrain.SetActive(false);
        }
    }

    /// <summary>
    /// Remplace la tête du train par la locomotive au nez profilé, à la position exacte,
    /// en reprenant sa progression sur le trajet (WagonFollower ou TrainFollowPath).
    /// </summary>
    public void ReplaceTrainModel()
    {
        if (isReplaced || oldTrain == null || newTrain == null) return;

        isReplaced = true;

        // 1. Copie exacte de la position et de la rotation actuelles
        newTrain.transform.position = oldTrain.transform.position;
        newTrain.transform.rotation = oldTrain.transform.rotation;

        // 2. Transférer la progression sur le trajet (avant l'activation, pour que Start ne replace pas le train au départ)
        WagonFollower oldWagon = oldTrain.GetComponent<WagonFollower>();
        WagonFollower newWagon = newTrain.GetComponent<WagonFollower>();
        if (oldWagon != null && newWagon != null)
        {
            newWagon.waypoints = oldWagon.waypoints;
            newWagon.speed = oldWagon.speed;
            newWagon.rotationSpeed = oldWagon.rotationSpeed;
            newWagon.ContinueFrom(oldWagon.GetCurrentWaypointIndex());
        }

        TrainFollowPath oldScript = oldTrain.GetComponent<TrainFollowPath>();
        TrainFollowPath newScript = newTrain.GetComponent<TrainFollowPath>();
        if (oldScript != null && newScript != null)
        {
            newScript.waypoints = oldScript.waypoints;
            newScript.speed = oldScript.speed;
            newScript.rotationSpeed = oldScript.rotationSpeed;
            newScript.SetCurrentWaypointIndex(oldScript.GetCurrentWaypointIndex());
        }

        // 3. Afficher le nouveau train et masquer l'ancien
        newTrain.SetActive(true);
        oldTrain.SetActive(false);

        Debug.Log("Train remplacé avec succès par le modèle profilé !");
    }
}
