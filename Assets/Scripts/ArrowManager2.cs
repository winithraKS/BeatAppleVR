using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public enum AssistMode
{
    None, RayRedirect, TrajectoryBend, HitboxExpand
}

public class ArrowManager2 : MonoBehaviour, IRadialChoice
{
    [SerializeField] private InputActionProperty rayToggleButton;
    [SerializeField] private AudioClip releaseWArrow;
    [SerializeField] private AudioClip clickSound;
    [SerializeField] private GameObject target;

    [Header("Ballistics Settings")]
    [Tooltip("minimum pull percent to show ray")]
    public float minPullPercent = 0.3f; // Minimum draw ratio required to fire a shot
    [SerializeField] private float minLaunchSpeed = 5f;    // Launch speed right at the minimum draw threshold (m/s)
    [SerializeField] private float maxLaunchSpeed = 35f;   // Launch speed at full draw (m/s)

    [Header("Ray Settings")]
    [SerializeField] private Transform arrowTip;
    [SerializeField] private LineRenderer raycastLine;
    private float maxAimDistance = 20f;

    [Header("Ray Settings: Trajectory")]
    [SerializeField] private float launchSpeed = 20f;
    [SerializeField] private int maxPoints = 50;
    [SerializeField] private float timeStep = 0.04f;

    private Rigidbody rb;
    private ArrowMathCalculator arrowRay;
    private bool enableRay = false;

