using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class UIButtonFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, IPointerClickHandler
{
    [SerializeField] private float pressedScale = 0.94f;
    [SerializeField] private float lerpSpeed = 18f;
    [SerializeField] private AudioClip clickSound;
    [SerializeField] private float clickVolume = 0.6f;

    private static AudioSource sharedUiAudioSource;
    private Vector3 baseScale = Vector3.one;
    private bool isPressed;
    private Button button;

    private void Awake()
    {
        baseScale = transform.localScale;
        button = GetComponent<Button>();
    }

    private void OnDisable()
    {
        isPressed = false;
        transform.localScale = baseScale;
    }

    private void Update()
    {
        float targetFactor = isPressed ? pressedScale : 1f;
        Vector3 target = baseScale * targetFactor;
        if ((transform.localScale - target).sqrMagnitude > 0.00001f)
        {
            transform.localScale = Vector3.Lerp(transform.localScale, target, Mathf.Clamp01(Time.unscaledDeltaTime * lerpSpeed));
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (button != null && !button.interactable)
        {
            return;
        }
        isPressed = true;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        isPressed = false;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isPressed = false;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (button != null && !button.interactable)
        {
            return;
        }
        if (clickSound == null)
        {
            return;
        }
        if (sharedUiAudioSource == null)
        {
            var go = GameObject.Find("Audio Source");
            if (go != null)
            {
                sharedUiAudioSource = go.GetComponent<AudioSource>();
            }
            if (sharedUiAudioSource == null)
            {
                var uiGo = new GameObject("UIButtonAudio");
                DontDestroyOnLoad(uiGo);
                sharedUiAudioSource = uiGo.AddComponent<AudioSource>();
                sharedUiAudioSource.playOnAwake = false;
            }
        }
        sharedUiAudioSource.PlayOneShot(clickSound, clickVolume);
    }
}
