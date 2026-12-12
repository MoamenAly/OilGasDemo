using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Runs the tour: welcome, sliding gate, then for each part a guide arrow, narrated subtitles and tooltips one by one.
/// </summary>
// Runs first so the Arabic font is ready before any label shows text.
[DefaultExecutionOrder(-100)]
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
    [Tooltip("Any TextMeshPro text. Arabic lines are shaped and drawn right to left automatically.")]
    [FormerlySerializedAs("subtitle")]
    [SerializeField] private TMP_Text subtitleLabel;
    [SerializeField] private CanvasGroup subtitleGroup;

    [Header("Language")]
    [Tooltip("Language the tour opens in. The player can still change it on the welcome screen. Changing it here during Play switches the language straight away.")]
    [SerializeField] private TourLanguage startLanguage = TourLanguage.Arabic;
    [Tooltip("Open in the language the player chose last time instead of the Start Language.")]
    [SerializeField] private bool rememberLastChoice;

    [Header("Arabic")]
    [Tooltip("Font used for subtitle lines that contain Arabic. Other lines keep the label's own font.")]
    [SerializeField] private TMP_FontAsset arabicFont;
    [Tooltip("Show digits in Arabic lines as English digits (123) instead of Arabic-Indic digits.")]
    [SerializeField] private bool keepEnglishDigits = true;
    [SerializeField] private AudioSource narrationSource;

    [Tooltip("Reading speed for subtitles that have no narration clip.")]
    [SerializeField, Min(1f)] private float charactersPerSecond = 16f;
    [SerializeField, Min(0.1f)] private float minimumSubtitleTime = 2.5f;
    [SerializeField, Min(0.01f)] private float subtitleFade = 0.3f;

    [Tooltip("Hide every part's target (the teleport) at the start, show only the current one together with its arrow, and hide it again when the player arrives.")]
    [SerializeField] private bool showTargetsInOrder = true;
    [SerializeField, Min(0.01f)] private float targetPopDuration = 0.5f;

    [SerializeField] private List<TourPart> parts = new List<TourPart>();

    private TourLanguage appliedStartLanguage;
    private readonly Dictionary<Transform, Vector3> targetScales = new Dictionary<Transform, Vector3>();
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

        if (subtitleLabel == null && subtitleGroup != null)
            subtitleLabel = subtitleGroup.GetComponentInChildren<TMP_Text>(true);
        if (subtitleGroup == null && subtitleLabel != null)
            subtitleGroup = subtitleLabel.GetComponentInParent<CanvasGroup>();
        TourLocalization.ArabicFont = arabicFont;
        TourLocalization.KeepEnglishDigits = keepEnglishDigits;
        TourLocalization.Configure(startLanguage, rememberLastChoice);
        appliedStartLanguage = startLanguage;
    }

    private void Start()
    {
        ClearSubtitle();
        if (guidance != null)
            guidance.Hide();

        // Without a welcome screen the player waits frozen; the welcome screen sets its own controls.
        if (locomotion != null && welcome == null)
            locomotion.SetLocked(true);

        if (showTargetsInOrder)
        {
            foreach (TourPart part in parts)
            {
                if (part != null && part.target != null)
                {
                    targetScales[part.target] = part.target.localScale;
                    part.target.gameObject.SetActive(false);
                }
            }
        }
    }

    private void OnDestroy()
    {
        if (welcome != null)
            welcome.Entered -= OnWelcomeEntered;
    }

    private void OnValidate()
    {
        // Only react when Start Language itself was changed in the Inspector during Play.
        if (!Application.isPlaying || !isActiveAndEnabled || startLanguage == appliedStartLanguage)
            return;

        appliedStartLanguage = startLanguage;
        TourLocalization.Set(startLanguage);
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
            if (locomotion != null)
                locomotion.SetMovementLocked(false);
            ClearSubtitle();
            if (guidance != null)
                guidance.Hide();
            return;
        }

        if (partIndex > 0)
            HideTooltips(parts[partIndex - 1]);

        TourPart part = parts[partIndex];
        State = TourState.Guide;
        if (locomotion != null)
            locomotion.SetMovementLocked(false);
        ShowTarget(part.target);
        if (guidance != null)
            guidance.Show(player, part.target, part.pathPoints, part.pathWidth, part.pathStyle);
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
        HideTarget(part.target);

        // Stand still at the stop, but keep looking around, until the next arrow appears.
        if (locomotion != null)
            locomotion.SetMovementLocked(true);

        StartCoroutine(PlayPart(part));
    }

    // The current teleport pops up with its arrow.
    private void ShowTarget(Transform target)
    {
        if (!showTargetsInOrder || target == null || !targetScales.TryGetValue(target, out Vector3 scale))
            return;

        target.DOKill();
        target.gameObject.SetActive(true);
        target.localScale = Vector3.zero;
        target.DOScale(scale, targetPopDuration).SetEase(Ease.OutBack).SetLink(target.gameObject);
    }

    // ...and shrinks away once the player has reached it.
    private void HideTarget(Transform target)
    {
        if (!showTargetsInOrder || target == null || !targetScales.ContainsKey(target))
            return;

        target.DOKill();
        target.DOScale(Vector3.zero, targetPopDuration).SetEase(Ease.InBack).SetLink(target.gameObject)
            .OnComplete(() => target.gameObject.SetActive(false));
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
        string text = TourLocalization.Pick(subtitle.text, subtitle.arabicText) ?? string.Empty;
        AudioClip narration = TourLocalization.IsArabic ? subtitle.arabicNarration : subtitle.narration;
        TourLocalization.SetText(subtitleLabel, text);

        float duration = Mathf.Max(minimumSubtitleTime, text.Length / charactersPerSecond);
        if (narrationSource != null)
        {
            narrationSource.Stop();
            if (narration != null)
            {
                narrationSource.clip = narration;
                narrationSource.volume = 1f;
                narrationSource.Play();
                duration = narration.length;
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