    [Header("4 Techniques for Aim Assist")]
    [SerializeField] private LineRenderer noAssistLine;
    [SerializeField] private LineRenderer rayRedirectLine;
    [SerializeField] private LineRenderer trajectoryBendLine;
    private Vector3[] pointsBufferNoAssist;
    private Vector3[] pointsBufferRayRedirect;
    private Vector3[] pointsBufferTrajectoryBend;
    public AssistMode assistMode = AssistMode.None;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        rb = GetComponent<Rigidbody>();
        arrowRay = GetComponent<ArrowMathCalculator>();
        DrawStraightAim(arrowTip.position, transform.forward);
        pointsBufferNoAssist = new Vector3[maxPoints];
        pointsBufferRayRedirect = new Vector3[maxPoints];
        DrawNoAssistLine(launchSpeed);
        DrawRayRedirectLine(launchSpeed);
    }

    void ToggleRay(InputAction.CallbackContext context)
    {
        enableRay = !enableRay;
        Debug.Log($"enableRay: {!enableRay} -> {enableRay}");
        //PlayDebugSound();
        if (clickSound != null) AudioSource.PlayClipAtPoint(clickSound, transform.position);
    }

    private void OnEnable() { if (rayToggleButton != null) rayToggleButton.action.performed += ToggleRay; }
    private void OnDisable() { if (rayToggleButton != null) rayToggleButton.action.performed -= ToggleRay; }


    public void DrawArrowRay(float pullPercent)
    {
        if (!enableRay)
        {
            HideRay();
            return;
        }

        float spd = GetArrowSpeed(pullPercent);

        DrawStraightAim(arrowTip.position, transform.forward);
        DrawNoAssistLine(spd);
        DrawRayRedirectLine(spd);
    }

    public void ShootArrow(float pullPercent, float triggerReleaseDelay)
    {
        Debug.Log($"Shoot! triggerReleaseDelay: {triggerReleaseDelay}");
        if (triggerReleaseDelay > 0) gameObject.SetActive(true);
        if (!gameObject.activeSelf) return;
        if (releaseWArrow != null) AudioSource.PlayClipAtPoint(releaseWArrow, transform.position);
        if (rb != null)
        {
            // Enable physics for flight
            rb.isKinematic = false;

            // Calculate launch speed proportional to the distance between the two hands
            float speed = GetArrowSpeed(pullPercent);
            Debug.Log($"arrow speed {speed}");

            // Propel the arrow forward
            rb.linearVelocity = transform.forward * speed;
            if (raycastLine != null) StartCoroutine(Fadeline(raycastLine, pullPercent));
            if (noAssistLine != null) StartCoroutine(Fadeline(noAssistLine, pullPercent));
            if (rayRedirectLine != null) StartCoroutine(Fadeline(rayRedirectLine, pullPercent));
        }
    }

    private void DrawStraightAim(Vector3 origin, Vector3 direction)
    {
        if (raycastLine == null) return;
        raycastLine.enabled = true;
        SetLineAlpha(raycastLine, 1f);

        raycastLine.positionCount = 2;
        raycastLine.SetPosition(0, origin);
        raycastLine.SetPosition(1, origin + direction * maxAimDistance);
    }

    public void DrawNoAssistLine(float speed)
    {
        if (noAssistLine == null) return;
        noAssistLine.enabled = true;
        SetLineAlpha(noAssistLine, 1f);

        AddPointsToLine(noAssistLine, transform.forward * speed, pointsBufferNoAssist);
    }

    public Vector3 DrawRayRedirectLine(float speed)
    {
        if (rayRedirectLine == null || target == null) return transform.forward * speed;

        rayRedirectLine.enabled = true;
        SetLineAlpha(rayRedirectLine, 1f);
        Vector3 targetDir = (target.transform.position - transform.position).normalized;

        // bend the arrow's direction slightly towards the target
        float bendAngleDeg = 3f;

        Vector3 bentDir = Vector3.RotateTowards(transform.forward.normalized, targetDir, bendAngleDeg * Mathf.Deg2Rad, 0f);
        Vector3 initialVelocity = bentDir.normalized * speed;
        AddPointsToLine(rayRedirectLine, initialVelocity, pointsBufferRayRedirect);

        return initialVelocity;
    }

    void AddPointsToLine(LineRenderer lr, Vector3 initialVelocity, Vector3[] pointsBuffer)
    {
        int validPoints = 0;

        for (int i = 0; i < maxPoints; i++)
        {
            float t = i * timeStep;
            // s_new = s + ut + (1/2)gt^2
            Vector3 currentPoint = arrowTip.position + (initialVelocity * t) + (0.5f * t * t * Physics.gravity);

            pointsBuffer[validPoints++] = currentPoint;
        }

        lr.positionCount = validPoints;
        lr.SetPositions(pointsBuffer);
    }

    float GetArrowSpeed(float pullPercent)
    {
        if (pullPercent < minPullPercent) return 0f;
        return Mathf.Lerp(minLaunchSpeed, maxLaunchSpeed, pullPercent);
    }

    private void FixedUpdate()
    {
        // Rotate the arrow tip to follow its parabolic flight trajectory while airborne
        if (rb != null && !rb.isKinematic && rb.linearVelocity.sqrMagnitude > 0.1f)
        {
            transform.rotation = Quaternion.LookRotation(rb.linearVelocity);
        }
    }

    public void HideRay()
    {
        if (raycastLine != null) raycastLine.enabled = false;
        if (noAssistLine != null) noAssistLine.enabled = false;
        if (rayRedirectLine != null) rayRedirectLine.enabled = false;
    }

    private IEnumerator Fadeline(LineRenderer lr, float pullPercent)
    {
        float elapsed = 0f;
        float from = lr.startColor.a;

        // the more pull, the more time
        float fadeDuration = Mathf.Lerp(1f, 2f, pullPercent);

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);
            float alpha = Mathf.Lerp(from, 0f, t);

            SetLineAlpha(lr, alpha);
            yield return null;
        }

        lr.enabled = false;
        SetLineAlpha(lr, 1f);
    }

    void SetLineAlpha(LineRenderer lr, float alpha)
    {
        Color c = lr.startColor;
        c.a = alpha;
        lr.startColor = lr.endColor = c;
    }

    void OnCollisionEnter(Collision collision)
    {
        //if (collision.gameObject.CompareTag("Target"))
        //{
        //    Debug.Log($"Arrow hit target: {collision.gameObject.name}");
        //    // Optionally, you can add logic here to handle what happens when the arrow hits the target
        //}

        rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; rb.isKinematic = true;
    }

    public void SelectChoice(int choice)
    {
        print($"{gameObject.name} receive choice {choice}");

        //ChangeArrowColor(choice);
        SwitchTargetDistance(choice);
        //SwitchAssistMode(choice);
    }

    void SwitchAssistMode(int choice)
    {
        assistMode = choice switch
        {
            0 => AssistMode.None,
            1 => AssistMode.RayRedirect,
            2 => AssistMode.TrajectoryBend,
            3 => AssistMode.HitboxExpand,
            _ => assistMode // Default: keep current mode if choice is out of range
        };
    }

    void SwitchTargetDistance(int choice)
    {
        if (target == null) return;

        Vector3 origPos = target.transform.position;

        int newZ = choice switch
        {
            0 => 12,
            1 => 15,
            2 => 18,
            _ => (int) origPos.z,
        };

        target.transform.position = new(origPos.x, origPos.y, newZ);
    }

    void ChangeArrowColor(int choice)
    {
        MeshRenderer renderer = GetComponentInChildren<MeshRenderer>();
        if (renderer == null || renderer.material == null)
        {
            Debug.Log($"no renderer or material in {gameObject.name}");
            return;
        }

        renderer.material.color = choice switch
        {
            0 => Color.red,
            1 => Color.green,
            2 => Color.blue,
            3 => Color.purple,
            -1 => Color.white,
            _ => renderer.material.color // Default: keep current color if choice is out of range
        };
    }
}
