using System.Collections;
using RTLTMPro;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[DisallowMultipleComponent]
[AddComponentMenu("SimulXR/Welcome Panel")]
public class WelcomePanel : MonoBehaviour
{
    [Header("Text")]
    public string title = "SIMULXR OWT";

    [TextArea(3, 6)]
    public string message = "You will not only learn equipment names. You will follow the water journey and see how each stage protects the next.\n\nPress START or Enter.";

    public string buttonLabel = "START";

    [Header("References")]
    public RTLTextMeshPro titleText;
    public RTLTextMeshPro messageText;
    public RTLTextMeshPro buttonText;
    public Button startButton;
    public RectTransform cursor;
    public GameObject panelRoot;
    public AudioSource uiSource;
    public AudioClip showClip;
    public AudioClip clickClip;

    [Tooltip("Fired when START or Enter is pressed. Wire this to Gate Opener / Open.")]
    public UnityEvent onStart;

    public bool IsOpen { get; private set; }

    CanvasGroup group;
    Vector3 fullScale = Vector3.one;
    Coroutine reveal;

    void Start()
    {
        EnsureChrome();
        ApplyText();
        Open();
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        UnityEditor.EditorApplication.delayCall -= ApplyTextDelayed;
        UnityEditor.EditorApplication.delayCall += ApplyTextDelayed;
    }

    void ApplyTextDelayed()
    {
        if (this == null) return;
        ApplyText();
    }
#endif

    public void ApplyText()
    {
        Set(titleText, title);
        Set(messageText, message);
        Set(buttonText, buttonLabel);
    }

    static void Set(RTLTextMeshPro label, string value)
    {
        if (label == null || value == null) return;
        label.text = value;
    }

    public void Open()
    {
        IsOpen = true;
        if (panelRoot != null)
            panelRoot.SetActive(true);
        PlayerUIMode.SetGameplayInput(false);
        HandCursor.Apply();
        FacePlayer();
        if (uiSource != null && showClip != null)
            uiSource.PlayOneShot(showClip);

        if (reveal != null)
            StopCoroutine(reveal);
        reveal = StartCoroutine(Reveal());
    }

    // Called by the START button.
    public void StartTour()
    {
        if (!IsOpen) return;
        IsOpen = false;

        if (uiSource != null && clickClip != null)
            uiSource.PlayOneShot(clickClip);
        if (panelRoot != null)
            panelRoot.SetActive(false);

        onStart.Invoke();
        StartCoroutine(ResumeGameplayNextFrame());
    }

    IEnumerator ResumeGameplayNextFrame()
    {
        yield return null;
        PlayerUIMode.SetGameplayInput(true);
    }

    IEnumerator Reveal()
    {
        var rect = panelRoot != null ? panelRoot.GetComponent<RectTransform>() : null;
        if (rect != null)
            fullScale = rect.localScale;
        if (group != null)
            group.alpha = 0f;

        float duration = 0.34f;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / duration));
            if (group != null)
                group.alpha = k;
            if (rect != null)
                rect.localScale = fullScale * Mathf.Lerp(0.86f, 1f, k);
            yield return null;
        }

        if (group != null)
            group.alpha = 1f;
        if (rect != null)
            rect.localScale = fullScale;
    }

    void Update()
    {
        if (!IsOpen) return;
        HandCursor.Apply();

#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
            StartTour();
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            StartTour();
#endif
    }

    void LateUpdate()
    {
        if (!IsOpen) return;
        FacePlayer();
    }

    void FacePlayer()
    {
        var cam = Camera.main;
        if (cam == null) return;
        transform.rotation = TourPanelChrome.Facing(transform.position, cam.transform.position);
    }

    void EnsureChrome()
    {
        if (TourPanelChrome.HasChrome(transform))
        {
            group = panelRoot != null ? panelRoot.GetComponent<CanvasGroup>() : null;
            return;
        }

        var canvas = panelRoot != null ? panelRoot.GetComponent<Canvas>() : GetComponentInChildren<Canvas>(true);
        if (canvas == null) return;

        TMP_FontAsset font = titleText != null ? titleText.font : null;
        if (font == null && messageText != null)
            font = messageText.font;

        var built = TourPanelChrome.BuildWelcome(canvas.transform, font, NewChild);
        titleText = built.title;
        messageText = built.message;
        buttonText = built.buttonLabel;
        startButton = built.button;
        cursor = built.cursor;
        group = built.group;
        panelRoot = canvas.gameObject;
        if (startButton != null)
            startButton.onClick.AddListener(StartTour);
    }

    static GameObject NewChild(string name, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go;
    }

}
