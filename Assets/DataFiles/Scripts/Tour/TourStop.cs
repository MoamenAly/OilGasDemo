using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

[Serializable]
public class TourTooltip
{
    [TextArea(2, 4)]
    public string text;

    public AudioClip narration;

    public float delay = 1.5f;

    [HideInInspector]
    public float charactersPerSecond = 30f;
}

[Serializable]
public class TourPart
{
    public string partName = "Part";
    public Transform target;
    public float reachDistance = 3f;

    [FormerlySerializedAs("subtitles")]
    public List<TourTooltip> tooltips = new List<TourTooltip>();
}

/// <summary>
/// Optional component on a part object. The tour reads the list on Tour Director.
/// </summary>
public class TourStop : MonoBehaviour
{
    public string partName = "Part";
    public float reachDistance = 3f;
    public List<TourTooltip> tooltips = new List<TourTooltip>();
}
