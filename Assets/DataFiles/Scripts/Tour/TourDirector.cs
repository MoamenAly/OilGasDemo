using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Runs the tour: welcome, sliding gate, then for each part a guide arrow, narrated subtitles and tooltips one by one.
/// A part with a Gate Panel shows that kiosk hologram instead of its tooltips, and its button opens the gate.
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
        GatePanel,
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

    [Header("Typewriter")]
    [Tooltip("Type each subtitle letter by letter: English left to right, Arabic right to left.")]
    [SerializeField] private bool typewriter = true;
    [Tooltip("Typing ends at this share of the narration clip, so the text finishes a little before the voice.")]
    [SerializeField, Range(0.3f, 1f)] private float typingShareOfNarration = 0.85f;
    [Tooltip("Typing speed for lines that have no narration clip.")]
    [SerializeField, Min(1f)] private float typingCharactersPerSecond = 30f;

    [Tooltip("Hide every part's target (the teleport) at the start, show only the current one together with its arrow, and hide it again when the player arrives.")]
    [SerializeField] private bool showTargetsInOrder = true;
    [SerializeField, Min(0.01f)] private float targetPopDuration = 0.5f;

    [SerializeField] private List<TourPart> parts = new List<TourPart>();

    private TourLanguage appliedStartLanguage;
    private readonly Dictionary<Transform, Vector3> targetScales = new Dictionary<Transform, Vector3>();
    private int partIndex;
    private bool skipRequested;
    private bool typing;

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

        // The kiosk panel's button opens the gate later, so the player walks straight to the first stop.
        if (gate == null || GateOpensFromPanel())
        {
            OnGateOpened();
            return;
        }

        State = TourState.Gate;
        if (locomotion != null)
            locomotion.SetLocked(true);
        gate.Open(OnGateOpened);
    }

    private bool GateOpensFromPanel()
    {
        foreach (TourPart part in parts)
        {
            if (part != null && part.gatePanel != null)
                return true;
        }

        return false;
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

        if (part.gatePanel != null)
            yield return RunGatePanel(part.gatePanel);
        else
            yield return ShowTooltips(part);

        partIndex++;
        BeginGuide();
    }

    private IEnumerator ShowTooltips(TourPart part)
    {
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
    }

    // The hologram rises out of the kiosk and waits for its button; the button opens the gate.
    private IEnumerator RunGatePanel(KioskHologram panel)
    {
        State = TourState.GatePanel;
        bool pressed = false;
        System.Action onPressed = () => pressed = true;
        panel.Pressed += onPressed;
        panel.Show();
        while (!pressed)
            yield return null;
        panel.Pressed -= onPressed;

        if (gate != null)
        {
            bool opened = false;
            gate.Open(() => opened = true);
            while (!opened)
                yield return null;
        }

        while (panel.IsShown)
            yield return null;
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

        // The letters start appearing while the line fades in.
        Coroutine typingRoutine = null;
        int letters = HideLetters();
        if (letters > 0)
        {
            float typingTime = narration != null
                ? narration.length * typingShareOfNarration
                : letters / typingCharactersPerSecond;
            typingRoutine = StartCoroutine(TypeSubtitle(letters, Mathf.Min(typingTime, duration)));
        }

        yield return FadeSubtitle(text.Length > 0 ? 1f : 0f);
        yield return Wait(duration + Mathf.Max(0f, subtitle.extraDelay));

        if (typingRoutine != null)
            StopCoroutine(typingRoutine);
        ShowAllLetters();

        if (narrationSource != null)
            narrationSource.Stop();
    }

    // Hides the subtitle's letters before the typewriter reveals them. Returns how many letters there are to type.
    private int HideLetters()
    {
        if (!typewriter || subtitleLabel == null)
            return 0;

        subtitleLabel.maxVisibleCharacters = 0;
        subtitleLabel.ForceMeshUpdate();
        int letters = subtitleLabel.textInfo != null ? subtitleLabel.textInfo.characterCount : 0;
        if (letters == 0)
            ShowAllLetters();
        return letters;
    }

    // Arabic is stored starting from its first (rightmost) letter, so revealing in order types it right to left.
    private IEnumerator TypeSubtitle(int letters, float seconds)
    {
        typing = true;
        float length = Mathf.Max(0.01f, seconds);
        for (float elapsed = 0f; elapsed < length; elapsed += Time.deltaTime)
        {
            // The first click while typing shows the whole line; the next click skips it.
            if (skipRequested)
            {
                skipRequested = false;
                break;
            }

            subtitleLabel.maxVisibleCharacters = Mathf.CeilToInt(letters * (elapsed / length));
            yield return null;
        }

        ShowAllLetters();
    }

    private void ShowAllLetters()
    {
        typing = false;
        if (subtitleLabel != null)
            subtitleLabel.maxVisibleCharacters = int.MaxValue;
    }

    private IEnumerator Wait(float seconds)
    {
        skipRequested = false;
        // While a line is still typing, a click only finishes the typing (see TypeSubtitle).
        for (float elapsed = 0f; elapsed < seconds && !(skipRequested && !typing); elapsed += Time.deltaTime)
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
        ShowAllLetters();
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
