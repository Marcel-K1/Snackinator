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

        highScore = PlayerPrefs.GetFloat(HighScoreKey, 300f);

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
        PlayerPrefs.SetFloat(LastScoreKey, finalScore);

        if (finalScore >= highScore)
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
