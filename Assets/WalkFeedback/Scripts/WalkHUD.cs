using TMPro;
using UnityEngine;

// Affichage tête haute (HUD) : un petit panneau qui flotte devant les yeux.
// Il montre la vitesse (en couleur), la consigne, la distance, les obstacles et le bilan final.
public class WalkHUD : MonoBehaviour
{
    [SerializeField] WalkSpeedTracker tracker;
    [SerializeField] SpeedFeedback feedback;
    [SerializeField] WalkSession session;
    [SerializeField] SimulatorSpeedControl speedControl; // optionnel
    [SerializeField] TMP_Text speedText;   // grosse vitesse
    [SerializeField] TMP_Text infoText;    // le reste
    [SerializeField] float messageDuration = 2f;

    string message = "";   // message temporaire (obstacle)
    float messageUntil;

    void OnEnable() { ObstacleZone.Passed += OnObstaclePassed; }
    void OnDisable() { ObstacleZone.Passed -= OnObstaclePassed; }

    void Start()
    {
        if (tracker == null) tracker = FindAnyObjectByType<WalkSpeedTracker>();
        if (feedback == null) feedback = FindAnyObjectByType<SpeedFeedback>();
        if (session == null) session = FindAnyObjectByType<WalkSession>();
        if (speedControl == null) speedControl = FindAnyObjectByType<SimulatorSpeedControl>();
    }

    void Update()
    {
        // Ligne 1 : la vitesse, dans la couleur de la zone.
        speedText.text = tracker.Speed.ToString("0.00") + " m/s";
        speedText.color = feedback.CurrentColor;

        // Fin de séance : on affiche le bilan à la place du reste.
        if (session.CurrentState == WalkSession.State.Finished)
        {
            infoText.text =
                "<b>ARRIVÉE !</b>\n" +
                "Temps : " + session.Duration.ToString("0.0") + " s   Distance : " + session.WalkedDistance.ToString("0.0") + " m\n" +
                "Vitesse moyenne : " + session.MeanSpeed.ToString("0.00") + " m/s\n" +
                "Dans la plage cible : " + session.PercentInRange.ToString("0") + " %\n" +
                "Obstacles franchis : " + session.ObstaclesPassed + "   touchés : " + session.ObstaclesTouched;
            return;
        }

        string advice;
        switch (feedback.Zone)
        {
            case SpeedZone.Ok: advice = "Bonne allure"; break;
            case SpeedZone.Stopped: advice = session.CurrentState == WalkSession.State.Waiting ? "Avance jusqu'à la ligne verte" : "À l'arrêt"; break;
            default: advice = feedback.Direction < 0 ? "Accélère" : "Ralentis"; break;
        }

        string text =
            "<b>" + advice + "</b>   (cible " + feedback.MinSpeed.ToString("0.0") + " – " + feedback.MaxSpeed.ToString("0.0") + " m/s)\n" +
            "Distance : " + session.WalkedDistance.ToString("0.0") + " m   Temps : " + session.Duration.ToString("0.0") + " s";
        if (speedControl != null)
            text += "\n<size=70%>Allure simulée : touche " + (speedControl.CurrentPreset + 1) + " (" + speedControl.CurrentSpeed.ToString("0.0") + " m/s) — touches 1 à 5</size>";
        if (Time.time < messageUntil)
            text += "\n" + message;
        infoText.text = text;
    }

    void OnObstaclePassed(ObstacleZone obstacle, bool touched)
    {
        message = touched
            ? "<color=#FF4040>" + obstacle.ObstacleName + " : touché</color>"
            : "<color=#40FF60>" + obstacle.ObstacleName + " : franchi</color>";
        messageUntil = Time.time + messageDuration;
    }
}
