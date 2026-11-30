using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>One explanation line: the text on screen and the voice that reads it.</summary>
[Serializable]
public class TourSubtitle
{
    [TextArea(2, 4)]
    public string text;

    public AudioClip narration;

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

    [Tooltip("Optional corners the guide arrow passes through on the way to the target.")]
    public List<Transform> pathPoints = new List<Transform>();

    [Tooltip("Explanation lines, played first and in order.")]
    public List<TourSubtitle> subtitles = new List<TourSubtitle>();

    [Tooltip("Scene tooltips, shown one by one after the subtitles.")]
    public List<TourTooltip> tooltips = new List<TourTooltip>();

    [Tooltip("Seconds between one tooltip and the next.")]
    public float tooltipGap = 1.5f;
}
