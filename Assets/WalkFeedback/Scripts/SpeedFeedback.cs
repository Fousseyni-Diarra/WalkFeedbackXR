using System;
using UnityEngine;

// Les états possibles de la vitesse par rapport à la plage cible.
public enum SpeedZone { Stopped, Ok, Warning, Bad }

// Étapes 4 et 8 — Compare la vitesse à une plage cible et donne un feedback :
// couleur (vert / orange / rouge) et, en option, un bip quand on est trop loin de la cible.
[RequireComponent(typeof(AudioSource))]
public class SpeedFeedback : MonoBehaviour
{
    [SerializeField] WalkSpeedTracker tracker;

    [Header("Plage cible (m/s)")]
    [SerializeField] float minSpeed = 0.9f;
    [SerializeField] float maxSpeed = 1.3f;
    [Tooltip("Zone orange : on est hors plage, mais de moins que cette marge.")]
    [SerializeField] float margin = 0.2f;
    [Tooltip("En dessous : on considère que la personne est arrêtée (pas d'alerte).")]
    [SerializeField] float stopSpeed = 0.15f;

    [Header("Couleurs")]
    [SerializeField] Color okColor = new Color(0.2f, 0.9f, 0.3f);
    [SerializeField] Color warningColor = new Color(1f, 0.6f, 0.1f);
    [SerializeField] Color badColor = new Color(1f, 0.15f, 0.15f);
    [SerializeField] Color stoppedColor = new Color(0.6f, 0.7f, 0.9f);

    [Tooltip("Objets dont la couleur suit la vitesse (bande au sol, etc.).")]
    [SerializeField] Renderer[] coloredRenderers;

    [Header("Son (option)")]
    [SerializeField] bool beepWhenBad = true;
    [SerializeField] float beepInterval = 1f;

    // Ce que les autres scripts peuvent lire.
    public SpeedZone Zone { get; private set; } = SpeedZone.Stopped;
    public int Direction { get; private set; }   // -1 trop lent, +1 trop rapide, 0 sinon
    public Color CurrentColor { get; private set; }
    public float MinSpeed => minSpeed;
    public float MaxSpeed => maxSpeed;
    public float Margin => margin;
    public float TargetSpeed => (minSpeed + maxSpeed) / 2f;

    // Événement envoyé quand la zone change (utilisé par le journal CSV).
    public event Action<SpeedZone> ZoneChanged;

    AudioSource audioSource;
    AudioClip lowBeep, highBeep;
    float nextBeepTime;

    void Start()
    {
        if (tracker == null) tracker = FindAnyObjectByType<WalkSpeedTracker>();
        audioSource = GetComponent<AudioSource>();
        // Deux bips fabriqués par le code : grave = « accélère », aigu = « ralentis ».
        lowBeep = MakeBeep(440f, 0.15f);
        highBeep = MakeBeep(880f, 0.15f);
        CurrentColor = stoppedColor;
    }

    void Update()
    {
        float speed = tracker.Speed;

        // 1) Calcul de l'écart à la plage cible.
        float gap = 0f;                                   // 0 = dans la plage
        if (speed < minSpeed) gap = minSpeed - speed;     // trop lent
        else if (speed > maxSpeed) gap = speed - maxSpeed; // trop rapide

        // 2) Choix de la zone.
        SpeedZone newZone;
        if (speed < stopSpeed) newZone = SpeedZone.Stopped;
        else if (gap == 0f) newZone = SpeedZone.Ok;
        else if (gap <= margin) newZone = SpeedZone.Warning;
        else newZone = SpeedZone.Bad;

        Direction = newZone == SpeedZone.Ok || newZone == SpeedZone.Stopped ? 0 : (speed < minSpeed ? -1 : 1);

        if (newZone != Zone)
        {
            Zone = newZone;
            ZoneChanged?.Invoke(Zone);
        }

        // 3) Couleur : on glisse doucement vers la couleur de la zone.
        Color target = ColorFor(Zone);
        CurrentColor = Color.Lerp(CurrentColor, target, Time.deltaTime * 6f);
        foreach (Renderer r in coloredRenderers)
        {
            r.material.SetColor("_BaseColor", CurrentColor);
            r.material.SetColor("_EmissionColor", CurrentColor * 1.5f);
        }

        // 4) Bip régulier tant qu'on est dans le rouge.
        if (beepWhenBad && Zone == SpeedZone.Bad && Time.time >= nextBeepTime)
        {
            audioSource.PlayOneShot(Direction < 0 ? lowBeep : highBeep);
            nextBeepTime = Time.time + beepInterval;
        }
    }

    public Color ColorFor(SpeedZone zone)
    {
        switch (zone)
        {
            case SpeedZone.Ok: return okColor;
            case SpeedZone.Warning: return warningColor;
            case SpeedZone.Bad: return badColor;
            default: return stoppedColor;
        }
    }

    // Fabrique un son : une onde sinusoïdale qui s'éteint progressivement.
    static AudioClip MakeBeep(float frequency, float duration)
    {
        int sampleRate = 44100;
        int count = (int)(sampleRate * duration);
        float[] samples = new float[count];
        for (int i = 0; i < count; i++)
        {
            float fade = 1f - (float)i / count;
            samples[i] = Mathf.Sin(2f * Mathf.PI * frequency * i / sampleRate) * 0.4f * fade;
        }
        AudioClip clip = AudioClip.Create("Beep" + frequency, count, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
