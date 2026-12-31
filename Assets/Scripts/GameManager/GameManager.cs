using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public class GameManager : MonoBehaviour
{
    public const string HighScoreKey = "HighScore";
    public const string LastScoreKey = "LastScore";

    public static bool IsRoundActive { get; private set; }

    [SerializeField] private TimerController time;
    [SerializeField] private ScoreData score;
    [SerializeField] private SnackSpawner snackSpawner;

    private float highScore;
    private bool roundEnded;

    private void Awake()
    {
        if (time == null)
        {
            time = FindAnyObjectByType<TimerController>();
        }
        if (snackSpawner == null)
        {
            snackSpawner = FindAnyObjectByType<SnackSpawner>();
        }
    }

    private void Start()
    {
        Time.timeScale = 1f;
        roundEnded = false;
        IsRoundActive = true;

        if (score != null)
        {
            score.PlayerScore = 0f;
        }

        highScore = Mathf.Max(ProgressionManager.GetEffectiveHighScore(), PlayerPrefs.GetFloat(HighScoreKey, 0f));

        TimerController activeTimer = time != null ? time : TimerController.instance;
        if (activeTimer != null)
        {
            activeTimer.OnTimerEnded += HandleRoundEnded;
            activeTimer.BeginTimer();
        }
    }

    private void OnDestroy()
    {
        IsRoundActive = false;
        TimerController activeTimer = time != null ? time : TimerController.instance;
        if (activeTimer != null)
        {
            activeTimer.OnTimerEnded -= HandleRoundEnded;
        }
    }

    private void HandleRoundEnded()
    {
        if (roundEnded)
        {
            return;
        }

        roundEnded = true;
        IsRoundActive = false;

        if (snackSpawner != null)
        {
            snackSpawner.ResetAndStopAll();
        }

        float finalScore = score != null ? score.PlayerScore : 0f;
        int bestCombo = ComboSystem.Instance != null ? ComboSystem.Instance.BestCombo : 0;
        int snacksCaught = RunTracker.Instance != null ? RunTracker.Instance.SnacksCaught : 0;
        int powerUpsCaught = RunTracker.Instance != null ? RunTracker.Instance.PowerUpsCaught : 0;
        int hazardsHit = RunTracker.Instance != null ? RunTracker.Instance.HazardsHit : 0;
        int feverActivations = RunTracker.Instance != null ? RunTracker.Instance.FeverActivations : 0;

        bool beatBest = highScore <= 0f ? (finalScore > 0f) : (finalScore > highScore);
        ComboSystem.Instance?.SaveComboStats();
        ProgressionManager.RecordRunResult(finalScore, bestCombo, snacksCaught, powerUpsCaught, hazardsHit, feverActivations, beatBest);

        int roundedFinal = Mathf.Max(0, Mathf.RoundToInt(finalScore));
        PlayerPrefs.SetFloat(LastScoreKey, finalScore);
        PlayerPrefs.SetInt("LastRunQualifiesLeaderboard", ProgressionManager.QualifiesForLeaderboard(roundedFinal) ? 1 : 0);
        PlayerPrefs.SetInt("LastRunNameSaved", 0);

        if (beatBest)
        {
            PlayerPrefs.SetFloat(HighScoreKey, finalScore);
            PlayerPrefs.Save();
            SceneManager.LoadScene("Win");
        }
        else
        {
            PlayerPrefs.Save();
            SceneManager.LoadScene("Loose");
        }
    }
}
