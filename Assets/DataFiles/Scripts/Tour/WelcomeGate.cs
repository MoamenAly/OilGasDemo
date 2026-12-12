using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// The welcome screen. The player can look around with the mouse but not walk; a crosshair in the
/// centre of the screen aims at the panel's buttons and a left click presses them. Plays the welcome
/// narration in the chosen language and starts the gate after the Start button, Enter or Return.
/// </summary>
public class WelcomeGate : MonoBehaviour
{
    [Header("Welcome Narration")]
    [SerializeField] private AudioClip englishNarration;
    [SerializeField] private AudioClip arabicNarration;
    [Tooltip("Plays the narration. Empty = the Audio Source on this object.")]
    [SerializeField] private AudioSource narrationSource;
    [Tooltip("Seconds to wait after the scene opens before the narration starts.")]
    [SerializeField, Min(0f)] private float narrationDelay = 0.8f;
    [SerializeField, Min(0.01f)] private float narrationFadeOut = 0.4f;

    [Header("Crosshair")]
    [Tooltip("Diameter in pixels on a 1920 x 1080 screen; scales with the screen.")]
    [SerializeField, Min(2f)] private float crosshairSize = 14f;
    [SerializeField] private Color crosshairColor = new Color(1f, 1f, 1f, 0.85f);
    [SerializeField] private Color crosshairHoverColor = new Color(0.16f, 0.86f, 0.95f, 1f);

    [Header("Welcome Screen")]
    [Tooltip("No longer shown: the welcome screen uses the crosshair. Kept for older scenes.")]
    [SerializeField] private Texture2D cursorTexture;
    [SerializeField] private Vector2 cursorHotspot;
    [SerializeField] private Button enterButton;
    [SerializeField] private GameObject welcomeRoot;
    [SerializeField] private AudioClip clickClip;
    [SerializeField] private PlayerLocomotionLock locomotion;

    public event Action Entered;

    private readonly List<RaycastResult> hits = new List<RaycastResult>();
    private bool consumed;
    private Coroutine narrationRoutine;
    private GameObject crosshairRoot;
    private RectTransform crosshair;
    private Image crosshairImage;
    private Button aimed;
    private PointerEventData pointer;

    private void Awake()
    {
        if (narrationSource == null)
            narrationSource = GetComponent<AudioSource>();
        if (enterButton != null)
            enterButton.onClick.AddListener(Confirm);
    }

    private void OnEnable()
    {
        TourLocalization.Changed += OnLanguageChanged;
    }

    private void Start()
    {
        // Look around, but stay in place, while the welcome screen is open.
        if (locomotion != null)
        {
            locomotion.SetLocked(false);
            locomotion.SetMovementLocked(true);
        }

        LockCursor();
        BuildCrosshair();
        PlayNarration(narrationDelay);
    }

    private void OnDisable()
    {
        TourLocalization.Changed -= OnLanguageChanged;
    }

    private void OnDestroy()
    {
        if (enterButton != null)
            enterButton.onClick.RemoveListener(Confirm);
        if (crosshairRoot != null)
            Destroy(crosshairRoot);
    }

    private void Update()
    {
        if (consumed)
            return;

        LockCursor();
        UpdateAim();
        if (Input.GetMouseButtonDown(0) && aimed != null && aimed.IsInteractable())
            aimed.onClick.Invoke();
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            Confirm();
    }

    public void Confirm()
    {
        if (consumed)
            return;

        consumed = true;
        Aim(null);
        if (crosshairRoot != null)
            crosshairRoot.SetActive(false);
        StopNarration();
        if (clickClip != null)
        {
            Vector3 position = Camera.main != null ? Camera.main.transform.position : transform.position;
            AudioSource.PlayClipAtPoint(clickClip, position);
        }

        if (welcomeRoot != null)
            welcomeRoot.SetActive(false);

        Entered?.Invoke();
    }

    // Finds the welcome button under the centre of the screen.
    private void UpdateAim()
    {
        Button found = null;
        if (EventSystem.current != null && welcomeRoot != null && welcomeRoot.activeInHierarchy)
        {
            pointer ??= new PointerEventData(EventSystem.current);
            pointer.position = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            hits.Clear();
            EventSystem.current.RaycastAll(pointer, hits);
            foreach (RaycastResult hit in hits)
            {
                Button button = hit.gameObject.GetComponentInParent<Button>();
                if (button != null && button.transform.IsChildOf(welcomeRoot.transform))
                {
                    found = button;
                    break;
                }
            }
        }

        Aim(found);
    }

