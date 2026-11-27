using StarterAssets;
using UnityEngine;

// Pauses camera look while a world-space panel is open. The mouse stays unlocked.
public static class PlayerUIMode
{
    public static void SetGameplayInput(bool enabled)
    {
        var inputs = Object.FindObjectOfType<StarterAssetsInputs>();
        if (inputs != null)
        {
            inputs.cursorLocked = false;
            inputs.cursorInputForLook = enabled;
            if (!enabled)
            {
                inputs.LookInput(Vector2.zero);
                inputs.MoveInput(Vector2.zero);
            }
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        HandCursor.Apply();
    }
}
