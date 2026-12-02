using UnityEngine;

/// <summary>
/// Effets sonores du jeu (clic sur un point d'intérêt, bonne / mauvaise réponse).
/// Persistant entre les scènes : à placer dans chaque scène, la première instance survit.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class SfxPlayer : MonoBehaviour
{
    public static SfxPlayer Instance { get; private set; }

    [Header("Sons")]
    public AudioClip click;
    public AudioClip rightAnswer;
    public AudioClip wrongAnswer;

    [Header("Volumes")]
    [Range(0f, 1f)] public float clickVolume = 1f;
    [Range(0f, 1f)] public float rightAnswerVolume = 1f;
    [Range(0f, 1f)] public float wrongAnswerVolume = 0.5f;

    AudioSource source;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        source = GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
        source.ignoreListenerPause = true;
    }

    public static void PlayClick() { if (Instance != null) Instance.Play(Instance.click, Instance.clickVolume); }
    public static void PlayRightAnswer() { if (Instance != null) Instance.Play(Instance.rightAnswer, Instance.rightAnswerVolume); }
    public static void PlayWrongAnswer() { if (Instance != null) Instance.Play(Instance.wrongAnswer, Instance.wrongAnswerVolume); }

    void Play(AudioClip clip, float volume)
    {
        if (clip != null && source != null) source.PlayOneShot(clip, volume);
    }
}
