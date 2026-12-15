using System;
using System.Globalization;
using System.IO;
using UnityEngine;

// Étape 7 — Enregistre chaque séance dans un fichier CSV (lisible par Excel ou Python).
// Une ligne toutes les 0,1 s + une ligne à chaque événement (départ, arrivée, obstacle).
public class WalkLogger : MonoBehaviour
{
    [SerializeField] WalkSpeedTracker tracker;
    [SerializeField] SpeedFeedback feedback;
    [SerializeField] WalkSession session;
    [Tooltip("Nombre de lignes par seconde.")]
    [SerializeField] float samplesPerSecond = 10f;
    [Tooltip("Dossier (à côté du dossier Assets) où ranger les fichiers.")]
    [SerializeField] string folderName = "SessionLogs";

    public string FilePath { get; private set; }

    StreamWriter writer;
    float nextSampleTime;
    static readonly CultureInfo Dot = CultureInfo.InvariantCulture; // nombres avec un point : 1.25

    void Start()
    {
        if (tracker == null) tracker = FindAnyObjectByType<WalkSpeedTracker>();
        if (feedback == null) feedback = FindAnyObjectByType<SpeedFeedback>();
        if (session == null) session = FindAnyObjectByType<WalkSession>();

        // Dans l'éditeur : <projet>/SessionLogs. Dans une version compilée : dossier de données de l'appli.
        string root = Application.isEditor ? Path.Combine(Application.dataPath, "..") : Application.persistentDataPath;
        string folder = Path.GetFullPath(Path.Combine(root, folderName));
        Directory.CreateDirectory(folder);
        FilePath = Path.Combine(folder, "walk_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv");

        writer = new StreamWriter(FilePath);
        writer.WriteLine("time_s,x,y,z,speed_mps,raw_speed_mps,distance_m,zone,target_min,target_max,margin,session,event");
        Debug.Log("WalkLogger : enregistrement dans " + FilePath);

        // On écoute les événements pour les écrire tout de suite.
        session.Started += () => WriteRow("start");
        session.Finished += () => WriteRow("finish");
        feedback.ZoneChanged += zone => WriteRow("zone:" + zone);
        ObstacleZone.Passed += OnObstaclePassed;
    }

    void Update()
    {
        if (Time.time >= nextSampleTime)
        {
            WriteRow("");
            nextSampleTime = Time.time + 1f / samplesPerSecond;
        }
    }

    void OnObstaclePassed(ObstacleZone obstacle, bool touched)
    {
        WriteRow("obstacle:" + obstacle.ObstacleName + ":" + (touched ? "touche" : "franchi"));
    }

    void WriteRow(string evt)
    {
        if (writer == null) return;
        Vector3 p = tracker.HeadPosition;
        writer.WriteLine(string.Join(",",
            Time.time.ToString("F3", Dot),
            p.x.ToString("F3", Dot), p.y.ToString("F3", Dot), p.z.ToString("F3", Dot),
            tracker.Speed.ToString("F3", Dot), tracker.RawSpeed.ToString("F3", Dot),
            tracker.Distance.ToString("F3", Dot),
            feedback.Zone,
            feedback.MinSpeed.ToString("F2", Dot), feedback.MaxSpeed.ToString("F2", Dot),
            feedback.Margin.ToString("F2", Dot),
            session.CurrentState,
            evt));
        if (evt != "") writer.Flush(); // on sauvegarde tout de suite les événements
    }

    // OnDestroy : appelé quand on quitte le mode Play. On ferme proprement le fichier.
    void OnDestroy()
    {
        ObstacleZone.Passed -= OnObstaclePassed;
        if (writer != null)
        {
            writer.Close();
            writer = null;
        }
    }
}
