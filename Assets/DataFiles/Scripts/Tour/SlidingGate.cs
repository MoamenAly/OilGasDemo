using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Slides the gate open. While it moves, the Open and Close signal lights take turns;
/// once it is open, only the Open light stays on.
/// </summary>
public class SlidingGate : MonoBehaviour
{
    [SerializeField] private float targetLocalX = 28f;
     public float duration = 4f;
    [SerializeField] private AudioClip slideClip;

    [Header("Signal Lights")]
    [Tooltip("Shown once the gate is open.")]
    [SerializeField] private GameObject openSignal;
    [Tooltip("Shown while the gate is closed.")]
    [SerializeField] private GameObject closedSignal;
    [Tooltip("Seconds each light stays on while the gate is moving.")]
    [SerializeField, Min(0.05f)] private float switchInterval = 0.35f;

    private bool opening;

    private void Start()
    {
        ShowSignal(false);
    }

    public void Open(Action onComplete)
    {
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

        Vector3 start = transform.localPosition;
        Vector3 end = start;
        end.x = targetLocalX;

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
        onComplete?.Invoke();
    }

    private void ShowSignal(bool open)
    {
        if (openSignal != null && openSignal.activeSelf != open)
            openSignal.SetActive(open);
        if (closedSignal != null && closedSignal.activeSelf == open)
            closedSignal.SetActive(!open);
    }
}
