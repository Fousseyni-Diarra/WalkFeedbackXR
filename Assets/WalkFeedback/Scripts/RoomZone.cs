using UnityEngine;

// Une pièce de la maison : un rectangle au sol, un nom et une lampe.
// La lampe s'allume doucement quand l'utilisateur entre et baisse quand il sort.
public class RoomZone : MonoBehaviour
{
    [SerializeField] WalkSpeedTracker tracker;
    [SerializeField] string roomName = "Pièce";
    [Tooltip("Largeur (x) et profondeur (z) de la pièce, en mètres. Le centre est la position de l'objet.")]
    [SerializeField] Vector2 size = new Vector2(4f, 4f);

    [Header("Lampe (option)")]
    [SerializeField] Light lamp;
    [SerializeField] float intensityInside = 4f;
    [SerializeField] float intensityOutside = 0.8f;

    public string RoomName => roomName;

    void Start()
    {
        if (tracker == null) tracker = FindAnyObjectByType<WalkSpeedTracker>();
    }

    void Update()
    {
        if (lamp == null) return;
        float wanted = Contains(tracker.HeadPosition) ? intensityInside : intensityOutside;
        lamp.intensity = Mathf.Lerp(lamp.intensity, wanted, Time.deltaTime * 4f);
    }

    // Vrai si le point est dans le rectangle de la pièce (on ignore la hauteur).
    public bool Contains(Vector3 point)
    {
        Vector3 d = point - transform.position;
        return Mathf.Abs(d.x) <= size.x / 2f && Mathf.Abs(d.z) <= size.y / 2f;
    }

    // Dessine le rectangle dans la vue Scene quand l'objet est sélectionné (aide au réglage).
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(transform.position + Vector3.up * 1.25f, new Vector3(size.x, 2.5f, size.y));
    }
}
