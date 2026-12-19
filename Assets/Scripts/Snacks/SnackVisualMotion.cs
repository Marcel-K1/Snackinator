using UnityEngine;

public class SnackVisualMotion : MonoBehaviour
{
    [Header("Calm Controlled Rotation")]
    [SerializeField] private float rotationSpeed = 24f;
    [SerializeField] private bool randomizeDirection = true;
    [SerializeField] private bool useGentleRocking = false;
    [SerializeField] private float rockAngle = 14f;
    [SerializeField] private float rockFrequency = 1.6f;

    private float direction = 1f;
    private float rockPhase;

    private void OnEnable()
    {
        direction = randomizeDirection && Random.value < 0.5f ? -1f : 1f;
        rockPhase = Random.Range(0f, Mathf.PI * 2f);
        transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(-10f, 10f));
    }

    private void Update()
    {
        if (Time.timeScale <= 0f)
        {
            return;
        }

        if (useGentleRocking)
        {
            rockPhase += Time.deltaTime * rockFrequency;
            float angle = Mathf.Sin(rockPhase) * rockAngle;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }
        else
        {
            transform.Rotate(0f, 0f, rotationSpeed * direction * Time.deltaTime);
        }
    }
}
