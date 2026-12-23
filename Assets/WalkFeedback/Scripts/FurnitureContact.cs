using System;
using UnityEngine;

// Un meuble (ou les murs) : détecte quand le corps le touche.
// Même idée que ObstacleZone, mais on peut arriver de tous les côtés et le toucher plusieurs fois.
public class FurnitureContact : MonoBehaviour
{
    [SerializeField] WalkSpeedTracker tracker;
    [SerializeField] string label = "Meuble";
    [Tooltip("Rayon du corps (m).")]
    [SerializeField] float bodyRadius = 0.2f;
    [Tooltip("Hauteur du sommet du crâne au-dessus des yeux (m).")]
    [SerializeField] float headTop = 0.1f;
    [Tooltip("Temps sans contact avant de pouvoir compter un nouveau contact (s).")]
    [SerializeField] float rearmDelay = 0.5f;
    [Tooltip("Le meuble devient rouge pendant le contact.")]
    [SerializeField] bool colorOnTouch = true;
    [SerializeField] Color touchedColor = new Color(1f, 0.15f, 0.15f);

    public static event Action<string> Touched; // envoyé avec le nom du meuble

    Renderer[] parts;
    Color[] normalColors;
    bool inContact;
    float lastContactTime;

    void Start()
    {
        if (tracker == null) tracker = FindAnyObjectByType<WalkSpeedTracker>();
        parts = GetComponentsInChildren<Renderer>();
        normalColors = new Color[parts.Length];
        for (int i = 0; i < parts.Length; i++)
            normalColors[i] = parts[i].sharedMaterial.GetColor("_BaseColor");
    }

    void Update()
    {
        bool touching = false;
        foreach (Renderer part in parts)
            if (BodyTouches(part.bounds)) touching = true;

        if (touching)
        {
            lastContactTime = Time.time;
            if (!inContact)               // début du contact : on compte une seule fois
            {
                inContact = true;
                SetColors(true);
                Touched?.Invoke(label);
            }
        }
        else if (inContact && Time.time > lastContactTime + rearmDelay)
        {
            inContact = false;            // le contact est vraiment fini
            SetColors(false);
        }
    }

    // Le corps est un cylindre du sol au sommet de la tête : touche-t-il cette boîte ?
    bool BodyTouches(Bounds b)
    {
        Vector3 head = tracker.HeadPosition;
        float dx = Mathf.Max(b.min.x - head.x, 0f, head.x - b.max.x);
        float dz = Mathf.Max(b.min.z - head.z, 0f, head.z - b.max.z);
        bool close = dx * dx + dz * dz < bodyRadius * bodyRadius;
        bool sameHeight = head.y + headTop > b.min.y && b.max.y > 0f;
        return close && sameHeight;
    }

    void SetColors(bool touched)
    {
        if (!colorOnTouch) return;
        for (int i = 0; i < parts.Length; i++)
            parts[i].material.SetColor("_BaseColor", touched ? touchedColor : normalColors[i]);
    }
}
