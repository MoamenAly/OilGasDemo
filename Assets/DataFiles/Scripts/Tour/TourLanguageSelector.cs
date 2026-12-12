using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Language buttons on the welcome screen. The chosen language is highlighted and remembered.
/// </summary>
public class TourLanguageSelector : MonoBehaviour
{
    [SerializeField] private Button englishButton;
    [SerializeField] private Button arabicButton;
    [SerializeField] private Color selectedColor = new Color(0.16f, 0.85f, 0.95f, 1f);
    [SerializeField] private Color normalColor = new Color(0.16f, 0.85f, 0.95f, 0.22f);
    [SerializeField] private AudioClip clickClip;

    private void Awake()
    {
        if (englishButton != null)
            englishButton.onClick.AddListener(() => Choose(TourLanguage.English));
        if (arabicButton != null)
            arabicButton.onClick.AddListener(() => Choose(TourLanguage.Arabic));
    }

    private void OnEnable()
    {
        TourLocalization.Changed += Highlight;
        Highlight();
    }

    private void OnDisable()
    {
        TourLocalization.Changed -= Highlight;
    }

    public void Choose(TourLanguage language)
    {
        if (clickClip != null)
            AudioSource.PlayClipAtPoint(clickClip, Camera.main != null ? Camera.main.transform.position : transform.position, 0.7f);
        TourLocalization.Set(language);
    }

    private void Highlight()
    {
        Paint(englishButton, TourLocalization.Current == TourLanguage.English);
        Paint(arabicButton, TourLocalization.Current == TourLanguage.Arabic);
    }

    private void Paint(Button button, bool selected)
    {
        if (button == null)
            return;

        Graphic graphic = button.targetGraphic;
        if (graphic != null)
            graphic.color = selected ? selectedColor : normalColor;
    }
}
