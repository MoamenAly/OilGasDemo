using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A hologram panel that rises out of a kiosk. It shows a plan of the station and a button that opens the gate.
/// Show: a light beam shoots up from the kiosk, the panel rises out of it as a thin strip, unfolds, flickers,
/// then its contents appear. The player aims at the button with the crosshair and clicks (or presses Enter).
/// Hide plays it backwards and sinks the panel back into the kiosk.
/// </summary>
[DisallowMultipleComponent]
public class KioskHologram : MonoBehaviour
{
    [Header("Parts")]
    [Tooltip("The hologram sheet inside a world-space canvas. It needs a Canvas Group (added if missing).")]
    [SerializeField] private RectTransform panel;
    [Tooltip("Optional. Its direct children appear one after another. Empty = the panel's own children.")]
    [SerializeField] private RectTransform content;
    [Tooltip("Optional light beam from the kiosk up to the panel. Grows on its local Y axis, so put its pivot at the bottom.")]
    [SerializeField] private Transform beam;
    [Tooltip("Optional line that sweeps down the panel over and over.")]
    [SerializeField] private RectTransform scanline;
    [SerializeField] private Button openGateButton;
    [Tooltip("Optional. Pulses while the panel waits for the button. Usually the gate icon inside the button.")]
    [SerializeField] private Transform buttonIcon;

    [Header("Text")]
    [SerializeField] private TMP_Text titleLabel;
    [SerializeField] private string englishTitle = "Station Plan";
    [SerializeField] private string arabicTitle = "مخطط المحطة";
    [SerializeField] private TMP_Text buttonLabel;
    [SerializeField] private string englishButton = "Open Gate";
    [SerializeField] private string arabicButton = "افتح البوابة";
    [Tooltip("Optional short instruction on the panel. Keep it to one line: Arabic lines are not wrapped.")]
    [SerializeField] private TMP_Text hintLabel;
    [SerializeField] private string englishHint = "Click the icon to open the gate";
    [SerializeField] private string arabicHint = "انقر على الأيقونة لفتح البوابة";
    [Tooltip("Optional label next to the You Are Here marker.")]
    [SerializeField] private TMP_Text youAreHereLabel;
    [SerializeField] private string englishYouAreHere = "You are here";
    [SerializeField] private string arabicYouAreHere = "أنت هنا";
    [Tooltip("In Arabic, mirror the panel's layout left to right (the plan and the button swap sides), so it reads right to left.")]
    [SerializeField] private bool mirrorInArabic = true;

    [Header("Station Plan")]
    [SerializeField] private RawImage planImage;
    [Tooltip("A ready-made plan image. Leave empty to take a picture with the Plan Camera instead.")]
    [SerializeField] private Texture planTexture;
    [Tooltip("A camera above the station looking straight down (Orthographic works best). Kept off; it takes one picture when the panel opens.")]
    [SerializeField] private Camera planCamera;
    [SerializeField, Min(64)] private int planResolution = 1024;
    [Tooltip("Keep the plan camera running while the panel is open, instead of a single picture.")]
    [SerializeField] private bool livePlan;
    [Tooltip("Optional marker inside the plan image that shows where the player stands. Needs the Plan Camera.")]
    [SerializeField] private RectTransform youAreHere;
    [Tooltip("The player, for the You Are Here marker. Empty = the main camera.")]
    [SerializeField] private Transform player;

    [Header("Sound")]
    [Tooltip("Plays when the hologram rises out of the kiosk.")]
    [SerializeField] private AudioClip appearClip;
    [Tooltip("Loops quietly while the hologram is open.")]
    [SerializeField] private AudioClip humClip;
    [SerializeField] private AudioClip buttonClip;
    [SerializeField] private AudioClip closeClip;
    [SerializeField, Range(0f, 1f)] private float volume = 0.8f;
    [SerializeField, Range(0f, 1f)] private float humVolume = 0.25f;

    [Header("Open")]
    [Tooltip("How far below its resting place the panel starts, in metres (inside the kiosk).")]
    [SerializeField, Min(0f)] private float riseHeight = 0.6f;
    [SerializeField, Min(0.01f)] private float beamDuration = 0.3f;
    [SerializeField, Min(0.01f)] private float riseDuration = 0.7f;
    [SerializeField, Min(0.01f)] private float unfoldDuration = 0.45f;
    [SerializeField, Min(0f)] private float flickerDuration = 0.3f;
    [SerializeField, Min(0.01f)] private float rowDuration = 0.35f;
    [SerializeField, Min(0f)] private float rowStagger = 0.08f;

