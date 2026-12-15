using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

// Outil de test — Au clavier, on marche toujours à la même vitesse.
// Ce script permet de choisir son allure avec les touches 1 à 5 (rangée du haut),
// pour pouvoir tester les zones verte, orange et rouge dans le simulateur.
public class SimulatorSpeedControl : MonoBehaviour
{
    [SerializeField] XRInteractionSimulator simulator;
    [Tooltip("Vitesse de marche (m/s) pour les touches 1, 2, 3, 4, 5.")]
    [SerializeField] float[] presetSpeeds = { 0.5f, 0.8f, 1.1f, 1.4f, 1.8f };
    [SerializeField] int startPreset = 2; // touche 3

    public int CurrentPreset { get; private set; }
    public float CurrentSpeed => presetSpeeds[CurrentPreset];

    static readonly Key[] keys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5 };

    void Start()
    {
        if (simulator == null) simulator = FindAnyObjectByType<XRInteractionSimulator>();
        Apply(startPreset);
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;
        for (int i = 0; i < keys.Length && i < presetSpeeds.Length; i++)
        {
            if (keyboard[keys[i]].wasPressedThisFrame) Apply(i);
        }
    }

    void Apply(int index)
    {
        CurrentPreset = index;
        if (simulator == null) return;
        // Vitesse réelle du simulateur = translateZSpeed x bodyTranslateMultiplier.
        simulator.bodyTranslateMultiplier = presetSpeeds[index] / simulator.translateZSpeed;
    }
}
