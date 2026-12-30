using UnityEngine;
using UnityEngine.InputSystem;

public class TrajectoryPreviewToggle : MonoBehaviour
{
    public bool enableRay = false;
    [SerializeField] private InputActionProperty rayToggleButton;
    [SerializeField] private AudioClip releaseWArrow;
    [SerializeField] private AudioClip clickSound;
    void ToggleRay(InputAction.CallbackContext context)
    {
        enableRay = !enableRay;
        Debug.Log($"enableRay: {!enableRay} -> {enableRay}");
        //PlayDebugSound();
        if (clickSound != null) AudioSource.PlayClipAtPoint(clickSound, transform.position);
    }

    private void OnEnable() { if (rayToggleButton != null) rayToggleButton.action.performed += ToggleRay; }
    private void OnDisable() { if (rayToggleButton != null) rayToggleButton.action.performed -= ToggleRay; }

    public void PlayArrowReleaseSound()
    {
        if (releaseWArrow != null) AudioSource.PlayClipAtPoint(releaseWArrow, transform.position);
    }
}
