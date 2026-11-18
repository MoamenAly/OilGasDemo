using StarterAssets;
using UnityEngine;

// Releases the mouse and pauses camera look while a world-space panel is open.
public static class PlayerUIMode
{
    public static void SetGameplayInput(bool enabled)
    {
        var inputs = Object.FindObjectOfType<StarterAssetsInputs>();
        if (inputs != null)
        {
            inputs.cursorLocked = enabled;
            inputs.cursorInputForLook = enabled;
            if (!enabled)
            {
                inputs.LookInput(Vector2.zero);
                inputs.MoveInput(Vector2.zero);
            }
        }

        Cursor.lockState = enabled ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !enabled;
        if (!enabled)
            HandCursor.Apply();
    }
}
