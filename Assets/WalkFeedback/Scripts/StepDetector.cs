using System;
using System.Collections.Generic;
using UnityEngine;

// Analyse de la marche : compte les pas à partir de l'oscillation verticale de la tête.
// Quand on marche, la tête monte et descend une fois par pas (quelques centimètres).
public class StepDetector : MonoBehaviour
{
    [SerializeField] WalkSpeedTracker tracker;

    [Header("Filtre")]
    [Tooltip("Lissage court (s) : enlève le bruit.")]
    [SerializeField] float fastTime = 0.04f;
    [Tooltip("Lissage long (s) : donne la hauteur moyenne de la tête.")]
    [SerializeField] float slowTime = 0.6f;

    [Header("Détection")]
    [Tooltip("L'oscillation doit dépasser cette hauteur (m) pour compter.")]
    [SerializeField] float threshold = 0.004f;
    [Tooltip("Temps minimal entre deux pas (s).")]
    [SerializeField] float minInterval = 0.25f;
    [Tooltip("Au-delà de ce temps (s) sans pas, on considère que la marche s'est interrompue.")]
    [SerializeField] float maxInterval = 1.5f;
    [Tooltip("En dessous de cette vitesse (m/s), on ne compte pas : se baisser n'est pas marcher.")]
    [SerializeField] float minSpeed = 0.2f;
    [Tooltip("Nombre de pas utilisés pour calculer la cadence.")]
    [SerializeField] int window = 6;

    public int StepCount { get; private set; }
    public float Cadence { get; private set; }     // pas par minute (0 = pas de marche)
    public float StepLength { get; private set; }  // longueur moyenne d'un pas (m)
    public float Variability { get; private set; } // irrégularité du rythme en % (0 = parfaitement régulier)
    public event Action Stepped;

    readonly List<float> intervals = new List<float>(); // durées des derniers pas (s)
    readonly List<float> lengths = new List<float>();   // longueurs des derniers pas (m)
    float fast, slow;       // les deux moyennes glissantes de la hauteur
    bool ready, headIsUp;
    float lastStepTime = -100f, lastStepDistance;

    void Start()
    {
        if (tracker == null) tracker = FindAnyObjectByType<WalkSpeedTracker>();
    }

    void Update()
    {
        float y = tracker.HeadPosition.y;
        if (!ready) { fast = slow = y; ready = true; return; }

        // 1) Oscillation = hauteur lissée - hauteur moyenne.
        fast = Mathf.Lerp(fast, y, 1f - Mathf.Exp(-Time.deltaTime / fastTime));
        slow = Mathf.Lerp(slow, y, 1f - Mathf.Exp(-Time.deltaTime / slowTime));
        float bounce = fast - slow;

        // 2) Un pas = la tête est montée, puis redescendue (deux seuils, pour ignorer les tremblements).
        if (bounce > threshold) headIsUp = true;
        else if (bounce < -threshold && headIsUp)
        {
            headIsUp = false;
            if (tracker.Speed > minSpeed && Time.time - lastStepTime > minInterval) AddStep();
        }

        // 3) Plus de pas depuis longtemps : la personne s'est arrêtée.
        if (Time.time - lastStepTime > maxInterval)
        {
            Cadence = 0f;
            intervals.Clear();
            lengths.Clear();
        }
    }

    void AddStep()
    {
        float interval = Time.time - lastStepTime;
        if (interval <= maxInterval) // le premier pas après un arrêt n'a pas de durée valable
        {
            Keep(intervals, interval);
            Keep(lengths, tracker.Distance - lastStepDistance);
            float mean = Mean(intervals);
            Cadence = 60f / mean;
            StepLength = Mean(lengths);
            Variability = 100f * Deviation(intervals, mean) / mean;
        }
        lastStepTime = Time.time;
        lastStepDistance = tracker.Distance;
        StepCount++;
        Stepped?.Invoke();
    }

    // Ajoute une valeur et ne garde que les dernières.
    void Keep(List<float> list, float value)
    {
        list.Add(value);
        if (list.Count > window) list.RemoveAt(0);
    }

    static float Mean(List<float> list)
    {
        float sum = 0f;
        foreach (float v in list) sum += v;
        return sum / list.Count;
    }

    // Écart-type : de combien les valeurs s'éloignent de leur moyenne.
    static float Deviation(List<float> list, float mean)
    {
        float sum = 0f;
        foreach (float v in list) sum += (v - mean) * (v - mean);
        return Mathf.Sqrt(sum / list.Count);
    }
}
