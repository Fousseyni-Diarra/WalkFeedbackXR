using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

// Outil de test — Au clavier, la tête glisse sans osciller : il n'y a aucun pas à détecter.
// Ce script fait monter et descendre la tête comme pendant la marche, et compte les vrais pas simulés.
// On peut alors comparer avec StepDetector. Il se désactive tout seul sans simulateur (vrai casque).
public class SimulatedGait : MonoBehaviour
{
    [SerializeField] WalkSpeedTracker tracker;
    [Tooltip("L'objet « Camera Offset » du XR Origin : on le déplace verticalement.")]
    [SerializeField] Transform cameraOffset;
    [Tooltip("Amplitude (m) : la tête monte et descend de cette valeur.")]
    [SerializeField] float amplitude = 0.02f;
    [Tooltip("Longueur d'un pas (m) = base + facteur x vitesse. On allonge le pas en allant plus vite.")]
    [SerializeField] float baseLength = 0.35f;
    [SerializeField] float lengthPerSpeed = 0.3f;
    [Tooltip("Irrégularité : chaque pas est plus court ou plus long, au hasard, de ce pourcentage au maximum.")]
    [Range(0f, 30f)] [SerializeField] float irregularity = 5f;

    public int TrueSteps { get; private set; } // nombre de pas réellement simulés

    float phase;          // avancement dans le pas : 0 = début, 1 = fin
    float variation = 1f; // variation au hasard du pas en cours
    float strength;       // 0 = arrêté, 1 = en marche (transition douce)
    float applied;        // décalage vertical ajouté à l'image précédente

    void Start()
    {
        if (tracker == null) tracker = FindAnyObjectByType<WalkSpeedTracker>();
        if (FindAnyObjectByType<XRInteractionSimulator>() == null) enabled = false;
    }

    void Update()
    {
        float speed = tracker.Speed;
        bool walking = speed > 0.2f;
        strength = Mathf.MoveTowards(strength, walking ? 1f : 0f, Time.deltaTime * 4f);

        if (walking)
        {
            float length = (baseLength + lengthPerSpeed * speed) * variation;
            phase += speed * Time.deltaTime / length;
            if (phase >= 1f) // le pas est fini : on en commence un autre
            {
                phase -= 1f;
                TrueSteps++;
                variation = 1f + Random.Range(-irregularity, irregularity) / 100f;
            }
        }

        // Une montée et une descente par pas. On enlève l'ancien décalage avant d'ajouter le nouveau.
        float offset = amplitude * strength * Mathf.Sin(2f * Mathf.PI * phase);
        cameraOffset.localPosition += Vector3.up * (offset - applied);
        applied = offset;
    }
}
