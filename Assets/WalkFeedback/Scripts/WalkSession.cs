using System;
using UnityEngine;

// Amélioration — Une « séance » de marche : départ à la ligne verte, arrivée à la ligne blanche.
// Calcule le bilan : durée, vitesse moyenne, % du temps dans la plage cible, obstacles.
public class WalkSession : MonoBehaviour
{
    public enum State { Waiting, Walking, Finished }

    [SerializeField] WalkSpeedTracker tracker;
    [SerializeField] SpeedFeedback feedback;
    [SerializeField] float startZ = 2f;    // position de la ligne de départ
    [SerializeField] float finishZ = 28f;  // position de la ligne d'arrivée

    public State CurrentState { get; private set; } = State.Waiting;
    public float Duration { get; private set; }        // temps de marche (s)
    public float WalkedDistance { get; private set; }  // distance depuis le départ (m)
    public float TimeInRange { get; private set; }     // temps passé dans le vert (s)
    public int ObstaclesPassed { get; private set; }
    public int ObstaclesTouched { get; private set; }

    public float MeanSpeed => Duration > 0f ? WalkedDistance / Duration : 0f;
    public float PercentInRange => Duration > 0f ? 100f * TimeInRange / Duration : 0f;

    public event Action Started;
    public event Action Finished;

    float distanceAtStart;

    // OnEnable / OnDisable : on s'abonne aux obstacles, puis on se désabonne.
    void OnEnable() { ObstacleZone.Passed += OnObstaclePassed; }
    void OnDisable() { ObstacleZone.Passed -= OnObstaclePassed; }

    void Start()
    {
        if (tracker == null) tracker = FindAnyObjectByType<WalkSpeedTracker>();
        if (feedback == null) feedback = FindAnyObjectByType<SpeedFeedback>();
    }

    void Update()
    {
        float z = tracker.HeadPosition.z;

        if (CurrentState == State.Waiting && z > startZ)
        {
            CurrentState = State.Walking;
            distanceAtStart = tracker.Distance;
            Started?.Invoke();
        }
        else if (CurrentState == State.Walking)
        {
            Duration += Time.deltaTime;
            WalkedDistance = tracker.Distance - distanceAtStart;
            if (feedback.Zone == SpeedZone.Ok) TimeInRange += Time.deltaTime;

            if (z > finishZ)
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
}
