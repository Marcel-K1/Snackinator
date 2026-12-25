using System;
using System.Collections;
using TMPro;
using UnityEngine;

public class TimerController : MonoBehaviour
{
    public static TimerController instance;

    public event Action OnTimerEnded;

    [SerializeField] public TextMeshProUGUI timeCounter;
    [SerializeField] public AutomaticMovement speedControlArm;
    [SerializeField] public PlayerMovement speedControlPlayer;

    [Header("Round Settings & Strong Arm Speed Ramp")]
    [SerializeField] private float roundDuration = 60f;
    [SerializeField] private float armStartSpeedMultiplier = 1.00f;
    [SerializeField] private float armEndSpeedMultiplier = 2.08f;
    [SerializeField] private AnimationCurve armSpeedRampCurve = new AnimationCurve(
        new Keyframe(0.00f, 0.00f),
        new Keyframe(0.25f, 0.18f),
        new Keyframe(0.60f, 0.52f),
        new Keyframe(0.85f, 0.82f),
        new Keyframe(1.00f, 1.00f));

    [Header("Timer Display Palette")]
    [SerializeField] private Color normalTimeColor = new Color(0.961f, 0.969f, 1.000f, 1f); // Ice White #F5F7FF
    [SerializeField] private Color urgentTimeColor = new Color(1.000f, 0.180f, 0.333f, 1f); // Signal Red #FF2E55
    [SerializeField] private float urgentThresholdSeconds = 10f;

    private bool timerGoing;
    private float roundTime;
    private float difficultyArmScale = 1f;
    private Coroutine timerRoutine;

    public bool IsRunning => timerGoing;
    public float TimeRemaining => roundTime;
    public float RoundDuration => roundDuration;
    public float RoundProgress => Mathf.Clamp01(1f - (roundTime / Mathf.Max(1f, roundDuration)));

    private void Awake()
    {
        instance = this;
    }

    public void BeginTimer()
    {
        if (timerRoutine != null)
        {
            StopCoroutine(timerRoutine);
        }

        difficultyArmScale = ProgressionManager.GetSelectedDifficultyDefinition().armSpeedMultiplier;
        timerGoing = true;
        roundTime = Mathf.Max(5f, roundDuration);

        if (speedControlArm != null)
        {
            speedControlArm.SpeedMultiplier = armStartSpeedMultiplier * difficultyArmScale;
        }

        UpdateDisplay();
        timerRoutine = StartCoroutine(UpdateTimer());
    }

    public void AddTime(float seconds)
    {
        if (!timerGoing)
        {
            return;
        }
        roundTime = Mathf.Max(0f, roundTime + seconds);
        UpdateDisplay();
    }

    public void StopTimer()
    {
        timerGoing = false;
        if (timerRoutine != null)
        {
            StopCoroutine(timerRoutine);
            timerRoutine = null;
        }
    }

    private IEnumerator UpdateTimer()
    {
        int lastDisplayedSecond = -1;

        while (timerGoing)
        {
            roundTime -= Time.deltaTime;

            if (roundTime <= 0f)
            {
                roundTime = 0f;
                timerGoing = false;

                if (timeCounter != null)
                {
                    timeCounter.text = "00:00";
                    timeCounter.color = urgentTimeColor;
                }

                if (speedControlArm != null)
                {
                    speedControlArm.SpeedMultiplier = 0f;
                }

                timerRoutine = null;
                OnTimerEnded?.Invoke();
                yield break;
            }

            if (speedControlArm != null)
            {
                float progress = RoundProgress;
                float eased = armSpeedRampCurve != null ? armSpeedRampCurve.Evaluate(progress) : progress;
                speedControlArm.SpeedMultiplier = Mathf.Lerp(armStartSpeedMultiplier, armEndSpeedMultiplier, eased) * difficultyArmScale;
            }

            int sec = Mathf.CeilToInt(roundTime);
            if (sec != lastDisplayedSecond)
            {
                lastDisplayedSecond = sec;
                UpdateDisplay();
            }

            yield return null;
        }
    }

    private void UpdateDisplay()
    {
        if (timeCounter == null)
        {
            return;
        }
        TimeSpan timeLeft = TimeSpan.FromSeconds(Mathf.CeilToInt(roundTime));
        timeCounter.text = timeLeft.ToString("mm':'ss");
        timeCounter.color = roundTime <= urgentThresholdSeconds ? urgentTimeColor : normalTimeColor;
    }
}
