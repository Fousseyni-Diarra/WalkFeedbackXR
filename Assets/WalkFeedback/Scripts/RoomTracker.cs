using System;
using UnityEngine;

// Sait dans quelle pièce se trouve l'utilisateur et prévient quand il en change.
public class RoomTracker : MonoBehaviour
{
    [SerializeField] WalkSpeedTracker tracker;

    public string CurrentRoom { get; private set; } = "Dehors";
    public event Action<string> RoomChanged;

    RoomZone[] rooms;

    void Start()
    {
        if (tracker == null) tracker = FindAnyObjectByType<WalkSpeedTracker>();
        rooms = FindObjectsByType<RoomZone>();
    }

    void Update()
    {
        string room = "Dehors"; // si aucune pièce ne contient la tête
        foreach (RoomZone r in rooms)
            if (r.Contains(tracker.HeadPosition)) room = r.RoomName;

        if (room != CurrentRoom)
        {
            CurrentRoom = room;
            RoomChanged?.Invoke(room);
        }
    }
}
