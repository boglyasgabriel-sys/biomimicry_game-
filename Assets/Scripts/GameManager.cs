using UnityEngine;
using System;
using System.Collections.Generic;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    // Ensemble des ID de quiz réussis (ex: "TrainNoise", "UrbanHeat", etc.)
    private HashSet<string> completedQuizzes = new HashSet<string>();

    [Header("Jauges (Satisfaction / Argent)")]
    [Tooltip("Nombre de bonnes réponses pour remplir la satisfaction (1/10 par bonne réponse)")]
    public int maxSatisfactionSteps = 10;
    [Tooltip("Nombre de réponses pour vider l'argent (1/15 par réponse, juste ou fausse)")]
    public int maxMoneySteps = 15;

    private int satisfactionSteps = 0; // commence à 0
    private int answersGiven = 0;      // argent = 1 - answersGiven / maxMoneySteps

    /// <summary>Valeur normalisée 0..1 de la satisfaction des habitants.</summary>
    public float Satisfaction => Mathf.Clamp01((float)satisfactionSteps / maxSatisfactionSteps);

    /// <summary>Valeur normalisée 0..1 de l'argent restant (commence plein).</summary>
    public float Money => Mathf.Clamp01(1f - (float)answersGiven / maxMoneySteps);

    /// <summary>Déclenché à chaque changement des jauges (satisfaction, argent).</summary>
    public event Action<float, float> OnStatsChanged;

    void Awake()
    {
        // Pattern Singleton persistant entre les scènes
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Enregistre un quiz comme complété
    /// </summary>
    public void MarkQuizCompleted(string quizID)
    {
        if (!completedQuizzes.Contains(quizID))
        {
            completedQuizzes.Add(quizID);
        }
    }

    /// <summary>
    /// Vérifie si un quiz a déjà été réussi
    /// </summary>
    public bool IsQuizCompleted(string quizID)
    {
        return completedQuizzes.Contains(quizID);
    }

    /// <summary>
    /// À appeler à chaque réponse donnée : chaque réponse coûte 1/15 de l'argent,
    /// une bonne réponse ajoute 1/10 de satisfaction.
    /// </summary>
    public void RegisterAnswer(bool isCorrect)
    {
        answersGiven = Mathf.Min(answersGiven + 1, maxMoneySteps);
        if (isCorrect)
            satisfactionSteps = Mathf.Min(satisfactionSteps + 1, maxSatisfactionSteps);

        OnStatsChanged?.Invoke(Satisfaction, Money);
    }
}
