using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

// Cette classe n'affiche plus que les images dans l'Inspector
[System.Serializable]
public class QuestionVisuals
{
    public string id; // ex: "TrainNoise", "Flooding"
    
    [Header("Images Dynamiques")]
    public Sprite contextImage;
    public Sprite quizBackgroundImage;
    public Sprite solutionImage;
}

// Cette classe sert uniquement au code interne pour stocker les textes en dur
public class QuestionTextData
{
    public string questionText;
    public string[] options;
    public int correctAnswerIndex;
}

public class QuizManager : MonoBehaviour
{
    public static QuizManager Instance { get; private set; }

    [Header("1. Fenêtre CONTEXTE")]
    public GameObject contextWindow;
    public Image contextImageDisplay;
    public Button continueButton;

    [Header("2. Fenêtre QUIZ")]
    public GameObject quizWindow;
    public Image quizBackgroundImageDisplay;
    public TextMeshProUGUI questionText;
    public Button[] optionButtons;
    public TextMeshProUGUI[] optionTexts;

    [Header("3. Fenêtre SOLUTION")]
    public GameObject solutionWindow;
    public Image solutionImageDisplay;
    public Button closeSolutionButton;

    [Header("Gestionnaires de remplacement 3D")]
    public TrainReplacer trainReplacer; 
    public FloodingReplacer floodingReplacer;
    public UrbanHeatReplacer urbanHeatReplacer;
    public GlareReplacer glareReplacer;
    public TrafficReplacer trafficReplacer;
    public HeatLossReplacer heatLossReplacer;
    public AdhesiveReplacer adhesiveReplacer;
    public VentilationReplacer ventilationReplacer;
    public WildfiresReplacer wildfiresReplacer;
    public WindowStrikesReplacer windowStrikesReplacer;

    /// <summary>Vrai si la fenêtre de contexte ou de solution (images plein écran) est affichée.</summary>
    public bool IsContextOrSolutionOpen =>
        (contextWindow != null && contextWindow.activeSelf) ||
        (solutionWindow != null && solutionWindow.activeSelf);

    /// <summary>Vrai si une des fenêtres du quiz (contexte, quiz ou solution) est affichée.</summary>
    public bool IsQuizOpen =>
        (contextWindow != null && contextWindow.activeSelf) ||
        (quizWindow != null && quizWindow.activeSelf) ||
        (solutionWindow != null && solutionWindow.activeSelf);

    [Header("Images des Questions (Remplir ici)")]
    // La liste de l'Inspector ne demandera plus que l'ID et les 3 images
    public List<QuestionVisuals> questionsVisualsList = new List<QuestionVisuals>();

    // Le dictionnaire invisible qui stocke les textes en dur
    private Dictionary<string, QuestionTextData> questionsTextDictionary = new Dictionary<string, QuestionTextData>();
    
    private int correctAnswerIndex;
    private QuizTrigger currentTrigger;
    private string currentQuestionID;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            InitializeQuestions();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    IEnumerator Start()
    {
        if (continueButton != null)
        {
            continueButton.onClick.RemoveAllListeners();
            continueButton.onClick.AddListener(ProceedToQuiz);
        }

        if (closeSolutionButton != null)
        {
            closeSolutionButton.onClick.RemoveAllListeners();
            closeSolutionButton.onClick.AddListener(CloseSolution);
        }

        if (contextWindow != null) contextWindow.SetActive(false);
        if (quizWindow != null) quizWindow.SetActive(false);
        if (solutionWindow != null) solutionWindow.SetActive(false);

        yield return null;
        CheckCompletedTriggersInScene();
    }

    void CheckCompletedTriggersInScene()
    {
        QuizTrigger[] triggers = FindObjectsByType<QuizTrigger>(FindObjectsSortMode.None);
        foreach (QuizTrigger trigger in triggers)
        {
            string rawId = string.IsNullOrEmpty(trigger.customQuestionID) ? trigger.gameObject.name : trigger.customQuestionID;
            string id = rawId.Trim();

            if (GameManager.Instance != null && GameManager.Instance.IsQuizCompleted(id))
            {
                ApplySceneChangesFor(id);
                trigger.gameObject.SetActive(false);
            }
        }
    }

