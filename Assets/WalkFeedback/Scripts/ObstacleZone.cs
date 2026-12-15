using System;
using UnityEngine;

// Étape 6 — Un obstacle (pilier à contourner, poutre sous laquelle se baisser…).
// Le corps est vu comme un cylindre qui va du sol jusqu'au sommet de la tête.
// Quand la tête a dépassé l'obstacle : « franchi » si le corps ne l'a jamais touché, sinon « touché ».
public class ObstacleZone : MonoBehaviour
{
    [SerializeField] WalkSpeedTracker tracker;
    [SerializeField] string obstacleName = "Obstacle";
    [Tooltip("Rayon du corps (m).")]
    [SerializeField] float bodyRadius = 0.25f;
    [Tooltip("Hauteur du sommet du crâne au-dessus des yeux (m).")]
    [SerializeField] float headTop = 0.1f;

    [SerializeField] Color touchedColor = new Color(1f, 0.15f, 0.15f);
    [SerializeField] Color passedColor = new Color(0.2f, 0.9f, 0.3f);

    // Envoyé à tous ceux qui écoutent (HUD, journal, session) : (obstacle, touché ?)
    public static event Action<ObstacleZone, bool> Passed;

    public string ObstacleName => obstacleName;

    Renderer[] parts;   // les morceaux visibles de l'obstacle
    bool touched;       // le corps a-t-il touché l'obstacle ?
    bool done;          // résultat déjà envoyé ?

    void Start()
    {
        if (tracker == null) tracker = FindAnyObjectByType<WalkSpeedTracker>();
        parts = GetComponentsInChildren<Renderer>();
    }

    void Update()
    {
        if (done) return;
        Vector3 head = tracker.HeadPosition;
        float farEdgeZ = float.MinValue;

        foreach (Renderer part in parts)
        {
            Bounds b = part.bounds; // la boîte qui entoure le morceau
            farEdgeZ = Mathf.Max(farEdgeZ, b.max.z);

            // Distance horizontale entre la tête et la boîte (0 si on est au-dessus/dedans).
            float dx = Mathf.Max(b.min.x - head.x, 0f, head.x - b.max.x);
            float dz = Mathf.Max(b.min.z - head.z, 0f, head.z - b.max.z);
            bool closeHorizontally = dx * dx + dz * dz < bodyRadius * bodyRadius;

            // Le corps va de y = 0 à y = tête + headTop : chevauche-t-il la boîte en hauteur ?
            bool overlapsVertically = head.y + headTop > b.min.y && b.max.y > 0f;

            if (closeHorizontally && overlapsVertically && !touched)
            {
                touched = true;
                SetColor(touchedColor); // rouge tout de suite
            }
        }

        // La tête a dépassé l'obstacle : on annonce le résultat une seule fois.
        if (head.z > farEdgeZ + bodyRadius)
        {
            done = true;
            if (!touched) SetColor(passedColor);
            Passed?.Invoke(this, touched);
        }
    }

    void SetColor(Color c)
    {
        foreach (Renderer part in parts)
        {
            part.material.SetColor("_BaseColor", c);
            part.material.SetColor("_EmissionColor", c * 0.6f);
        }
    }
}
