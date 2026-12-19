using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FirstRunTutorial : MonoBehaviour
{
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TextMeshProUGUI hintText;
    [SerializeField] private float displayDuration = 3.6f;
    [SerializeField] private float fadeDuration = 0.45f;

    private float timer;
    private bool fading;
    private bool active;

    private void Awake()
    {
        if (canvasGroup == null)
        {
            canvasGroup = GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();
        }
        if (hintText != null)
        {
            hintText.text = "ZIEHE ZUM FANGEN  •  WEICHE GRÜNEN GEFAHREN AUS!";
        }
    }

    private void Start()
    {
        if (ProgressionManager.Data.tutorialSeen)
        {
            gameObject.SetActive(false);
            return;
        }

        active = true;
        timer = displayDuration;
        canvasGroup.alpha = 1f;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;
    }

    private void Update()
    {
        if (!active)
        {
            return;
        }

        if (!fading)
        {
            timer -= Time.unscaledDeltaTime;
            if (timer <= 0f || Input.touchCount > 0 || Input.GetMouseButtonDown(0))
            {
                fading = true;
                timer = fadeDuration;
                ProgressionManager.MarkTutorialSeen();
            }
        }
        else
        {
            timer -= Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Clamp01(timer / Mathf.Max(0.05f, fadeDuration));
            if (timer <= 0f)
            {
                active = false;
                gameObject.SetActive(false);
            }
        }
    }
}