    [Header("Close")]
    [Tooltip("Seconds between the button press and the panel closing.")]
    [SerializeField, Min(0f)] private float closeDelay = 0.5f;
    [SerializeField, Min(0.01f)] private float closeDuration = 0.4f;

    [Header("Idle")]
    [Tooltip("How far the panel floats up and down while open, in metres. 0 turns it off.")]
    [SerializeField, Min(0f)] private float bobHeight = 0.02f;
    [SerializeField, Min(0.1f)] private float bobDuration = 2.4f;
    [SerializeField, Min(0.1f)] private float scanDuration = 2.2f;
    [SerializeField, Range(0f, 0.4f)] private float iconPulse = 0.1f;

    [Header("Crosshair")]
    [SerializeField, Min(2f)] private float crosshairSize = 14f;
    [SerializeField] private Color crosshairColor = new Color(1f, 1f, 1f, 0.85f);
    [SerializeField] private Color crosshairHoverColor = new Color(0.16f, 0.86f, 0.95f, 1f);

    private const float StripHeight = 0.03f;

    private readonly List<CanvasGroup> rows = new List<CanvasGroup>();
    private readonly List<RowLayout> layouts = new List<RowLayout>();
    private readonly List<Tween> idle = new List<Tween>();
    private CanvasGroup panelGroup;
    private Vector3 panelRest;
    private Vector3 panelScale = Vector3.one;
    private Vector3 beamScale = Vector3.one;
    private Vector3 iconScale = Vector3.one;
    private AudioSource audioSource;
    private AudioSource humSource;
    private RenderTexture planTarget;
    private TourCrosshair crosshair;
    private Sequence sequence;
    private bool ready;
    private bool pressed;
    private bool initialized;

    /// <summary>Raised once when the player presses the Open Gate button.</summary>
    public event Action Pressed;

    public bool IsShown { get; private set; }

    /// <summary>True while the panel is opening or closing.</summary>
    public bool IsAnimating { get; private set; }

    private void Awake()
    {
        Initialize();
    }

    private void OnEnable()
    {
        TourLocalization.Changed += RefreshText;
    }

    private void OnDisable()
    {
        TourLocalization.Changed -= RefreshText;
        StopAnimation();
        crosshair?.SetVisible(false);
    }

    private void OnDestroy()
    {
        if (openGateButton != null)
            openGateButton.onClick.RemoveListener(Press);
        crosshair?.Destroy();
        if (planTarget != null)
        {
            if (planCamera != null && planCamera.targetTexture == planTarget)
                planCamera.targetTexture = null;
            planTarget.Release();
            Destroy(planTarget);
        }
    }

    private void Update()
    {
        if (!IsShown)
            return;

        UpdateYouAreHere();
        if (!ready || pressed || crosshair == null || panel == null)
            return;

        Button aimed = crosshair.UpdateAim(panel);
        if (Input.GetMouseButtonDown(0) && aimed != null && aimed.IsInteractable())
            aimed.onClick.Invoke();
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            Press();
    }

