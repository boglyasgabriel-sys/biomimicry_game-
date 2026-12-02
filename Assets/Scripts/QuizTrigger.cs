using UnityEngine;

[RequireComponent(typeof(Collider))]
public class QuizTrigger : MonoBehaviour
{
    [Header("ID de la question")]
    [Tooltip("Laisse vide si l'objet s'appelle exactement comme l'ID (ex: TrainNoise)")]
    public string customQuestionID = "";

    private void OnMouseDown()
    {
        // Pas de nouveau quiz pendant le Game Over ou si un quiz est déjà ouvert
        if (GameManager.Instance != null && (GameManager.Instance.IsGameOver || GameManager.Instance.IsGameWon)) return;
        if (GameIntroUI.IsShowing) return;
        if (QuizManager.Instance != null && QuizManager.Instance.IsQuizOpen) return;

        // Trim : un espace en trop dans l'Inspector ("Glare ") empêcherait de trouver la question
        string idToUse = (string.IsNullOrWhiteSpace(customQuestionID) ? gameObject.name : customQuestionID).Trim();

        if (QuizManager.Instance != null)
        {
            SfxPlayer.PlayClick();
            QuizManager.Instance.TriggerQuizByName(idToUse, this);
        }
    }

    public void OnQuestionAnsweredCorrectly()
    {
        gameObject.SetActive(false); // Le point d'exclamation disparaît après la bonne réponse
    }
}