using UnityEngine;
using System;
using System.Collections.Generic;
using UnityEngine.SceneManagement;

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

    /// <summary>Vrai quand l'argent est tombé à 0 (écran Game Over affiché).</summary>
    public bool IsGameOver { get; private set; }

    /// <summary>Vrai quand la satisfaction a atteint 100 % (écran YOU WIN).</summary>
    public bool IsGameWon { get; private set; }

    /// <summary>Part de l'argent dépensée, 0..1.</summary>
    public float MoneySpent => 1f - Money;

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

        // Victoire prioritaire : si la dernière bonne réponse vide aussi le budget, le joueur a gagné
        if (!IsGameWon && satisfactionSteps >= maxSatisfactionSteps)
        {
            IsGameWon = true;
            WinUI.Show(); // s'affiche une fois la fenêtre de solution fermée
            return;
        }

        if (!IsGameOver && answersGiven >= maxMoneySteps)
        {
            IsGameOver = true;
            GameOverUI.Show();
        }
    }

    /// <summary>
    /// Recommence tout le jeu depuis le début : quiz, jauges, première scène,
    /// et séquence de lancement (présentation + tuto).
    /// </summary>
    public void RestartFromBeginning()
    {
        ResetState();
        GameIntroUI.AllowReplay();
        IntroController.AllowSkipOnNextLoad();
        SceneManager.LoadScene(0);
    }

    void ResetState()
    {
        completedQuizzes.Clear();
        satisfactionSteps = 0;
        answersGiven = 0;
        IsGameOver = false;
        IsGameWon = false;
        Time.timeScale = 1f;
        OnStatsChanged?.Invoke(Satisfaction, Money);
    }

    /// <summary>
    /// Remet à zéro tous les quiz et les jauges, puis recharge la scène courante
    /// (ce qui annule aussi les remplacements 3D : train, inondation, chaleur urbaine...).
    /// </summary>
    public void ResetGame()
    {
        ResetState();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
