using TMPro;
using UnityEngine;

// Affichage tête haute (HUD) : un petit panneau qui flotte devant les yeux.
// Il montre la vitesse (en couleur), la consigne, la distance, les obstacles et le bilan final.
public class WalkHUD : MonoBehaviour
{
    [SerializeField] WalkSpeedTracker tracker;
    [SerializeField] SpeedFeedback feedback;
    [SerializeField] WalkSession session;
    [SerializeField] StepDetector steps;
    [SerializeField] SimulatorSpeedControl speedControl; // optionnel
    [Tooltip("Maison seulement (laisser vide dans le couloir).")]
    [SerializeField] RoomTracker rooms;
    [Tooltip("Maison seulement (laisser vide dans le couloir).")]
    [SerializeField] RouteGuide route;
    [Tooltip("Maison seulement (laisser vide dans le couloir).")]
    [SerializeField] ScenarioManager scenario;
    [SerializeField] TMP_Text speedText;   // grosse vitesse
    [SerializeField] TMP_Text infoText;    // le reste
    [SerializeField] float messageDuration = 2f;

    string message = "";   // message temporaire (obstacle)
    float messageUntil;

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
        if (session == null) session = FindAnyObjectByType<WalkSession>();
        if (steps == null) steps = FindAnyObjectByType<StepDetector>();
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
                "Pas : " + session.Steps + "   Cadence : " + session.MeanCadence.ToString("0") + " pas/min   Longueur : " + session.MeanStepLength.ToString("0.00") + " m\n" +
                "Dans la plage cible : " + session.PercentInRange.ToString("0") + " %\n" +
                (route != null
                    ? "Contacts (meubles, murs) : " + session.FurnitureContacts
                    : "Obstacles franchis : " + session.ObstaclesPassed + "   touchés : " + session.ObstaclesTouched);
            if (scenario != null)
                infoText.text += "\n<b>Niveau conseillé : " + scenario.SuggestedLevel + "</b>   (touche F)";
            return;
        }

        string advice;
        switch (feedback.Zone)
        {
            case SpeedZone.Ok: advice = "Bonne allure"; break;
            case SpeedZone.Stopped: advice = session.CurrentState == WalkSession.State.Waiting ? (route != null ? "Entre dans la maison" : "Avance jusqu'à la ligne verte") : "À l'arrêt"; break;
            default: advice = feedback.Direction < 0 ? "Accélère" : "Ralentis"; break;
        }

        string text =
            "<b>" + advice + "</b>   (cible " + feedback.MinSpeed.ToString("0.0") + " – " + feedback.MaxSpeed.ToString("0.0") + " m/s)\n" +
            "Distance : " + session.WalkedDistance.ToString("0.0") + " m   Temps : " + session.Duration.ToString("0.0") + " s";
        text += "\nPas : " + session.Steps + "   Cadence : " + (steps.Cadence > 0f ? steps.Cadence.ToString("0") + " pas/min" : "—");
        if (route != null && rooms != null)
            text += "\n" + rooms.CurrentRoom + "  >  <b>" + route.NextName() + "</b>   (reste " + route.RemainingDistance().ToString("0") + " m)";
        if (scenario != null && session.CurrentState == WalkSession.State.Waiting)
            text += "\nNiveau " + ScenarioManager.Level + " : <b>" + scenario.LevelName + "</b>   (touche F : changer)";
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

    void OnFurnitureTouched(string label)
    {
        message = "<color=#FF4040>Attention : " + label + "</color>";
        messageUntil = Time.time + messageDuration;
    }
}
