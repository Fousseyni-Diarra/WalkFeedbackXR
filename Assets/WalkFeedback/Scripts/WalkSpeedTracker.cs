using UnityEngine;

// Étape 3 — Mesure la vitesse de marche et la distance parcourue
// à partir de la position de la tête (la caméra du casque).
public class WalkSpeedTracker : MonoBehaviour
{
    [Tooltip("La tête de l'utilisateur. Si vide : la caméra principale.")]
    [SerializeField] Transform head;

    [Tooltip("On mesure le déplacement toutes les X secondes (pas à chaque image : trop bruité).")]
    [SerializeField] float sampleInterval = 0.1f;

    [Tooltip("Temps de lissage de la vitesse (s). Plus grand = valeur plus calme.")]
    [SerializeField] float smoothingTime = 0.4f;

    [Tooltip("Si la tête saute de plus que ça entre deux mesures (reset, téléport), on ignore ce saut.")]
    [SerializeField] float maxJump = 1f;

    // Valeurs lisibles par les autres scripts (mais modifiables seulement ici).
    public float Speed { get; private set; }     // vitesse lissée, en m/s
    public float RawSpeed { get; private set; }  // vitesse brute de la dernière mesure
    public float Distance { get; private set; }  // distance totale, en m
    public Vector3 HeadPosition => head != null ? head.position : Vector3.zero;

    // Direction du regard, à plat (sans monter ni descendre).
    public Vector3 HeadForward
    {
        get
        {
            if (head == null) return Vector3.forward;
            Vector3 f = head.forward;
            f.y = 0f;
            return f.sqrMagnitude > 0.001f ? f.normalized : Vector3.forward;
        }
    }

    Vector3 lastPosition;   // position au sol lors de la mesure précédente
    bool hasLastPosition;   // faux tant qu'on n'a pas encore de première mesure
    float timer;            // temps écoulé depuis la mesure précédente

    // Start : appelé une fois, au lancement du jeu.
    void Start()
    {
        if (head == null && Camera.main != null)
            head = Camera.main.transform;
    }

    // Update : appelé à chaque image (environ 60 à 100 fois par seconde).
    void Update()
    {
        if (head == null) return;

        // On ne garde que le déplacement au sol (x, z) : se baisser n'est pas marcher.
        Vector3 position = head.position;
        position.y = 0f;

        if (!hasLastPosition)
        {
            lastPosition = position;
            hasLastPosition = true;
            return;
        }

        // On attend qu'il se soit écoulé assez de temps avant de mesurer.
        timer += Time.deltaTime;
        if (timer < sampleInterval) return;

        float step = Vector3.Distance(position, lastPosition); // mètres parcourus depuis la mesure d'avant
        lastPosition = position;
        float elapsed = timer;
        timer = 0f;

        if (step > maxJump) return; // saut anormal : on ne le compte pas

        RawSpeed = step / elapsed;  // vitesse = distance / temps
        Distance += step;

        // Lissage : on rapproche doucement la vitesse affichée de la vitesse mesurée.
        Speed = Mathf.Lerp(Speed, RawSpeed, Mathf.Clamp01(elapsed / smoothingTime));
    }
}
