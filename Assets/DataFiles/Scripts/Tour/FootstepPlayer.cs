using StarterAssets;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class FootstepPlayer : MonoBehaviour
{
    [SerializeField] private FirstPersonController controller;
    [SerializeField] private CharacterController character;
    [SerializeField] private AudioClip[] footsteps;
    [SerializeField] private float stepInterval = 0.5f;
    [SerializeField] private float minSpeed = 0.2f;

    private AudioSource source;
    private float timer;

    private void Awake()
    {
        if (controller == null)
            controller = GetComponent<FirstPersonController>();
        if (character == null)
            character = GetComponent<CharacterController>();

        source = GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
    }

    private void Update()
    {
        if (controller == null || character == null || !controller.Grounded)
            return;
        if (footsteps == null || footsteps.Length == 0)
            return;

        Vector3 horizontal = character.velocity;
        horizontal.y = 0f;
        float speed = horizontal.magnitude;
        if (speed < minSpeed)
        {
            timer = 0f;
            return;
        }

        float interval = stepInterval * (4f / Mathf.Max(speed, 0.1f));
        timer += Time.deltaTime;
        if (timer < interval)
            return;

        timer = 0f;
        AudioClip clip = footsteps[Random.Range(0, footsteps.Length)];
        if (clip != null)
            source.PlayOneShot(clip);
    }
}
