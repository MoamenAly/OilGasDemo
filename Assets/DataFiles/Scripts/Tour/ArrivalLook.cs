using System.Reflection;
using StarterAssets;
using UnityEngine;

// Turns the first-person camera toward a point so the popup is in view.
[DisallowMultipleComponent]
[DefaultExecutionOrder(100)]
[AddComponentMenu("SimulXR/Arrival Look")]
public class ArrivalLook : MonoBehaviour
{
    public float duration = 0.85f;

    FirstPersonController controller;
    StarterAssetsInputs input;
    FieldInfo pitchField;
    Vector3 focus;
    float fromYaw;
    float fromPitch;
    float elapsed;
    bool active;

    public void LookAt(Vector3 worldPoint)
    {
        controller = GetComponent<FirstPersonController>();
        input = GetComponent<StarterAssetsInputs>();
        if (controller == null || controller.CinemachineCameraTarget == null) return;

        focus = worldPoint;
        fromYaw = transform.eulerAngles.y;
        fromPitch = SignedPitch(controller.CinemachineCameraTarget.transform.localEulerAngles.x);
        elapsed = 0f;
        active = true;

        if (input != null)
        {
            input.cursorInputForLook = false;
            input.LookInput(Vector2.zero);
        }
    }

    void LateUpdate()
    {
        if (!active || controller == null || controller.CinemachineCameraTarget == null) return;

        elapsed += Time.deltaTime;
        float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / Mathf.Max(0.05f, duration)));

        Vector3 eye = controller.CinemachineCameraTarget.transform.position;
        Vector3 direction = focus - eye;
        float yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        float flat = new Vector2(direction.x, direction.z).magnitude;
        float pitch = -Mathf.Atan2(direction.y, Mathf.Max(0.01f, flat)) * Mathf.Rad2Deg;
        pitch = Mathf.Clamp(pitch, controller.BottomClamp, controller.TopClamp);

        float currentYaw = Mathf.LerpAngle(fromYaw, yaw, k);
        float currentPitch = Mathf.Lerp(fromPitch, pitch, k);

        transform.rotation = Quaternion.Euler(0f, currentYaw, 0f);
        controller.CinemachineCameraTarget.transform.localRotation = Quaternion.Euler(currentPitch, 0f, 0f);
        SetPitch(currentPitch);

        if (input != null)
            input.LookInput(Vector2.zero);

        if (k < 1f) return;

        active = false;
        if (input != null)
            input.cursorInputForLook = true;
    }

    void SetPitch(float pitch)
    {
        if (pitchField == null)
            pitchField = typeof(FirstPersonController).GetField("_cinemachineTargetPitch", BindingFlags.Instance | BindingFlags.NonPublic);
        if (pitchField != null)
            pitchField.SetValue(controller, pitch);
    }

    static float SignedPitch(float pitch)
    {
        if (pitch > 180f) pitch -= 360f;
        return pitch;
    }
}
