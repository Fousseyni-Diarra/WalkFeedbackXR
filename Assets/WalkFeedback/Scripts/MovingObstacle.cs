using UnityEngine;

// Un obstacle qui se déplace (chat, robot aspirateur) : il va de point en point, en boucle.
// Le contact avec l'utilisateur est détecté par FurnitureContact, posé sur le même objet.
public class MovingObstacle : MonoBehaviour
{
    [Tooltip("Les points du trajet. Après le dernier, il retourne au premier.")]
    [SerializeField] Transform[] path;
    [SerializeField] float speed = 0.5f;
    [Tooltip("Pause à chaque point (s).")]
    [SerializeField] float pause = 1f;

    int next;
    float waitUntil;

    void Start()
    {
        transform.position = path[0].position;
        next = 1 % path.Length;
    }

    void Update()
    {
        if (Time.timeSinceLevelLoad < waitUntil) return; // en pause

        Vector3 target = path[next].position;
        transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);

        // Il se tourne doucement vers sa destination.
        Vector3 direction = target - transform.position;
        if (direction.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), Time.deltaTime * 6f);
        else
        {
            next = (next + 1) % path.Length;
            waitUntil = Time.timeSinceLevelLoad + pause;
        }
    }
}
