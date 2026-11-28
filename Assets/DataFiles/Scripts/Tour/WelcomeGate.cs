using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shows the custom cursor on the welcome panel and starts the gate after Enter or Return.
/// </summary>
public class WelcomeGate : MonoBehaviour
{
    [SerializeField] private Texture2D cursorTexture;
    [SerializeField] private Vector2 cursorHotspot;
    [SerializeField] private Button enterButton;
    [SerializeField] private GameObject welcomeRoot;
    [SerializeField] private AudioClip clickClip;
    [SerializeField] private PlayerLocomotionLock locomotion;

    public event Action Entered;

    private bool consumed;

    private void Awake()
    {
        if (locomotion != null)
            locomotion.SetLocked(true);

        ShowCursor();
        if (enterButton != null)
            enterButton.onClick.AddListener(Confirm);
    }

    private void OnDestroy()
    {
        if (enterButton != null)
            enterButton.onClick.RemoveListener(Confirm);
    }

    private void Update()
    {
        if (consumed)
            return;

        ShowCursor();
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            Confirm();
    }

    public void Confirm()
    {
        if (consumed)
            return;

        consumed = true;
        if (clickClip != null)
        {
            Vector3 position = Camera.main != null ? Camera.main.transform.position : transform.position;
            AudioSource.PlayClipAtPoint(clickClip, position);
        }

        if (welcomeRoot != null)
            welcomeRoot.SetActive(false);

        Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
        Entered?.Invoke();
    }

    private void ShowCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (cursorTexture != null)
            Cursor.SetCursor(cursorTexture, cursorHotspot, CursorMode.Auto);
    }
}
