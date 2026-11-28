using StarterAssets;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Freezes Starter Assets look and move while the welcome panel and gate are playing.
/// The controller stays enabled so gravity still holds the player on the ground.
/// </summary>
public class PlayerLocomotionLock : MonoBehaviour
{
    private StarterAssetsInputs inputs;
    private PlayerInput playerInput;

    private void Awake()
    {
        inputs = GetComponent<StarterAssetsInputs>();
        playerInput = GetComponent<PlayerInput>();
        SetLocked(true);
    }

    public void SetLocked(bool locked)
    {
        if (playerInput != null)
            playerInput.enabled = !locked;

        if (inputs == null)
            return;

        inputs.move = Vector2.zero;
        inputs.look = Vector2.zero;
        inputs.jump = false;
        inputs.sprint = false;
        inputs.cursorLocked = !locked;
        inputs.cursorInputForLook = !locked;
    }
}
