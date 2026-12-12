using System;
using System.Collections.Generic;
using RTLTMPro;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;

public enum TourLanguage
{
    English,
    Arabic
}

/// <summary>
/// The tour's current language. It starts as the Tour Director's Start Language and can be changed
/// on the welcome screen; with Remember Last Choice on, the player's choice is kept for the next run.
/// Also writes English or Arabic text into any TextMeshPro label: Arabic is shaped,
/// drawn right to left, shown with the Arabic font, and left/right alignment is mirrored.
/// </summary>
public static class TourLocalization
{
    private const string PrefsKey = "Tour.Language";

    private static readonly FastStringBuilder Shaped = new FastStringBuilder(RTLSupport.DefaultBufferSize);
    private static readonly Dictionary<TMP_Text, LabelStyle> Styles = new Dictionary<TMP_Text, LabelStyle>();
    private static bool loaded;
    private static bool remember;
    private static TourLanguage current;

    /// <summary>Raised after the language changes.</summary>
    public static event Action Changed;

    /// <summary>Font used for Arabic text. Set by the Tour Director.</summary>
    public static TMP_FontAsset ArabicFont { get; set; }

    /// <summary>Show digits in Arabic text as 123 instead of Arabic-Indic digits.</summary>
    public static bool KeepEnglishDigits { get; set; } = true;

    public static TourLanguage Current
    {
        get
        {
            Load();
            return current;
        }
    }

    public static bool IsArabic => Current == TourLanguage.Arabic;

    /// <summary>Called by the Tour Director when the scene starts.</summary>
    /// <param name="startLanguage">Language used when the tour opens.</param>
    /// <param name="rememberLastChoice">Open in the language the player chose last time instead.</param>
    public static void Configure(TourLanguage startLanguage, bool rememberLastChoice)
    {
        remember = rememberLastChoice;
        loaded = true;
        TourLanguage language = remember && PlayerPrefs.HasKey(PrefsKey)
            ? (TourLanguage)Mathf.Clamp(PlayerPrefs.GetInt(PrefsKey), 0, 1)
            : startLanguage;
        if (current == language)
            return;

        current = language;
        Changed?.Invoke();
    }

    public static void Set(TourLanguage language)
    {
        Load();
        if (remember)
        {
            PlayerPrefs.SetInt(PrefsKey, (int)language);
            PlayerPrefs.Save();
        }

        if (current == language)
            return;

        current = language;
        Changed?.Invoke();
    }

    /// <summary>The text for the current language; Arabic falls back to English when it is empty.</summary>
    public static string Pick(string english, string arabic)
    {
        return IsArabic && !string.IsNullOrEmpty(arabic) ? arabic : english;
    }

    /// <summary>Writes the text for the current language into the label.</summary>
    public static void Apply(TMP_Text label, string english, string arabic)
    {
        SetText(label, Pick(english, arabic));
    }

    /// <summary>Writes the text into the label, shaping it if it contains Arabic.</summary>
    public static void SetText(TMP_Text label, string text)
    {
        if (label == null)
            return;

        text ??= string.Empty;
        LabelStyle style = StyleOf(label);
        if (!TextUtils.IsRTLInput(text))
        {
            label.font = style.font;
            label.horizontalAlignment = style.alignment;
            label.fontFeatures = new List<OTL_FeatureTag>(style.features);
            label.isRightToLeftText = false;
            label.text = text;
            return;
        }

        Shaped.Clear();
        RTLSupport.FixRTL(text, Shaped, false, true, KeepEnglishDigits);
        Shaped.Reverse();
        if (ArabicFont != null)
            label.font = ArabicFont;
        label.horizontalAlignment = Mirror(style.alignment);
        // The letters are already joined; font kerning would pull some of them out of place.
        label.fontFeatures = new List<OTL_FeatureTag>();
        label.isRightToLeftText = true;
        label.text = Shaped.ToString();
    }

    private static LabelStyle StyleOf(TMP_Text label)
    {
        if (Styles.TryGetValue(label, out LabelStyle style))
            return style;

        style = new LabelStyle { font = label.font, alignment = label.horizontalAlignment, features = new List<OTL_FeatureTag>(label.fontFeatures) };
        Styles[label] = style;
        return style;
    }

    private static HorizontalAlignmentOptions Mirror(HorizontalAlignmentOptions alignment)
    {
        switch (alignment)
        {
            case HorizontalAlignmentOptions.Left:
                return HorizontalAlignmentOptions.Right;
            case HorizontalAlignmentOptions.Right:
                return HorizontalAlignmentOptions.Left;
            default:
                return alignment;
        }
    }

    private static void Load()
    {
        if (loaded)
            return;

        // No Tour Director has configured the language (e.g. a scene without one): use Arabic.
        loaded = true;
        current = TourLanguage.Arabic;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetForPlayMode()
    {
        // Labels from the previous play session are gone; Changed listeners re-register themselves.
        Styles.Clear();
        Changed = null;
        loaded = false;
    }

    private struct LabelStyle
    {
        public TMP_FontAsset font;
        public HorizontalAlignmentOptions alignment;
        public List<OTL_FeatureTag> features;
    }
}