    public void Show()
    {
        Initialize();
        if (IsShown || panel == null)
            return;

        StopAnimation();
        HideImmediate();
        IsShown = true;
        IsAnimating = true;
        ready = false;
        pressed = false;

        Canvas canvas = panel.GetComponentInParent<Canvas>();
        if (canvas != null && canvas.renderMode == RenderMode.WorldSpace && canvas.worldCamera == null)
            canvas.worldCamera = Camera.main;

        // Build the layout now, while nothing is visible, so the panel does not hitch when it opens.
        panel.gameObject.SetActive(true);
        if (beam != null)
            beam.gameObject.SetActive(true);
        RefreshText();
        StartCoroutine(CapturePlan());
        Canvas.ForceUpdateCanvases();
        if (openGateButton != null)
            openGateButton.interactable = false;

        Play(appearClip);

        sequence = NewSequence();
        if (beam != null)
            sequence.Append(beam.DOScaleY(beamScale.y, beamDuration).SetEase(Ease.OutCubic));

        // Rise out of the kiosk as a thin strip that widens on the way up.
        float rise = sequence.Duration() * 0.6f;
        sequence.Insert(rise, Fade(panelGroup, 1f, riseDuration * 0.3f));
        sequence.Insert(rise, panel.DOLocalMove(panelRest, riseDuration).SetEase(Ease.OutCubic));
        sequence.Insert(rise, panel.DOScaleX(panelScale.x, riseDuration * 0.85f).SetEase(Ease.OutBack, 1.2f));

        // Then unfold up and down.
        float unfold = rise + riseDuration * 0.85f;
        sequence.Insert(unfold, panel.DOScaleY(panelScale.y, unfoldDuration).SetEase(Ease.InOutCubic));

        // A hologram never switches on cleanly: a few quick flickers.
        float flicker = unfold + unfoldDuration;
        if (flickerDuration > 0f)
        {
            float step = flickerDuration / 4f;
            sequence.Insert(flicker, Fade(panelGroup, 0.35f, step));
            sequence.Insert(flicker + step, Fade(panelGroup, 1f, step));
            sequence.Insert(flicker + step * 2f, Fade(panelGroup, 0.6f, step));
            sequence.Insert(flicker + step * 3f, Fade(panelGroup, 1f, step));
        }

        // Rows start with the unfold, so the sheet is never a blank block.
        for (int i = 0; i < rows.Count; i++)
        {
            float at = unfold + 0.05f + i * rowStagger;
            sequence.Insert(at, Fade(rows[i], 1f, rowDuration).SetEase(Ease.OutSine));
            sequence.Insert(at, rows[i].transform.DOScale(Vector3.one, rowDuration).SetEase(Ease.OutCubic));
        }

        sequence.OnComplete(FinishOpening);
    }

    public void Hide()
    {
        Initialize();
        if (!IsShown || panel == null)
            return;

        StopAnimation();
        ready = false;
        IsAnimating = true;
        crosshair?.SetVisible(false);
        StopHum();
        Play(closeClip);

        Vector3 sunk = panelRest - Vector3.up * RiseInPanelUnits();
        Vector3 strip = new Vector3(panelScale.x, panelScale.y * StripHeight, panelScale.z);

        sequence = NewSequence();
        foreach (CanvasGroup row in rows)
            sequence.Insert(0f, Fade(row, 0f, closeDuration * 0.5f));
        sequence.Insert(0f, Fade(panelGroup, 0.4f, closeDuration * 0.15f));
        sequence.Insert(closeDuration * 0.15f, Fade(panelGroup, 1f, closeDuration * 0.15f));
        sequence.Insert(closeDuration * 0.3f, panel.DOScale(strip, closeDuration).SetEase(Ease.InOutCubic));
        sequence.Append(panel.DOScaleX(0f, closeDuration).SetEase(Ease.InCubic));
        sequence.Join(panel.DOLocalMove(sunk, closeDuration).SetEase(Ease.InCubic));
        sequence.Join(Fade(panelGroup, 0f, closeDuration));
        if (beam != null)
            sequence.Append(beam.DOScaleY(0f, beamDuration).SetEase(Ease.InCubic));

        sequence.OnComplete(() =>
        {
            HideImmediate();
            IsShown = false;
            IsAnimating = false;
        });
    }

    /// <summary>The Open Gate button: raises Pressed once, then closes the panel.</summary>
    public void Press()
    {
        if (!IsShown || !ready || pressed)
            return;

        pressed = true;
        if (openGateButton != null)
            openGateButton.interactable = false;
        crosshair?.SetVisible(false);
        Play(buttonClip);

        if (buttonIcon != null)
        {
            KillIdle();
            buttonIcon.localScale = iconScale;
            buttonIcon.DOPunchScale(iconScale * 0.25f, 0.35f, 8, 0.6f).SetLink(gameObject);
        }

        Pressed?.Invoke();
        DOVirtual.DelayedCall(closeDelay, Hide).SetLink(gameObject);
    }

    /// <summary>Puts the panel's text for the current language on it, and mirrors the layout for Arabic.</summary>
    public void RefreshText()
    {
        Initialize();
        TourLocalization.Apply(titleLabel, englishTitle, arabicTitle);
        TourLocalization.Apply(buttonLabel, englishButton, arabicButton);
        TourLocalization.Apply(hintLabel, englishHint, arabicHint);
        TourLocalization.Apply(youAreHereLabel, englishYouAreHere, arabicYouAreHere);
        ApplyDirection();
    }

