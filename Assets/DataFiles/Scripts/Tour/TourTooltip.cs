using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;

/// <summary>
/// A world-space tooltip. It stays hidden until Show: the dot pops in, the line draws,
/// the panel unfolds from the end of the line, then its rows and title appear.
/// Hide plays the same steps backwards.
/// </summary>
[DisallowMultipleComponent]
public class TourTooltip : MonoBehaviour
{
    [SerializeField] private DynamicLineRenderer line;
    [SerializeField] private Transform dot;
    [SerializeField] private CanvasGroup panel;
    [SerializeField] private AudioClip showClip;

    [Header("Title")]
    [Tooltip("English title. Empty = the text already on the panel.")]
    [SerializeField] private string englishTitle;
    [Tooltip("Arabic title. Empty = the English title.")]
    [SerializeField] private string arabicTitle;

    [Header("Open")]
    [SerializeField, Min(0.01f)] private float dotDuration = 0.4f;
    [Tooltip("The panel first stretches sideways from the line as a thin strip.")]
    [SerializeField, Min(0.01f)] private float stretchDuration = 0.4f;
    [Tooltip("Then it opens up and down.")]
    [SerializeField, Min(0.01f)] private float unfoldDuration = 0.55f;
    [SerializeField, Min(0.01f)] private float rowDuration = 0.35f;
    [SerializeField, Min(0f)] private float rowStagger = 0.08f;
    [SerializeField, Min(0.01f)] private float titleDuration = 0.5f;

    [Header("Close")]
    [SerializeField, Min(0.01f)] private float closeDuration = 0.35f;

    [Header("Idle")]
    [Tooltip("How much the dot grows while the tooltip stays open. 0 turns it off.")]
    [SerializeField, Range(0f, 0.6f)] private float dotPulse = 0.25f;
    [SerializeField, Min(0.1f)] private float dotPulseDuration = 0.9f;

    private const float StripHeight = 0.03f;

    private readonly List<CanvasGroup> rows = new List<CanvasGroup>();
    private LineRenderer lineRenderer;
    private TMP_Text title;
    private Vector3 dotScale = Vector3.one;
    private Vector3 panelScale = Vector3.one;
    private float lineWidth = 1f;
    private Sequence sequence;
    private Tween pulse;
    private bool initialized;

    public bool IsShown { get; private set; }

    /// <summary>True until the opening animation has finished.</summary>
    public bool IsOpening { get; private set; }

    private void Awake()
    {
        Initialize();
    }

    private void OnEnable()
    {
        TourLocalization.Changed += RefreshTitle;
    }

    private void OnDisable()
    {
        TourLocalization.Changed -= RefreshTitle;
        StopAnimation();
    }

    /// <summary>Puts the title for the current language on the panel.</summary>
    public void RefreshTitle()
    {
        if (title == null)
            return;

        TourLocalization.Apply(title, englishTitle, arabicTitle);
        if (title.isRightToLeftText || !IsOpening)
            title.maxVisibleCharacters = int.MaxValue;
    }

    public void Show()
    {
        Initialize();
        if (IsShown)
            return;

        StopAnimation();
        HideImmediate();
        IsShown = true;
        IsOpening = true;
        gameObject.SetActive(true);

        // Build the layout now, while nothing is visible, so the panel does not hitch when it opens.
        if (panel != null)
        {
            panel.gameObject.SetActive(true);
            RefreshTitle();
            Canvas.ForceUpdateCanvases();
        }

        if (showClip != null)
            AudioSource.PlayClipAtPoint(showClip, transform.position, 0.6f);

        sequence = NewSequence();
        if (dot != null)
            sequence.Append(dot.DOScale(dotScale, dotDuration).SetEase(Ease.OutBack, 1.4f));
        sequence.OnComplete(DrawLine);
    }

    public void Hide()
    {
        Initialize();
        if (!IsShown)
            return;

        StopAnimation();
        IsShown = false;

        sequence = NewSequence();
        if (panel != null)
        {
            Transform sheet = panel.transform;
            Vector3 strip = new Vector3(panelScale.x, panelScale.y * StripHeight, panelScale.z);
            sequence.Append(sheet.DOScale(strip, closeDuration).SetEase(Ease.InOutCubic));

            // Rows stay until the sheet is nearly closed, so it never turns into a blank block.
            foreach (CanvasGroup row in rows)
                sequence.Insert(closeDuration * 0.7f, Fade(row, 0f, closeDuration * 0.3f));
            sequence.Append(sheet.DOScaleX(0f, closeDuration * 0.8f).SetEase(Ease.InCubic));
            sequence.Join(Fade(panel, 0f, closeDuration * 0.8f));
        }

        if (lineRenderer != null)
            sequence.Append(DOTween.To(() => lineRenderer.widthMultiplier, value => lineRenderer.widthMultiplier = value, 0f, closeDuration).SetEase(Ease.InOutSine));
        if (dot != null)
            sequence.Join(dot.DOScale(Vector3.zero, closeDuration).SetEase(Ease.InBack));
        sequence.OnComplete(HideImmediate);
    }

