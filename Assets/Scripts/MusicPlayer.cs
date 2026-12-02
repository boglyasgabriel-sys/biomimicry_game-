using UnityEngine;

/// <summary>
/// Musique de fond jouée en boucle pendant toute la partie.
/// Persistante entre les scènes (DontDestroyOnLoad) : pas de coupure au changement de saison.
/// À placer dans chaque scène : la première instance survit, les copies des scènes suivantes se détruisent.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class MusicPlayer : MonoBehaviour
{
    public static MusicPlayer Instance { get; private set; }

    public AudioClip music;
    [Range(0f, 1f)] public float volume = 0.5f;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject); // la musique tourne déjà : on ne la relance pas
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        AudioSource source = GetComponent<AudioSource>();
        source.clip = music;
        source.loop = true;
        source.volume = volume;
        source.playOnAwake = false;
        source.spatialBlend = 0f; // son 2D, indépendant de la caméra
        source.ignoreListenerPause = true;
        if (music != null) source.Play();
    }
}
