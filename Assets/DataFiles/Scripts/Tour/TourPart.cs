using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>How the guide arrow joins its path points.</summary>
public enum TourPathStyle
{
    [Tooltip("A smooth curve through the points.")]
    Curve,
    [Tooltip("Straight lines from point to point.")]
    Linear
}

/// <summary>One explanation line in English and Arabic: the text on screen and the voice that reads it.</summary>
[Serializable]
public class TourSubtitle
{
    [Tooltip("English text.")]
    [TextArea(2, 4)]
    public string text;

    [Tooltip("English narration.")]
    public AudioClip narration;

    [Tooltip("Arabic text. Leave empty to show the English text.")]
    [TextArea(2, 4)]
    public string arabicText;

    [Tooltip("Arabic narration.")]
    public AudioClip arabicNarration;

    [Tooltip("Extra seconds on screen after the narration (or the reading time) ends.")]
    public float extraDelay = 0.5f;
}

/// <summary>A stop on the tour: where to walk, what is explained, and which tooltips appear.</summary>
[Serializable]
public class TourPart
{
    public string partName = "Part";

    [Tooltip("Where the guide arrow leads.")]
    public Transform target;

    public float reachDistance = 3f;

    [Tooltip("Curve = smooth bends through the path points. Linear = straight lines between them.")]
    public TourPathStyle pathStyle = TourPathStyle.Curve;

    [Tooltip("Width of the guide arrow for this part, in metres. 0 uses the width set on the guide arrow.")]
    [Min(0f)]
    public float pathWidth;

    [Tooltip("Optional corners the guide arrow passes through on the way to the target. Add a Tour Path Point component to steer the arrow with the point's rotation.")]
    public List<Transform> pathPoints = new List<Transform>();

    [Tooltip("Explanation lines, played first and in order.")]
    public List<TourSubtitle> subtitles = new List<TourSubtitle>();

    [Tooltip("Scene tooltips, shown one by one after the subtitles.")]
    public List<TourTooltip> tooltips = new List<TourTooltip>();

    [Tooltip("Seconds between one tooltip and the next.")]
    public float tooltipGap = 1.5f;

    [Tooltip("Optional kiosk hologram shown after the subtitles instead of the tooltips. The tour waits here until its button is pressed, which opens the gate. While any part has one, the gate stays shut after the welcome screen.")]
    public KioskHologram gatePanel;
}