    // Les textes et réponses sont stockés ici en dur
    void InitializeQuestions()
    {
        questionsTextDictionary.Clear();
        AddQuestionText("TrainNoise", "How can we reduce train noise during winter?", new string[] { "Kingfisher beak shape", "Wall moss with lichens", "Infrasound like elephants" }, 0);
        AddQuestionText("UrbanHeat", "How can urban heat issues be solved in summer?", new string[] { "Shark skin micro-grooves", "Termite mound construction", "Sand fox burrows" }, 1);
        AddQuestionText("Flooding", "What biomimetic solution can prevent winter flooding?", new string[] { "Mole gallery", "Lotus leaf / reptile skin", "Elevated roads" }, 1);
        AddQuestionText("Glare", "How can we prevent glare and reflections in summer?", new string[] { "Moth eye structure", "Chameleon skin", "Fish scales" }, 0);
        AddQuestionText("TrafficJams", "How can traffic congestion be optimized in winter?", new string[] { "Honeybee dance", "Beaver damming", "Slime mold / ant algorithm" }, 2);
        AddQuestionText("HeatLoss", "What animal mechanism helps limit heat loss in winter?", new string[] { "Peacock feathers", "Polar bear fur", "Hedgehog spines" }, 1);
        AddQuestionText("WindowStrikes", "How can window facades prevent bird collisions in summer?", new string[] { "Spider web pattern", "Raptor silhouettes", "Peacock tail pattern" }, 0);
        AddQuestionText("Ventilation", "How can we improve airflow in narrow streets during summer?", new string[] { "Porous marine sponge", "Shell spiral model", "Beehive structure" }, 1);
        AddQuestionText("Wildfires", "How can recurring wildfires be prevented in summer?", new string[] { "Badger underbrush clearing", "Meerkat group vigilance", "Insect-inspired detectors" }, 2);
        AddQuestionText("Adhesive", "What biological model inspires strong winter adhesives?", new string[] { "Gecko feet", "Sequoia sap", "Leech suckers" }, 0);
    }

    // Applique la modification 3D associée à un quiz réussi (bonne réponse ou rechargement de scène)
    void ApplySceneChangesFor(string id)
    {
        if (id == "TrainNoise" && trainReplacer != null) trainReplacer.ReplaceTrainModel();
        else if (id == "Flooding" && floodingReplacer != null) floodingReplacer.ReplaceFloodingEnvironment();
        else if (id == "UrbanHeat" && urbanHeatReplacer != null) urbanHeatReplacer.ApplyUrbanHeatSolution();
        else if (id == "Glare" && glareReplacer != null) glareReplacer.ApplyGlareSolution();
        else if (id == "TrafficJams" && trafficReplacer != null) trafficReplacer.ReplaceTrafficEnvironment();
        else if (id == "HeatLoss" && heatLossReplacer != null) heatLossReplacer.ReplaceHeatLossEnvironment();
        else if (id == "Adhesive" && adhesiveReplacer != null) adhesiveReplacer.ReplaceAdhesiveEnvironment();
        else if (id == "Ventilation" && ventilationReplacer != null) ventilationReplacer.ReplaceVentilationEnvironment();
        else if (id == "Wildfires" && wildfiresReplacer != null) wildfiresReplacer.ReplaceWildfiresEnvironment();
        else if (id == "WindowStrikes" && windowStrikesReplacer != null) windowStrikesReplacer.ReplaceWindowStrikesEnvironment();
    }

    void AddQuestionText(string id, string text, string[] options, int correctIndex)
    {
        QuestionTextData q = new QuestionTextData { questionText = text, options = options, correctAnswerIndex = correctIndex };
        if (!questionsTextDictionary.ContainsKey(id)) questionsTextDictionary.Add(id, q);
    }

