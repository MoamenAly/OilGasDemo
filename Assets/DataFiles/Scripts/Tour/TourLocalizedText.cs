using TMPro;
using UnityEngine;

/// <summary>
/// Shows English or Arabic text on this TextMeshPro label, following the tour language.
/// </summary>
[RequireComponent(typeof(TMP_Text))]
[DisallowMultipleComponent]
public class TourLocalizedText : MonoBehaviour
{
    [TextArea(1, 4)]
    public string english;

    [TextArea(1, 4)]
    public string arabic;

    private TMP_Text label;

    private void Awake()
    {
        label = GetComponent<TMP_Text>();
        if (string.IsNullOrEmpty(english))
            english = label.text;
    }

    private void OnEnable()
    {
        TourLocalization.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        TourLocalization.Changed -= Refresh;
    }

    public void Refresh()
    {
        if (label != null)
            TourLocalization.Apply(label, english, arabic);
    }
}