    private void DrawLine()
    {
        if (line == null || lineRenderer == null)
        {
            OpenPanel();
            return;
        }

        line.AnimationFinished -= OpenPanel;
        line.AnimationFinished += OpenPanel;
        line.AnimateLine();
        lineRenderer.enabled = true;
    }

    private void OpenPanel()
    {
        if (line != null)
            line.AnimationFinished -= OpenPanel;

        if (panel == null)
        {
            FinishOpening();
            return;
        }

        Transform sheet = panel.transform;
        sheet.localScale = new Vector3(0f, panelScale.y * StripHeight, panelScale.z);

        sequence = NewSequence();
        sequence.Append(Fade(panel, 1f, stretchDuration * 0.5f));
        sequence.Join(sheet.DOScaleX(panelScale.x, stretchDuration).SetEase(Ease.InOutSine));

        float unfold = stretchDuration * 0.9f;
        sequence.Insert(unfold, sheet.DOScaleY(panelScale.y, unfoldDuration).SetEase(Ease.InOutCubic));

        // Rows start with the unfold, so the sheet is never a blank block.
        float rowStart = unfold + 0.02f;
        for (int i = 0; i < rows.Count; i++)
        {
            float at = rowStart + i * rowStagger;
            sequence.Insert(at, Fade(rows[i], 1f, rowDuration).SetEase(Ease.OutSine));
            sequence.Insert(at, rows[i].transform.DOScale(Vector3.one, rowDuration).SetEase(Ease.OutCubic));
        }

        // Arabic is drawn right to left, so it fades in with its row instead of typing.
        if (title != null && !title.isRightToLeftText)
        {
            title.ForceMeshUpdate();
            int length = title.textInfo != null ? title.textInfo.characterCount : title.text.Length;
            sequence.Insert(unfold + unfoldDuration * 0.4f, DOTween.To(() => 0, value => title.maxVisibleCharacters = value, length, titleDuration).SetEase(Ease.Linear));
        }

        sequence.OnComplete(FinishOpening);
    }

    private void FinishOpening()
    {
        IsOpening = false;
        if (title != null)
            title.maxVisibleCharacters = int.MaxValue;
        if (dot != null && dotPulse > 0f)
            pulse = dot.DOScale(dotScale * (1f + dotPulse), dotPulseDuration).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
    }

    private void Initialize()
    {
        if (initialized)
            return;

        initialized = true;
        if (line == null)
            line = GetComponent<DynamicLineRenderer>();
        if (line != null)
            lineRenderer = line.GetComponent<LineRenderer>();
        if (lineRenderer != null)
            lineWidth = lineRenderer.widthMultiplier;
        if (panel == null)
            panel = GetComponentInChildren<CanvasGroup>(true);
        if (dot != null)
            dotScale = dot.localScale;
        if (panel != null)
        {
            panelScale = panel.transform.localScale;
            title = panel.GetComponentInChildren<TMP_Text>(true);
            if (title != null && string.IsNullOrEmpty(englishTitle))
                englishTitle = title.text;
            CollectRows();
        }

        HideImmediate();
    }

    // The rows are the direct children of the sheet inside the canvas.
    private void CollectRows()
    {
        if (panel.transform.childCount == 0)
            return;

        foreach (Transform child in panel.transform.GetChild(0))
        {
            CanvasGroup group = child.GetComponent<CanvasGroup>();
            if (group == null)
                group = child.gameObject.AddComponent<CanvasGroup>();
            rows.Add(group);
        }
    }

    private void HideImmediate()
    {
        if (dot != null)
            dot.localScale = Vector3.zero;

        if (lineRenderer != null)
        {
            lineRenderer.enabled = false;
            lineRenderer.widthMultiplier = lineWidth;
        }

        foreach (CanvasGroup row in rows)
        {
            row.alpha = 0f;
            row.transform.localScale = new Vector3(0.92f, 0.92f, 1f);
        }

        if (title != null)
            title.maxVisibleCharacters = title.isRightToLeftText ? int.MaxValue : 0;

        if (panel != null)
        {
            panel.alpha = 0f;
            panel.transform.localScale = panelScale;
            panel.gameObject.SetActive(false);
        }
    }

    private void StopAnimation()
    {
        if (sequence != null && sequence.IsActive())
            sequence.Kill();
        sequence = null;

        if (pulse != null && pulse.IsActive())
            pulse.Kill();
        pulse = null;

        if (line != null)
        {
            line.AnimationFinished -= OpenPanel;
            if (line.IsAnimating)
                line.StopAnimation();
        }

        IsOpening = false;
    }

    private Sequence NewSequence()
    {
        return DOTween.Sequence().SetLink(gameObject);
    }

    private static Tween Fade(CanvasGroup group, float alpha, float duration)
    {
        return DOTween.To(() => group.alpha, value => group.alpha = value, alpha, duration);
    }
}
