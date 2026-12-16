using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Slides the gate open along its local X axis. While it moves, the Open and Close signal lights take turns;
/// once it is open, only the Open light stays on.
/// </summary>
public class SlidingGate : MonoBehaviour
{
    [Tooltip("How far the gate slides along its local X axis, measured from where it stands closed. Negative slides the other way.")]
    [SerializeField] private float openDistance = 6f;
    public float duration = 4f;
    [SerializeField] private AudioClip slideClip;

    [Header("Signal Lights")]
    [Tooltip("Shown once the gate is open.")]
    [SerializeField] private GameObject openSignal;
    [Tooltip("Shown while the gate is closed.")]
    [SerializeField] private GameObject closedSignal;
    [Tooltip("Seconds each light stays on while the gate is moving.")]
    [SerializeField, Min(0.05f)] private float switchInterval = 0.35f;

    private Vector3 closedLocalPosition;
    private bool opening;

    public bool IsOpen { get; private set; }

    private void Awake()
    {
        closedLocalPosition = transform.localPosition;
    }

    private void Start()
    {
        ShowSignal(false);
    }

    public void Open(Action onComplete)
    {
        if (IsOpen)
        {
            onComplete?.Invoke();
            return;
        }

        if (opening)
            return;

        StartCoroutine(Slide(onComplete));
    }

    private IEnumerator Slide(Action onComplete)
    {
        opening = true;

        AudioSource source = GetComponent<AudioSource>();
        if (source == null)
            source = gameObject.AddComponent<AudioSource>();

        source.playOnAwake = false;
        source.spatialBlend = 1f;
        if (slideClip != null)
            source.PlayOneShot(slideClip);

        Vector3 start = closedLocalPosition;
        Vector3 end = start;
        end.x += openDistance;

        float elapsed = 0f;
        float length = Mathf.Max(0.01f, duration);
        while (elapsed < length)
        {
            elapsed += Time.deltaTime;
            // Moving: the two lights take turns, starting with Open.
            ShowSignal(Mathf.FloorToInt(elapsed / switchInterval) % 2 == 0);
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / length));
            transform.localPosition = Vector3.Lerp(start, end, t);
            yield return null;
        }

        transform.localPosition = end;
        ShowSignal(true);
        opening = false;
        IsOpen = true;
        onComplete?.Invoke();
    }

    private void ShowSignal(bool open)
    {
        if (openSignal != null && openSignal.activeSelf != open)
            openSignal.SetActive(open);
        if (closedSignal != null && closedSignal.activeSelf == open)
            closedSignal.SetActive(!open);
    }

    private void OnDrawGizmosSelected()
    {
        // Shows where the gate ends up when open.
        Vector3 closed = Application.isPlaying ? closedLocalPosition : transform.localPosition;
        Vector3 open = closed + Vector3.right * openDistance;
        Transform parent = transform.parent;
        Vector3 from = parent != null ? parent.TransformPoint(closed) : closed;
        Vector3 to = parent != null ? parent.TransformPoint(open) : open;
        Gizmos.color = Color.green;
        Gizmos.DrawLine(from, to);
        Gizmos.DrawWireSphere(to, 0.25f);
    }
}
