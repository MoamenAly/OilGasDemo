using System.Collections;
using System.Collections.Generic;
using RTLTMPro;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Welcome, sliding gate, then a guide line to each part and tooltips shown one by one.
/// </summary>
public class TourDirector : MonoBehaviour
{
    private enum TourState
    {
        Welcome,
        Gate,
        Guide,
        Tooltips,
        Done
    }

    [FoldoutGroup("References")]
    [SerializeField] private WelcomeGate welcome;
    [FoldoutGroup("References")]
    [SerializeField] private SlidingGate gate;
    [FoldoutGroup("References")]
    [SerializeField] private PlayerLocomotionLock locomotion;
    [FoldoutGroup("References")]
    [SerializeField] private Transform player;
    [FoldoutGroup("References")]
    [SerializeField] private TourGuideLine guidance;
    [FoldoutGroup("References")]
    [FormerlySerializedAs("subtitle")]
    [SerializeField] private RTLTextMeshPro subtitleLabel;
    [FoldoutGroup("References")]
    [SerializeField] private AudioSource narrationSource;

    [SerializeField] private List<TourPart> parts = new List<TourPart>();

    [LabelText("Preview Part")]
    [SerializeField] private int previewPartIndex;

    private TourState state = TourState.Welcome;
    private int partIndex;
    private int tooltipIndex;
    private Coroutine tooltipRoutine;
    private bool skipRequested;

    private void Awake()
    {
        if (welcome != null)
            welcome.Entered += OnWelcomeEntered;
    }

    private void Start()
    {
        if (!Application.isPlaying)
            return;

        if (subtitleLabel != null)
            subtitleLabel.text = string.Empty;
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
        if (!Application.isPlaying)
            return;

        if (state == TourState.Guide)
            TryArrive();
        else if (state == TourState.Tooltips && SkipPressed())
            skipRequested = true;
    }

    private void OnWelcomeEntered()
    {
        if (state != TourState.Welcome)
            return;

        state = TourState.Gate;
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
        if (parts == null || partIndex >= parts.Count)
        {
            state = TourState.Done;
            if (subtitleLabel != null)
                subtitleLabel.text = string.Empty;
            if (guidance != null)
                guidance.Hide();
            return;
        }

        TourPart part = parts[partIndex];
        state = TourState.Guide;
        if (guidance != null && player != null && part != null && part.target != null)
            guidance.Show(player, part.target);
    }

    private void TryArrive()
    {
        TourPart part = parts[partIndex];
        if (part == null || player == null || part.target == null)
            return;

        float reach = Mathf.Max(0.1f, part.reachDistance);
        if (Vector3.Distance(player.position, part.target.position) > reach)
            return;

        if (guidance != null)
            guidance.Hide();

        tooltipIndex = 0;
        state = TourState.Tooltips;
        PlayTooltip();
    }

    private void PlayTooltip()
    {
        TourPart part = parts[partIndex];
        if (part == null || part.tooltips == null || tooltipIndex >= part.tooltips.Count)
        {
            partIndex++;
            if (subtitleLabel != null)
                subtitleLabel.text = string.Empty;
            BeginGuide();
            return;
        }

        if (tooltipRoutine != null)
            StopCoroutine(tooltipRoutine);

        tooltipRoutine = StartCoroutine(ShowTooltip(part.tooltips[tooltipIndex]));
    }

    private IEnumerator ShowTooltip(TourTooltip tooltip)
    {
        skipRequested = false;
        if (subtitleLabel != null)
            subtitleLabel.text = tooltip.text ?? string.Empty;

        if (narrationSource != null)
        {
            narrationSource.Stop();
            if (tooltip.narration != null)
                narrationSource.PlayOneShot(tooltip.narration);
        }

        float wait = Mathf.Max(0f, tooltip.delay);
        if (tooltip.narration != null)
            wait = Mathf.Max(wait, tooltip.narration.length);

        float elapsed = 0f;
        while (elapsed < wait && !skipRequested)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }

        tooltipIndex++;
        PlayTooltip();
    }

    private static bool SkipPressed()
    {
        return Input.GetMouseButtonDown(0)
            || Input.GetKeyDown(KeyCode.Return)
            || Input.GetKeyDown(KeyCode.KeypadEnter);
    }

#if UNITY_EDITOR
    private void OnEnable()
    {
        UnityEditor.EditorApplication.update += EditorPreview;
    }

    private void OnDisable()
    {
        UnityEditor.EditorApplication.update -= EditorPreview;
    }

    private void EditorPreview()
    {
        if (this == null)
        {
            UnityEditor.EditorApplication.update -= EditorPreview;
            return;
        }

        if (Application.isPlaying || guidance == null || player == null || parts == null || parts.Count == 0)
            return;

        int index = Mathf.Clamp(previewPartIndex, 0, parts.Count - 1);
        TourPart part = parts[index];
        if (part == null || part.target == null)
            return;

        guidance.Show(player, part.target);
    }
#endif
}
