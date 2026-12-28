using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using static UnityEngine.Rendering.DebugUI;

public class RedirectionZone : MonoBehaviour
{
    [SerializeField] private bool useKeyboardDebug = false;
    [SerializeField] private GameObject zone;
    [SerializeField] private float sizeAdjustStep = 0.1f;
    [SerializeField] private GameObject guideUI;

    [Header("Input")]
    [SerializeField] private Transform hand;
    [SerializeField] private InputActionProperty toggleButton;
    [SerializeField] private InputActionProperty stick;
    [SerializeField] private TeleportActivator teleportActivator;
    [SerializeField] private LocomotionProvider turnProvider;

    private float zoneAdjustTimer = 0.1f;
    private int currentScale = 0;
    private bool enableZoneAdjust = true;
    private float startScale = 0;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        guideUI.SetActive(false);
        zone.SetActive(false);
        enableZoneAdjust = true;
        startScale = zone.transform.localScale.x;
    }

    private void OnEnable()
    {
        toggleButton.action.performed += ActivateZone;
        toggleButton.action.canceled += DeactivateZone;
    }

    private void OnDisable()
    {
        toggleButton.action.performed -= ActivateZone;
        toggleButton.action.canceled -= DeactivateZone;
    }

    void ActivateZone(InputAction.CallbackContext ctx)
    {
        SwitchMode(true);
        //print($"RedirectionZone activated by {ctx.control.displayName}");
    }
    void DeactivateZone(InputAction.CallbackContext ctx)
    {
        SwitchMode(false);
        //print($"RedirectionZone deactivated by {ctx.control.displayName}");
    }

    // Only allow zone adjustment when the bow is not being held, to avoid accidental resizing during gameplay
    public void ToggleZoneAdjust(bool enable)
    {
        if (!enable) SwitchMode(false);
        enableZoneAdjust = enable;
    }

    void SwitchMode(bool zoneOn)
    {
        if (!enableZoneAdjust) return;
        zone.SetActive(zoneOn);
        guideUI.SetActive(zoneOn);
        teleportActivator.enabled = !zoneOn;
        turnProvider.enabled = !zoneOn;
    }

    // Update is called once per frame
    void Update()
    {
        //if (!isZoneVisible) return;

        UpdateTransform();
        UpdateZoneSize();
    }

    void UpdateTransform()
    {
        guideUI.transform.position = hand.position + 0.8f * hand.forward + 0.3f * hand.right;
        Vector3 rot = Quaternion.LookRotation(hand.forward, hand.up).eulerAngles;
        guideUI.transform.rotation = Quaternion.Euler(rot.x, rot.y, 0f);
    }

    void UpdateZoneSize()
    {
        zoneAdjustTimer += Time.deltaTime;

        if (useKeyboardDebug)
        {
            // Right mouse button held down
            if (!Keyboard.current.spaceKey.isPressed)
            {
                zone.SetActive(false);
            }
            else
            {
                zone.SetActive(true);

                if (zoneAdjustTimer >= 0.1f)
                {
                    if (Keyboard.current.wKey.isPressed) currentScale += 1;
                    if (Keyboard.current.sKey.isPressed) currentScale -= 1;
                }
            }
        }
        else
        {
            Vector2 stickDirection = stick.action.ReadValue<Vector2>();
            //print($"stickDirection: {stickDirection}, sqrMag: {stickDirection.sqrMagnitude}");
            if (stickDirection.sqrMagnitude > 0.45f) // 0.5 deadzone
            {
                if (zoneAdjustTimer >= 0.1f)
                {
                    if (stickDirection.y > 0f) currentScale += 1;
                    if (stickDirection.y < 0f) currentScale -= 1;
                }

                //print($"RedirectionZone currentScale: {currentScale}, timer: {zoneAdjustTimer}");
            }
        }

        if (zoneAdjustTimer >= 0.1f) ResizeZone(currentScale);
    }

    void ResizeZone(float scale)
    {
        float targetScale = Mathf.Round((startScale + scale * sizeAdjustStep) * 10f) / 10f;
        zone.transform.localScale = Vector3.one * targetScale;
        zoneAdjustTimer = 0f;
    }
}
