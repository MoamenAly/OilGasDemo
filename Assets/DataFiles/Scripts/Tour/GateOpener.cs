using System.Collections;
using UnityEngine;
using UnityEngine.Events;

[DisallowMultipleComponent]
[AddComponentMenu("SimulXR/Gate Opener")]
public class GateOpener : MonoBehaviour
{
    [Header("Motion")]
    [Tooltip("Parts that slide. Leave empty to slide this whole object.")]
    public Transform[] movingParts;

    [Tooltip("How far the parts slide, in the parent object's local space. The cyan gizmo shows where they end up.")]
    public Vector3 slideOffset = new Vector3(4f, 0f, 0f);

    [Tooltip("Seconds the slide takes.")]
    public float duration = 3f;

    public AnimationCurve ease = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Sound")]
    [Tooltip("Looped while the gate is moving.")]
    public AudioSource moveSource;
    public AudioClip moveClip;
    public AudioClip stopClip;
    [Range(0f, 1f)] public float volume = 0.8f;

    [Header("Blocking")]
    [Tooltip("Turned off as soon as the gate starts opening, and on again when it is fully closed.")]
    public Collider blockingCollider;

    public UnityEvent onOpened;
    public UnityEvent onClosed;

    struct PartPose
    {
        public Transform part;
        public Vector3 closed;
    }

    PartPose[] poses;
    bool posesCached;
    bool isOpen;
    bool busy;

    public bool IsOpen => isOpen;
    public bool IsBusy => busy;

    [ContextMenu("Open")]
    public void Open()
    {
        if (isOpen || busy) return;
        StartCoroutine(Slide(true));
    }

    [ContextMenu("Close")]
    public void Close()
    {
        if (!isOpen || busy) return;
        StartCoroutine(Slide(false));
    }

    IEnumerator Slide(bool opening)
    {
        busy = true;
        CacheClosedPositions();

        if (opening && blockingCollider != null)
            blockingCollider.enabled = false;

        if (moveSource != null && moveClip != null)
        {
            moveSource.clip = moveClip;
            moveSource.volume = volume;
            moveSource.loop = true;
            moveSource.spatialBlend = 1f;
            moveSource.Play();
        }

        float dur = Mathf.Max(0.05f, duration);
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / dur;
            float eased = Evaluate(t);
            for (int i = 0; i < poses.Length; i++)
            {
                if (poses[i].part == null) continue;
                Vector3 closed = poses[i].closed;
                Vector3 open = closed + slideOffset;
                poses[i].part.localPosition = Vector3.LerpUnclamped(opening ? closed : open, opening ? open : closed, eased);
            }
            yield return null;
        }

        for (int i = 0; i < poses.Length; i++)
        {
            if (poses[i].part == null) continue;
            poses[i].part.localPosition = poses[i].closed + (opening ? slideOffset : Vector3.zero);
        }

        if (moveSource != null)
        {
            moveSource.Stop();
            if (stopClip != null)
                moveSource.PlayOneShot(stopClip, volume);
        }

        if (!opening && blockingCollider != null)
            blockingCollider.enabled = true;

        isOpen = opening;
        busy = false;

        if (opening) onOpened.Invoke();
        else onClosed.Invoke();
    }

    void CacheClosedPositions()
    {
        if (posesCached) return;

        var parts = (movingParts != null && movingParts.Length > 0) ? movingParts : new[] { transform };
        poses = new PartPose[parts.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            poses[i].part = parts[i];
            if (parts[i] != null)
                poses[i].closed = parts[i].localPosition;
        }
        posesCached = true;
    }

    float Evaluate(float t)
    {
        t = Mathf.Clamp01(t);
        if (ease != null && ease.length > 0)
            return ease.Evaluate(t);
        return Mathf.SmoothStep(0f, 1f, t);
    }

    void OnDrawGizmosSelected()
    {
        DrawSlideGizmo(new Color(0.1f, 0.9f, 1f, 0.95f));
    }

    void OnDrawGizmos()
    {
        DrawSlideGizmo(new Color(0.1f, 0.9f, 1f, 0.35f));
    }

    void DrawSlideGizmo(Color color)
    {
        Gizmos.color = color;
        var parts = (movingParts != null && movingParts.Length > 0) ? movingParts : new[] { transform };
        foreach (var part in parts)
        {
            if (part == null) continue;
            Vector3 delta = part.parent != null ? part.parent.TransformVector(slideOffset) : slideOffset;
            Vector3 open = part.position + delta;
            Gizmos.DrawLine(part.position, open);
            Gizmos.DrawWireCube(open, new Vector3(0.4f, 1.2f, 0.4f));
        }
    }
}
