using UnityEngine;

// Étape 5 — Des particules flottent autour de l'utilisateur et défilent
// pour l'inciter à changer de vitesse (principe du « flux optique ») :
//  - trop lent   -> les particules partent vers l'avant (on a envie de les suivre) ;
//  - trop rapide -> elles arrivent vers lui (sensation d'aller plus vite, on ralentit) ;
//  - dans la plage -> elles flottent presque immobiles.
[RequireComponent(typeof(ParticleSystem))]
public class ParticleFlowController : MonoBehaviour
{
    [SerializeField] WalkSpeedTracker tracker;
    [SerializeField] SpeedFeedback feedback;

    [Tooltip("Vitesse du flux par m/s d'écart à la vitesse cible.")]
    [SerializeField] float gain = 3f;
    [Tooltip("Vitesse maximale du flux (m/s).")]
    [SerializeField] float maxFlow = 3f;
    [Tooltip("Distance devant la tête où se trouve le centre du nuage.")]
    [SerializeField] float aheadDistance = 2f;

    ParticleSystem particles;
    float flow; // vitesse actuelle du flux le long du couloir (m/s), + = vers l'avant

    void Start()
    {
        if (tracker == null) tracker = FindAnyObjectByType<WalkSpeedTracker>();
        if (feedback == null) feedback = FindAnyObjectByType<SpeedFeedback>();
        particles = GetComponent<ParticleSystem>();
    }

    void Update()
    {
        // 1) Le nuage suit l'utilisateur (seulement en z, le long du couloir).
        Vector3 head = tracker.HeadPosition;
        transform.position = new Vector3(0f, 1.2f, head.z + aheadDistance);

        // 2) Flux voulu : proportionnel à l'écart entre la vitesse cible et la vitesse réelle.
        float wanted = 0f;
        if (feedback.Zone == SpeedZone.Warning || feedback.Zone == SpeedZone.Bad)
            wanted = Mathf.Clamp((feedback.TargetSpeed - tracker.Speed) * gain, -maxFlow, maxFlow);
        flow = Mathf.Lerp(flow, wanted, Time.deltaTime * 2f); // transition douce

        // 3) On applique le flux et la couleur au système de particules.
        var velocity = particles.velocityOverLifetime;
        velocity.z = new ParticleSystem.MinMaxCurve(flow);

        var main = particles.main;
        main.startColor = feedback.CurrentColor;
    }
}
