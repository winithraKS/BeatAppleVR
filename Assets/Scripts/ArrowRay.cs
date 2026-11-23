using UnityEngine;
using UnityEngine.InputSystem;

public class ArrowRay : MonoBehaviour
{
    public bool enableRay = false;
    [SerializeField] private InputActionProperty rayToggleButton;

    [Header("DebugSound")]
    [SerializeField] private AudioClip rayOn;
    [SerializeField] private AudioClip rayOff;

    void ToggleRay(InputAction.CallbackContext context)
    {
        enableRay = !enableRay;
        Debug.Log($"enableRay: {!enableRay} -> {enableRay}");
        if (enableRay && rayOn != null)
        {
            AudioSource.PlayClipAtPoint(rayOn, transform.position);
        }
        else if (!enableRay && rayOff != null)
        {
            AudioSource.PlayClipAtPoint(rayOff, transform.position);
        }
    }

    private void OnEnable() { if (rayToggleButton != null) rayToggleButton.action.performed += ToggleRay; }
    private void OnDisable() { if (rayToggleButton != null) rayToggleButton.action.performed -= ToggleRay; }
}