    // Right to left: each row moves to the other side of the panel. The plan picture itself is never flipped.
    private void ApplyDirection()
    {
        bool mirror = mirrorInArabic && TourLocalization.IsArabic;
        foreach (RowLayout layout in layouts)
        {
            RectTransform rect = layout.rect;
            if (rect == null)
                continue;

            if (!mirror)
            {
                rect.anchorMin = layout.anchorMin;
                rect.anchorMax = layout.anchorMax;
                rect.pivot = layout.pivot;
                rect.anchoredPosition = layout.anchoredPosition;
                continue;
            }

            rect.anchorMin = new Vector2(1f - layout.anchorMax.x, layout.anchorMin.y);
            rect.anchorMax = new Vector2(1f - layout.anchorMin.x, layout.anchorMax.y);
            rect.pivot = new Vector2(1f - layout.pivot.x, layout.pivot.y);
            rect.anchoredPosition = new Vector2(-layout.anchoredPosition.x, layout.anchoredPosition.y);
        }
    }

    private void FinishOpening()
    {
        IsAnimating = false;
        ready = true;
        if (openGateButton != null)
            openGateButton.interactable = true;

        crosshair ??= new TourCrosshair("Kiosk Crosshair", crosshairSize, crosshairColor, crosshairHoverColor);
        crosshair.SetVisible(true);
        StartIdle();
    }

    private void StartIdle()
    {
        KillIdle();
        if (bobHeight > 0f)
        {
            Vector3 up = panelRest + Vector3.up * MetresInPanelUnits(bobHeight);
            idle.Add(panel.DOLocalMove(up, bobDuration * 0.5f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject));
        }

        if (scanline != null)
        {
            RectTransform area = scanline.parent as RectTransform;
            float half = area != null ? area.rect.height * 0.5f : 100f;
            scanline.gameObject.SetActive(true);
            scanline.anchoredPosition = new Vector2(scanline.anchoredPosition.x, half);
            idle.Add(scanline.DOAnchorPosY(-half, scanDuration).SetEase(Ease.Linear).SetLoops(-1, LoopType.Restart).SetLink(gameObject));
        }

        if (buttonIcon != null && iconPulse > 0f)
            idle.Add(buttonIcon.DOScale(iconScale * (1f + iconPulse), 0.7f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject));

        if (humClip != null && humSource != null)
        {
            humSource.clip = humClip;
            humSource.volume = 0f;
            humSource.Play();
            idle.Add(DOTween.To(() => humSource.volume, value => humSource.volume = value, humVolume, 0.6f).SetLink(gameObject));
        }
    }

    private void StopHum()
    {
        if (humSource == null || !humSource.isPlaying)
            return;

        DOTween.To(() => humSource.volume, value => humSource.volume = value, 0f, 0.3f)
            .SetLink(gameObject)
            .OnComplete(() =>
            {
                if (!IsShown || !ready)
                    humSource.Stop();
            });
    }

    private IEnumerator CapturePlan()
    {
        if (planImage == null)
            yield break;

        if (planTexture != null)
        {
            planImage.texture = planTexture;
            yield break;
        }

        if (planCamera == null)
            yield break;

        if (planTarget == null)
        {
            planTarget = new RenderTexture(planResolution, planResolution, 24) { name = "Kiosk Plan" };
            planTarget.Create();
        }

        planCamera.targetTexture = planTarget;
        planImage.texture = planTarget;
        planCamera.enabled = true;

        // Let the camera draw one frame, then switch it off again unless the plan is live.
        yield return null;
        yield return new WaitForEndOfFrame();
        if (!livePlan)
            planCamera.enabled = false;
    }

    private void UpdateYouAreHere()
    {
        if (youAreHere == null)
            return;

        Transform target = player != null ? player : Camera.main != null ? Camera.main.transform : null;
        if (planCamera == null || target == null)
        {
            youAreHere.gameObject.SetActive(false);
            return;
        }

        Vector3 point = planCamera.WorldToViewportPoint(target.position);
        bool inside = point.z > 0f && point.x >= 0f && point.x <= 1f && point.y >= 0f && point.y <= 1f;
        youAreHere.gameObject.SetActive(inside);
        if (!inside)
            return;

        youAreHere.anchorMin = youAreHere.anchorMax = new Vector2(point.x, point.y);
        youAreHere.anchoredPosition = Vector2.zero;
    }