    public void TriggerQuizByName(string questionID, QuizTrigger trigger)
    {
        if (string.IsNullOrWhiteSpace(questionID))
        {
            Debug.LogError("ID de question vide ou nul reçu par QuizManager !");
            return;
        }

        // Sécurité au cas où le dictionnaire n'aurait pas encore été initialisé
        if (questionsTextDictionary.Count == 0)
        {
            InitializeQuestions();
        }

        // Nettoyage des espaces invisibles avant/après l'ID
        string cleanID = questionID.Trim();

        // 1. On récupère les textes depuis le dictionnaire codé en dur
        if (questionsTextDictionary.TryGetValue(cleanID, out QuestionTextData textData))
        {
            currentTrigger = trigger;
            currentQuestionID = cleanID;
            correctAnswerIndex = textData.correctAnswerIndex;

            if (questionText != null) questionText.text = textData.questionText;

            for (int i = 0; i < optionButtons.Length; i++)
            {
                if (i < textData.options.Length)
                {
                    if (optionButtons[i] != null)
                    {
                        optionButtons[i].gameObject.SetActive(true);
                        int index = i;
                        optionButtons[i].onClick.RemoveAllListeners();
                        optionButtons[i].onClick.AddListener(() => OnOptionSelected(index));
                    }
                    if (i < optionTexts.Length && optionTexts[i] != null)
                    {
                        optionTexts[i].text = textData.options[i];
                    }
                }
                else if (optionButtons[i] != null)
                {
                    optionButtons[i].gameObject.SetActive(false);
                }
            }

            // 2. On récupère les images depuis l'Inspector (en ignorant aussi les espaces éventuels)
            QuestionVisuals visuals = questionsVisualsList.Find(v => v.id != null && v.id.Trim() == cleanID);
            if (visuals != null)
            {
                if (contextImageDisplay != null) contextImageDisplay.sprite = visuals.contextImage;
                if (quizBackgroundImageDisplay != null) quizBackgroundImageDisplay.sprite = visuals.quizBackgroundImage;
                if (solutionImageDisplay != null) solutionImageDisplay.sprite = visuals.solutionImage;
            }
            else
            {
                Debug.LogWarning($"Aucune image configurée dans l'Inspector pour l'ID : '{cleanID}'");
            }

            // On lance la séquence
            if (contextWindow != null) contextWindow.SetActive(true);
            if (quizWindow != null) quizWindow.SetActive(false);
            if (solutionWindow != null) solutionWindow.SetActive(false);
        }
        else
        {
            Debug.LogError($"Aucun texte trouvé pour l'ID : '{cleanID}' dans le code en dur !");
        }
    }

    public void ProceedToQuiz()
    {
        if (contextWindow != null) contextWindow.SetActive(false);
        if (quizWindow != null) quizWindow.SetActive(true);
    }

    void OnOptionSelected(int selectedIndex)
    {
        bool isCorrect = selectedIndex == correctAnswerIndex;
        if (isCorrect) SfxPlayer.PlayRightAnswer();
        else SfxPlayer.PlayWrongAnswer();

        // Jauges : chaque réponse coûte de l'argent, une bonne réponse augmente la satisfaction
        // (on ne compte pas un quiz déjà réussi une seconde fois)
        if (GameManager.Instance != null && !GameManager.Instance.IsQuizCompleted(currentQuestionID))
            GameManager.Instance.RegisterAnswer(isCorrect);

        if (isCorrect)
        {
            if (quizWindow != null) quizWindow.SetActive(false);
            if (solutionWindow != null) solutionWindow.SetActive(true);

            if (GameManager.Instance != null) GameManager.Instance.MarkQuizCompleted(currentQuestionID);

            ApplySceneChangesFor(currentQuestionID);

            if (currentTrigger != null) currentTrigger.OnQuestionAnsweredCorrectly();
        }
        else
        {
            Debug.Log("Wrong answer, try again!");
        }
    }

    public void CloseSolution()
    {
        if (solutionWindow != null) solutionWindow.SetActive(false);
    }
}