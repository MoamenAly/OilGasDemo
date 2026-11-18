using System.Collections.Generic;
using UnityEngine;

// Plays a footstep while the player is moving on the ground.
[DisallowMultipleComponent]
[AddComponentMenu("SimulXR/Walk Sounds")]
public class WalkSounds : MonoBehaviour
{
    public AudioClip[] clips;
    public float stride = 1.65f;
    [Range(0f, 1f)] public float volume = 0.45f;

    CharacterController body;
    AudioSource source;
    float distance;
    float groundedUntil;
    int lastClip = -1;

    public static void Ensure(GameObject player)
    {
        if (player == null) return;
        var sounds = player.GetComponent<WalkSounds>();
        if (sounds == null)
            sounds = player.AddComponent<WalkSounds>();
        sounds.LoadDefaultClips();
    }

    void LoadDefaultClips()
    {
        if (clips != null && clips.Length > 0) return;
#if UNITY_EDITOR
        var found = new List<AudioClip>();
        for (int i = 1; i <= 10; i++)
        {
            string path = "Assets/Starter Assets/Runtime/ThirdPersonController/Character/Sfx/Player_Footstep_" + i.ToString("00") + ".wav";
            var clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip != null)
                found.Add(clip);
        }
        clips = found.ToArray();
#endif
    }

    void Awake()
    {
        body = GetComponent<CharacterController>();
        LoadDefaultClips();
    }

    void Update()
    {
        if (body == null || clips == null || clips.Length == 0) return;

        if (body.isGrounded)
            groundedUntil = Time.time + 0.15f;

        Vector3 velocity = body.velocity;
        velocity.y = 0f;
        if (Time.time > groundedUntil || velocity.magnitude < 0.6f)
        {
            distance = 0f;
            return;
        }

        distance += velocity.magnitude * Time.deltaTime;
        if (distance < stride) return;
        distance = 0f;
        PlayStep();
    }

    void PlayStep()
    {
        if (source == null)
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
        }

        int index = Random.Range(0, clips.Length);
        if (clips.Length > 1 && index == lastClip)
            index = (index + 1) % clips.Length;
        lastClip = index;
        source.PlayOneShot(clips[index], volume);
    }
}
