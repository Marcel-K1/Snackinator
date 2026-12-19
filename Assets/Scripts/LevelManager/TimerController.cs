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

    [Header("Round Settings")]
    [SerializeField] private float roundDuration = 60f;
    [SerializeField] private float armMultiplierPhase1 = 1.0f;
    [SerializeField] private float armMultiplierPhase2 = 1.22f;
    [SerializeField] private float armMultiplierPhase3 = 1.45f;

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
            speedControlArm.SpeedMultiplier = armMultiplierPhase1;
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

            float ratio = roundTime / Mathf.Max(1f, roundDuration);
            if (speedControlArm != null)
            {
                if (ratio < 0.35f)
                {
                    speedControlArm.SpeedMultiplier = armMultiplierPhase3;
                }
                else if (ratio < 0.65f)
                {
                    speedControlArm.SpeedMultiplier = armMultiplierPhase2;
                }
                else
                {
                    speedControlArm.SpeedMultiplier = armMultiplierPhase1;
                }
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