    // Highlights the aimed button the same way the mouse pointer would.
    private void Aim(Button button)
    {
        if (button == aimed)
            return;

        pointer ??= EventSystem.current != null ? new PointerEventData(EventSystem.current) : null;
        if (aimed != null && pointer != null)
            ExecuteEvents.Execute(aimed.gameObject, pointer, ExecuteEvents.pointerExitHandler);
        aimed = button;
        if (aimed != null && pointer != null)
            ExecuteEvents.Execute(aimed.gameObject, pointer, ExecuteEvents.pointerEnterHandler);

        if (crosshairImage != null)
        {
            crosshairImage.color = aimed != null ? crosshairHoverColor : crosshairColor;
            crosshair.sizeDelta = Vector2.one * (aimed != null ? crosshairSize * 1.6f : crosshairSize);
        }
    }

    private void BuildCrosshair()
    {
        crosshairRoot = new GameObject("Welcome Crosshair", typeof(Canvas), typeof(CanvasScaler));
        Canvas canvas = crosshairRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        // Same size on any screen: the size is in pixels of a 1920 x 1080 screen.
        CanvasScaler scaler = crosshairRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;

        GameObject dot = new GameObject("Dot", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        dot.transform.SetParent(crosshairRoot.transform, false);
        crosshair = dot.GetComponent<RectTransform>();
        crosshair.anchorMin = crosshair.anchorMax = new Vector2(0.5f, 0.5f);
        crosshair.sizeDelta = Vector2.one * crosshairSize;
        crosshairImage = dot.GetComponent<Image>();
        crosshairImage.sprite = CircleSprite();
        crosshairImage.color = crosshairColor;
        crosshairImage.raycastTarget = false;
    }

    private static Sprite CircleSprite()
    {
        const int size = 64;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        Color[] pixels = new Color[size * size];
        float radius = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(radius, radius));
                // White dot with a soft dark ring so it reads on bright and dark backgrounds.
                float dotAlpha = Mathf.Clamp01(radius * 0.62f - distance);
                float ringAlpha = Mathf.Clamp01(radius - distance) * 0.45f;
                float alpha = Mathf.Max(dotAlpha, ringAlpha);
                pixels[y * size + x] = Color.Lerp(new Color(0f, 0f, 0f, alpha), new Color(1f, 1f, 1f, alpha), dotAlpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    // Switching language restarts the welcome in the new language.
    private void OnLanguageChanged()
    {
        if (!consumed)
            PlayNarration(0.15f);
    }

    private void PlayNarration(float delay)
    {
        if (narrationSource == null)
            return;

        if (narrationRoutine != null)
            StopCoroutine(narrationRoutine);
        narrationSource.Stop();
        narrationSource.volume = 1f;

        AudioClip clip = TourLocalization.IsArabic ? arabicNarration : englishNarration;
        if (clip != null)
            narrationRoutine = StartCoroutine(PlayAfter(clip, delay));
    }

    private IEnumerator PlayAfter(AudioClip clip, float delay)
    {
        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        narrationSource.clip = clip;
        narrationSource.Play();
        narrationRoutine = null;
    }

    private void StopNarration()
    {
        if (narrationRoutine != null)
        {
            StopCoroutine(narrationRoutine);
            narrationRoutine = null;
        }

        if (narrationSource != null && narrationSource.isPlaying)
            StartCoroutine(FadeOut(narrationSource.clip));
    }

    private IEnumerator FadeOut(AudioClip clip)
    {
        float start = narrationSource.volume;
        for (float t = 0f; t < narrationFadeOut && narrationSource.clip == clip; t += Time.deltaTime)
        {
            narrationSource.volume = Mathf.Lerp(start, 0f, t / narrationFadeOut);
            yield return null;
        }

        // A subtitle may already be using the same source; only stop our own clip.
        if (narrationSource.clip == clip)
            narrationSource.Stop();
        narrationSource.volume = 1f;
    }

    private static void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}
