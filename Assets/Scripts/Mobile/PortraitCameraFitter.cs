using UnityEngine;

[RequireComponent(typeof(Camera))]
[ExecuteAlways]
public class PortraitCameraFitter : MonoBehaviour
{
    [Header("Target visible world half-extents")]
    [SerializeField] private float targetHalfWidth = 12.6f;
    [SerializeField] private float targetHalfHeight = 22.5f;

    [Header("Backdrop")]
    [SerializeField] private Color backgroundColor = new Color(0.043f, 0.063f, 0.129f, 1f);

    [Header("Performance")]
    [SerializeField] private int targetFrameRate = 60;

    private Camera targetCamera;
    private int lastWidth;
    private int lastHeight;

    private void Awake()
    {
        targetCamera = GetComponent<Camera>();
        if (Application.isPlaying)
        {
            Application.targetFrameRate = targetFrameRate;
        }
        ApplyFit();
    }

    private void OnEnable()
    {
        if (targetCamera == null)
        {
            targetCamera = GetComponent<Camera>();
        }
        ApplyFit();
    }

    private void Update()
    {
        if (lastWidth != Screen.width || lastHeight != Screen.height)
        {
            ApplyFit();
        }
    }

    public void ApplyFit()
    {
        if (targetCamera == null)
        {
            return;
        }

        targetCamera.orthographic = true;
        targetCamera.backgroundColor = backgroundColor;

        lastWidth = Screen.width;
        lastHeight = Screen.height;

        float aspect = targetCamera.aspect;
        if (aspect <= 0.01f)
        {
            aspect = 9f / 16f;
        }

        float sizeForWidth = targetHalfWidth / aspect;
        targetCamera.orthographicSize = Mathf.Max(targetHalfHeight, sizeForWidth);
    }
}
