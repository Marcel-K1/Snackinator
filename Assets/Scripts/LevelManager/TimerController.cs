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

    [Header("Round Settings & Gradual Arm Ramp")]
    [SerializeField] private float roundDuration = 60f;
    [SerializeField] private float armStartSpeedMultiplier = 0.85f;
    [SerializeField] private float armEndSpeedMultiplier = 1.38f;
    [SerializeField] private AnimationCurve armSpeedRampCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    private bool timerGoing;
    private float roundTime;
    private Coroutine timerRoutine;

    public bool IsRunning => timerGoing;
    public float TimeRemaining => roundTime;
    public float RoundDuration => roundDuration;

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

        timerGoing = true;
        roundTime = Mathf.Max(5f, roundDuration);

        if (speedControlArm != null)
        {
            speedControlArm.SpeedMultiplier = armStartSpeedMultiplier;
        }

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
                float progress = Mathf.Clamp01(1f - (roundTime / Mathf.Max(1f, roundDuration)));
                float eased = armSpeedRampCurve != null ? armSpeedRampCurve.Evaluate(progress) : progress;
                speedControlArm.SpeedMultiplier = Mathf.Lerp(armStartSpeedMultiplier, armEndSpeedMultiplier, eased);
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
    }
}
