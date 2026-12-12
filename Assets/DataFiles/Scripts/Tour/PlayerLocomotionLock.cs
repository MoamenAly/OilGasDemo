using StarterAssets;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Controls what the Starter Assets player may do during the tour.
/// SetLocked freezes looking and walking (welcome panel and gate).
/// SetMovementLocked stops walking and jumping only, so the player can still look around (at each stop).
/// The controller stays enabled so gravity still holds the player on the ground.
/// </summary>
public class PlayerLocomotionLock : MonoBehaviour
{
    private static readonly string[] MovementActions = { "Move", "Jump", "Sprint" };

    private StarterAssetsInputs inputs;
    private PlayerInput playerInput;
    private bool movementLocked;

    public bool MovementLocked => movementLocked;

    private void Awake()
    {
        inputs = GetComponent<StarterAssetsInputs>();
        playerInput = GetComponent<PlayerInput>();
        SetLocked(true);
    }

    private void Update()
    {
        // A key held down before the lock started must not keep the player walking.
        if (movementLocked)
            ClearMovement();
    }

    public void SetLocked(bool locked)
    {
        if (playerInput != null)
            playerInput.enabled = !locked;

        if (inputs == null)
            return;

        ClearMovement();
        inputs.look = Vector2.zero;
        inputs.cursorLocked = !locked;
        inputs.cursorInputForLook = !locked;

        if (!locked)
            ApplyMovementLock();
    }

    public void SetMovementLocked(bool locked)
    {
        movementLocked = locked;
        ApplyMovementLock();
        if (locked)
            ClearMovement();
    }

    private void ApplyMovementLock()
    {
        if (playerInput == null || !playerInput.enabled || playerInput.actions == null)
            return;

        foreach (string actionName in MovementActions)
        {
            InputAction action = playerInput.actions.FindAction(actionName);
            if (action == null)
                continue;

            if (movementLocked)
                action.Disable();
            else
                action.Enable();
        }
    }

    private void ClearMovement()
    {
        if (inputs == null)
            return;

        inputs.move = Vector2.zero;
        inputs.jump = false;
        inputs.sprint = false;
    }
}