    private void Initialize()
    {
        if (initialized)
            return;

        initialized = true;
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0.8f;

        // The hum loops on its own source, so stopping it never cuts off the other sounds.
        humSource = gameObject.AddComponent<AudioSource>();
        humSource.playOnAwake = false;
        humSource.loop = true;
        humSource.spatialBlend = audioSource.spatialBlend;

        if (planCamera != null && !livePlan)
            planCamera.enabled = false;

        if (openGateButton != null)
        {
            openGateButton.onClick.RemoveListener(Press);
            openGateButton.onClick.AddListener(Press);
        }

        if (buttonIcon != null)
            iconScale = buttonIcon.localScale;
        if (beam != null)
            beamScale = beam.localScale;

        if (panel != null)
        {
            panelGroup = panel.GetComponent<CanvasGroup>();
            if (panelGroup == null)
                panelGroup = panel.gameObject.AddComponent<CanvasGroup>();
            panelRest = panel.localPosition;
            panelScale = panel.localScale;

            Transform rowParent = content != null ? content : panel;
            foreach (Transform child in rowParent)
            {
                if (child == scanline)
                    continue;
                CanvasGroup group = child.GetComponent<CanvasGroup>();
                if (group == null)
                    group = child.gameObject.AddComponent<CanvasGroup>();
                rows.Add(group);
                if (child is RectTransform rect)
                    layouts.Add(new RowLayout { rect = rect, anchorMin = rect.anchorMin, anchorMax = rect.anchorMax, pivot = rect.pivot, anchoredPosition = rect.anchoredPosition });
            }
        }

        HideImmediate();
    }

    private void HideImmediate()
    {
        KillIdle();
        if (beam != null)
        {
            beam.localScale = new Vector3(beamScale.x, 0f, beamScale.z);
            beam.gameObject.SetActive(false);
        }

        foreach (CanvasGroup row in rows)
        {
            row.alpha = 0f;
            row.transform.localScale = new Vector3(0.92f, 0.92f, 1f);
        }

        if (scanline != null)
            scanline.gameObject.SetActive(false);
        if (buttonIcon != null)
            buttonIcon.localScale = iconScale;

        if (panel != null)
        {
            panelGroup.alpha = 0f;
            panel.localPosition = panelRest - Vector3.up * RiseInPanelUnits();
            panel.localScale = new Vector3(panelScale.x * 0.05f, panelScale.y * StripHeight, panelScale.z);
            panel.gameObject.SetActive(false);
        }

        if (planCamera != null && !livePlan)
            planCamera.enabled = false;
    }

    private void StopAnimation()
    {
        if (sequence != null && sequence.IsActive())
            sequence.Kill();
        sequence = null;
        KillIdle();
        IsAnimating = false;
    }

    private void KillIdle()
    {
        foreach (Tween tween in idle)
        {
            if (tween != null && tween.IsActive())
                tween.Kill();
        }

        idle.Clear();
    }

    private void Play(AudioClip clip)
    {
        if (clip != null && audioSource != null)
            audioSource.PlayOneShot(clip, volume);
    }

    // The panel moves in its parent's space, which is usually a scaled-down world canvas.
    private float RiseInPanelUnits()
    {
        return MetresInPanelUnits(riseHeight);
    }

    private float MetresInPanelUnits(float metres)
    {
        Transform parent = panel != null ? panel.parent : null;
        float scale = parent != null ? Mathf.Abs(parent.lossyScale.y) : 1f;
        return scale > 0.000001f ? metres / scale : metres;
    }

    private Sequence NewSequence()
    {
        return DOTween.Sequence().SetLink(gameObject);
    }

    private static Tween Fade(CanvasGroup group, float alpha, float duration)
    {
        return DOTween.To(() => group.alpha, value => group.alpha = value, alpha, duration);
    }

    private struct RowLayout
    {
        public RectTransform rect;
        public Vector2 anchorMin;
        public Vector2 anchorMax;
        public Vector2 pivot;
        public Vector2 anchoredPosition;
    }
}
