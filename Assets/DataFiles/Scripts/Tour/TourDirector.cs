using System.Collections;
using System.Collections.Generic;
using RTLTMPro;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Runs the tour: welcome, sliding gate, then for each part a guide arrow, narrated subtitles and tooltips one by one.
/// </summary>
public class TourDirector : MonoBehaviour
{
    public enum TourState
    {
        Welcome,
        Gate,
        Guide,
        Subtitles,
        Tooltips,
        Done
    }

    [SerializeField] private WelcomeGate welcome;
    [SerializeField] private SlidingGate gate;
    [SerializeField] private PlayerLocomotionLock locomotion;
    [SerializeField] private Transform player;
    [SerializeField] private TourGuideLine guidance;
    [FormerlySerializedAs("subtitle")]
    [SerializeField] private RTLTextMeshPro subtitleLabel;
    [SerializeField] private CanvasGroup subtitleGroup;
    [SerializeField] private AudioSource narrationSource;

    [Tooltip("Reading speed for subtitles that have no narration clip.")]
    [SerializeField, Min(1f)] private float charactersPerSecond = 16f;
    [SerializeField, Min(0.1f)] private float minimumSubtitleTime = 2.5f;
    [SerializeField, Min(0.01f)] private float subtitleFade = 0.3f;

    [SerializeField] private List<TourPart> parts = new List<TourPart>();

    private int partIndex;
    private bool skipRequested;

    public TourState State { get; private set; } = TourState.Welcome;
    public IReadOnlyList<TourPart> Parts => parts;
    public Transform Player => player;
    public TourGuideLine Guidance => guidance;

    private void Awake()
    {
        if (welcome != null)
            welcome.Entered += OnWelcomeEntered;

        if (subtitleGroup == null && subtitleLabel != null)
            subtitleGroup = subtitleLabel.GetComponentInParent<CanvasGroup>();
    }

    private void Start()
    {
        ClearSubtitle();
        if (guidance != null)
            guidance.Hide();
        if (locomotion != null)
            locomotion.SetLocked(true);
    }

    private void OnDestroy()
    {
        if (welcome != null)
            welcome.Entered -= OnWelcomeEntered;
    }

    private void Update()
    {
        if (State == TourState.Guide)
            TryArrive();
        else if ((State == TourState.Subtitles || State == TourState.Tooltips) && SkipPressed())
            skipRequested = true;
    }

    private void OnWelcomeEntered()
    {
        if (State != TourState.Welcome)
            return;

        State = TourState.Gate;
        if (locomotion != null)
            locomotion.SetLocked(true);

        if (gate != null)
            gate.Open(OnGateOpened);
        else
            OnGateOpened();
    }

    private void OnGateOpened()
    {
        if (locomotion != null)
            locomotion.SetLocked(false);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        BeginGuide();
    }

    private void BeginGuide()
    {
        while (partIndex < parts.Count && (parts[partIndex] == null || parts[partIndex].target == null))
        {
            Debug.LogWarning("Tour part " + (partIndex + 1) + " has no target, so it was skipped.", this);
            partIndex++;
        }

        if (player == null || partIndex >= parts.Count)
        {
            State = TourState.Done;
            ClearSubtitle();
            if (guidance != null)
                guidance.Hide();
            return;
        }

        if (partIndex > 0)
            HideTooltips(parts[partIndex - 1]);

        TourPart part = parts[partIndex];
        State = TourState.Guide;
        if (guidance != null)
            guidance.Show(player, part.target, part.pathPoints);
    }

    private void TryArrive()
    {
        TourPart part = parts[partIndex];
        Vector3 offset = part.target.position - player.position;
        offset.y = 0f;
        if (offset.magnitude > Mathf.Max(0.1f, part.reachDistance))
            return;

        if (guidance != null)
            guidance.Hide();

        StartCoroutine(PlayPart(part));
    }

    private IEnumerator PlayPart(TourPart part)
    {
        State = TourState.Subtitles;
        foreach (TourSubtitle subtitle in part.subtitles)
        {
            if (subtitle != null)
                yield return PlaySubtitle(subtitle);
        }

        yield return FadeSubtitle(0f);
        ClearSubtitle();

        State = TourState.Tooltips;
        foreach (TourTooltip tooltip in part.tooltips)
        {
            if (tooltip == null)
                continue;

            tooltip.Show();
            while (tooltip.IsOpening)
                yield return null;

            yield return Wait(part.tooltipGap);
        }

        partIndex++;
        BeginGuide();
    }

    private IEnumerator PlaySubtitle(TourSubtitle subtitle)
    {
        string text = subtitle.text ?? string.Empty;
        if (subtitleLabel != null)
            subtitleLabel.text = text;

        float duration = Mathf.Max(minimumSubtitleTime, text.Length / charactersPerSecond);
        if (narrationSource != null)
        {
            narrationSource.Stop();
            if (subtitle.narration != null)
            {
                narrationSource.clip = subtitle.narration;
                narrationSource.Play();
                duration = subtitle.narration.length;
            }
        }

        yield return FadeSubtitle(text.Length > 0 ? 1f : 0f);
        yield return Wait(duration + Mathf.Max(0f, subtitle.extraDelay));

        if (narrationSource != null)
            narrationSource.Stop();
    }

    private IEnumerator Wait(float seconds)
    {
        skipRequested = false;
        for (float elapsed = 0f; elapsed < seconds && !skipRequested; elapsed += Time.deltaTime)
            yield return null;
    }

    private IEnumerator FadeSubtitle(float alpha)
    {
        if (subtitleGroup == null)
            yield break;

        while (!Mathf.Approximately(subtitleGroup.alpha, alpha))
        {
            subtitleGroup.alpha = Mathf.MoveTowards(subtitleGroup.alpha, alpha, Time.deltaTime / subtitleFade);
            yield return null;
        }
    }

    private void ClearSubtitle()
    {
        if (subtitleLabel != null)
            subtitleLabel.text = string.Empty;
        if (subtitleGroup != null)
            subtitleGroup.alpha = 0f;
    }

    private static void HideTooltips(TourPart part)
    {
        if (part == null)
            return;

        foreach (TourTooltip tooltip in part.tooltips)
        {
            if (tooltip != null)
                tooltip.Hide();
        }
    }

    private static bool SkipPressed()
    {
        return Input.GetMouseButtonDown(0)
            || Input.GetKeyDown(KeyCode.Return)
            || Input.GetKeyDown(KeyCode.KeypadEnter);
    }
}
