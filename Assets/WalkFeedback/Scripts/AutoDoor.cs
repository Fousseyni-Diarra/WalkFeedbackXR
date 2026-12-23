using UnityEngine;

// Porte automatique : elle s'ouvre quand l'utilisateur approche et se referme derrière lui.
// L'objet qui porte ce script est la charnière (le pivot) ; le panneau est son enfant.
public class AutoDoor : MonoBehaviour
{
    [SerializeField] WalkSpeedTracker tracker;
    [Tooltip("Le milieu de l'ouverture, pour mesurer la distance.")]
    [SerializeField] Transform center;
    [SerializeField] float openDistance = 1.6f;
    [SerializeField] float openAngle = 95f;
    [Tooltip("Vitesse d'ouverture (degrés par seconde).")]
    [SerializeField] float speed = 160f;

    float angle; // angle actuel : 0 = fermée

    void Start()
    {
        if (tracker == null) tracker = FindAnyObjectByType<WalkSpeedTracker>();
    }

    void Update()
    {
        Vector3 d = tracker.HeadPosition - center.position;
        d.y = 0f;
        float wanted = d.magnitude < openDistance ? openAngle : 0f;
        angle = Mathf.MoveTowards(angle, wanted, speed * Time.deltaTime);
        transform.localRotation = Quaternion.Euler(0f, angle, 0f);
    }
}
