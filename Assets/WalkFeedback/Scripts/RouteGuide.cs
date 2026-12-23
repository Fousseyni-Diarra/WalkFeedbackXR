using System;
using UnityEngine;

// Guide l'utilisateur dans la maison : une liste de points à atteindre dans l'ordre.
// Une ligne lumineuse au sol montre le chemin et un disque marque le prochain point.
[RequireComponent(typeof(LineRenderer))]
public class RouteGuide : MonoBehaviour
{
    [SerializeField] WalkSpeedTracker tracker;
    [Tooltip("Les points du parcours, dans l'ordre. Un nom qui commence par « Passage » n'est pas affiché.")]
    [SerializeField] Transform[] points;
    [Tooltip("Distance (m) à laquelle un point est considéré comme atteint.")]
    [SerializeField] float reachDistance = 0.5f;
    [Tooltip("Combien de points la ligne montre à l'avance.")]
    [SerializeField] int pointsAhead = 3;
    [Tooltip("Le disque posé sur le prochain point.")]
    [SerializeField] Transform marker;

    public int CurrentIndex { get; private set; }  // numéro du prochain point
    public bool IsFinished => CurrentIndex >= points.Length;
    public event Action<string> Reached;           // envoyé avec le nom du point atteint

    LineRenderer line;

    void Start()
    {
        if (tracker == null) tracker = FindAnyObjectByType<WalkSpeedTracker>();
        line = GetComponent<LineRenderer>();
    }

    void Update()
    {
        if (IsFinished)
        {
            line.positionCount = 0;                  // parcours fini : plus de ligne
            if (marker != null) marker.gameObject.SetActive(false);
            return;
        }

        Vector3 feet = OnFloor(tracker.HeadPosition);
        Vector3 target = OnFloor(points[CurrentIndex].position);

        // 1) Point atteint ? On passe au suivant.
        if (Vector3.Distance(feet, target) < reachDistance)
        {
            string reachedName = points[CurrentIndex].name;
            CurrentIndex++;
            Reached?.Invoke(reachedName);
            return;
        }

        // 2) Ligne au sol : des pieds jusqu'aux prochains points.
        int count = Mathf.Min(pointsAhead, points.Length - CurrentIndex);
        line.positionCount = count + 1;
        line.SetPosition(0, feet);
        for (int i = 0; i < count; i++)
            line.SetPosition(i + 1, OnFloor(points[CurrentIndex + i].position));

        // 3) Le disque « respire » (grandit et rétrécit) pour attirer l'œil.
        if (marker != null)
        {
            float s = 0.5f + 0.08f * Mathf.Sin(Time.time * 4f);
            marker.position = target;
            marker.localScale = new Vector3(s, 0.01f, s);
        }
    }

    // Nom de la prochaine étape importante (on saute les simples passages).
    public string NextName()
    {
        for (int i = CurrentIndex; i < points.Length; i++)
            if (!points[i].name.StartsWith("Passage")) return points[i].name;
        return "";
    }

    // Distance restante en suivant la ligne, jusqu'à la fin du parcours.
    public float RemainingDistance()
    {
        float total = 0f;
        Vector3 from = OnFloor(tracker.HeadPosition);
        for (int i = CurrentIndex; i < points.Length; i++)
        {
            Vector3 to = OnFloor(points[i].position);
            total += Vector3.Distance(from, to);
            from = to;
        }
        return total;
    }

    // Ramène un point juste au-dessus du sol.
    static Vector3 OnFloor(Vector3 p) { return new Vector3(p.x, 0.02f, p.z); }
}
