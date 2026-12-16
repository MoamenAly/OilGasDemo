using System;
using System.Collections;
using UnityEngine;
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

    private bool consumed;
    private Coroutine narrationRoutine;
    private TourCrosshair crosshair;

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
        crosshair = new TourCrosshair("Welcome Crosshair", crosshairSize, crosshairColor, crosshairHoverColor);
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
        crosshair?.Destroy();
    }

    private void Update()
    {
        if (consumed)
            return;

        LockCursor();
        Button aimed = crosshair != null && welcomeRoot != null ? crosshair.UpdateAim(welcomeRoot.transform) : null;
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
        crosshair?.SetVisible(false);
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
