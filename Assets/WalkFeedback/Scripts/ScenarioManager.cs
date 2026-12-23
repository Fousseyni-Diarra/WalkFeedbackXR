using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Les niveaux de la maison : 1 = calme, 2 = encombrée, 3 = animée (obstacles qui bougent).
// À l'arrivée, le script conseille un niveau selon la réussite. La touche F lance le niveau suivant.
public class ScenarioManager : MonoBehaviour
{
    [SerializeField] WalkSession session;
    [SerializeField] string[] levelNames = { "Calme", "Encombrée", "Animée" };
    [Tooltip("Objets présents à partir du niveau 2 (cartons, sac...).")]
    [SerializeField] GameObject clutter;
    [Tooltip("Obstacles mobiles présents au niveau 3 (chat, robot).")]
    [SerializeField] GameObject movers;

    [Header("Niveau conseillé")]
    [Tooltip("On monte d'un niveau si : contacts <= cette valeur...")]
    [SerializeField] int maxContactsToGoUp = 1;
    [Tooltip("...et temps dans la plage cible >= ce pourcentage.")]
    [SerializeField] float minPercentToGoUp = 60f;
    [Tooltip("On descend d'un niveau si : contacts >= cette valeur...")]
    [SerializeField] int minContactsToGoDown = 4;
    [Tooltip("...ou temps dans la plage cible < ce pourcentage.")]
    [SerializeField] float maxPercentToGoDown = 30f;

    // « static » : la valeur survit quand on recharge la scène.
    public static int Level { get; private set; } = 1;

    public string LevelName => levelNames[Level - 1];
    public int SuggestedLevel { get; private set; } // calculé à l'arrivée

    // Remet le niveau 1 à chaque lancement du jeu.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetLevel() { Level = 1; }

    // Awake : appelé avant tous les Start. On prépare la maison selon le niveau.
    void Awake()
    {
        clutter.SetActive(Level >= 2);
        movers.SetActive(Level >= 3);
        SuggestedLevel = Level;
    }

    void OnEnable() { session.Finished += OnFinished; }
    void OnDisable() { session.Finished -= OnFinished; }

    void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.fKey.wasPressedThisFrame) return;
        // Après l'arrivée : niveau conseillé. Avant : on passe au suivant (après le 3, retour au 1).
        if (session.CurrentState == WalkSession.State.Finished) Load(SuggestedLevel);
        else Load(Level % levelNames.Length + 1);
    }

    void OnFinished()
    {
        bool success = session.FurnitureContacts <= maxContactsToGoUp && session.PercentInRange >= minPercentToGoUp;
        bool tooHard = session.FurnitureContacts >= minContactsToGoDown || session.PercentInRange < maxPercentToGoDown;
        int change = success ? 1 : (tooHard ? -1 : 0);
        SuggestedLevel = Mathf.Clamp(Level + change, 1, levelNames.Length);
    }

    void Load(int level)
    {
        Level = level;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name); // on recommence la scène
    }
}
