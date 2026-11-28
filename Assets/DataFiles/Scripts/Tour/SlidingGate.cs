using System;
using System.Collections;
using UnityEngine;

public class SlidingGate : MonoBehaviour
{
    [SerializeField] private float targetLocalX = 28f;
    [SerializeField] private float duration = 2.5f;
    [SerializeField] private AudioClip slideClip;

    private bool opening;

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
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / length));
            transform.localPosition = Vector3.Lerp(start, end, t);
            yield return null;
        }

        transform.localPosition = end;
        opening = false;
        onComplete?.Invoke();
    }
}
