using System;
using UnityEngine;

// Amélioration — Une « séance » de marche, du départ à l'arrivée.
// Couloir : départ à la ligne verte, arrivée à la ligne blanche.
// Maison (si « route » est rempli) : départ au premier point du parcours, arrivée au dernier.
// Calcule le bilan : durée, vitesse moyenne, % du temps dans la plage cible, obstacles.
public class WalkSession : MonoBehaviour
{
    public enum State { Waiting, Walking, Finished }

    [SerializeField] WalkSpeedTracker tracker;
    [SerializeField] SpeedFeedback feedback;
    [SerializeField] StepDetector steps;
    [Tooltip("Parcours de la maison. Vide = on utilise les lignes du couloir.")]
    [SerializeField] RouteGuide route;
    [SerializeField] float startZ = 2f;    // position de la ligne de départ
    [SerializeField] float finishZ = 28f;  // position de la ligne d'arrivée

    public State CurrentState { get; private set; } = State.Waiting;
    public float Duration { get; private set; }        // temps de marche (s)
    public float WalkedDistance { get; private set; }  // distance depuis le départ (m)
    public float TimeInRange { get; private set; }     // temps passé dans le vert (s)
    public int ObstaclesPassed { get; private set; }
    public int ObstaclesTouched { get; private set; }
    public int FurnitureContacts { get; private set; } // meubles ou murs touchés (maison)

    public int Steps { get; private set; }             // pas depuis le départ

    // Moyennes sur toute la séance.
    public float MeanCadence => Duration > 0f ? 60f * Steps / Duration : 0f;     // pas par minute
    public float MeanStepLength => Steps > 0 ? WalkedDistance / Steps : 0f;       // mètres
    public float MeanSpeed => Duration > 0f ? WalkedDistance / Duration : 0f;
    public float PercentInRange => Duration > 0f ? 100f * TimeInRange / Duration : 0f;

    public event Action Started;
    public event Action Finished;

    float distanceAtStart;
    int stepsAtStart;

    // OnEnable / OnDisable : on s'abonne aux obstacles, puis on se désabonne.
    void OnEnable()
    {
        ObstacleZone.Passed += OnObstaclePassed;
        FurnitureContact.Touched += OnFurnitureTouched;
    }

    void OnDisable()
    {
        ObstacleZone.Passed -= OnObstaclePassed;
        FurnitureContact.Touched -= OnFurnitureTouched;
    }

    void Start()
    {
        if (tracker == null) tracker = FindAnyObjectByType<WalkSpeedTracker>();
        if (feedback == null) feedback = FindAnyObjectByType<SpeedFeedback>();
        if (steps == null) steps = FindAnyObjectByType<StepDetector>();
    }

    void Update()
    {
        float z = tracker.HeadPosition.z;
        bool started = route != null ? route.CurrentIndex > 0 : z > startZ;
        bool arrived = route != null ? route.IsFinished : z > finishZ;

        if (CurrentState == State.Waiting && started)
        {
            CurrentState = State.Walking;
            distanceAtStart = tracker.Distance;
            stepsAtStart = steps.StepCount;
            Started?.Invoke();
        }
        else if (CurrentState == State.Walking)
        {
            Duration += Time.deltaTime;
            WalkedDistance = tracker.Distance - distanceAtStart;
            Steps = steps.StepCount - stepsAtStart;
            if (feedback.Zone == SpeedZone.Ok) TimeInRange += Time.deltaTime;

            if (arrived)
            {
                CurrentState = State.Finished;
                Finished?.Invoke();
            }
        }
    }

    void OnObstaclePassed(ObstacleZone obstacle, bool touched)
    {
        if (touched) ObstaclesTouched++;
        else ObstaclesPassed++;
    }

    void OnFurnitureTouched(string label)
    {
        if (CurrentState == State.Walking) FurnitureContacts++;
    }
}
