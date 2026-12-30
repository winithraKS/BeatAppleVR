using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public enum AssistMode
{
    None, RayRedirect, TrajectoryBend, HitboxExpand
}

public class ArrowManager2 : MonoBehaviour, IRadialChoice
{
    [SerializeField] private GameObject target;

    [Header("Ballistics Settings")]
    [Tooltip("minimum pull percent to show ray")]
    public float minPullPercent = 0.3f; // Minimum draw ratio required to fire a shot
    [SerializeField] private Vector2 arrowSpdRange = new Vector2(5f, 35f); // Range of arrow speeds based on draw ratio (m/s)

    [Header("Ray Settings")]
    [SerializeField] private Transform arrowTip;
    [SerializeField] private LineRenderer raycastLine;
    private float maxAimDistance = 20f;
    [SerializeField] private float launchSpeed = 20f;
    [SerializeField] private int maxPoints = 50;
    [SerializeField] private float timeStep = 0.04f;

    private Rigidbody rb;
    private ArrowMathCalculator arrowMath;
    private TrajectoryPreviewToggle rayToggle;

    [Header("4 Techniques for Aim Assist")]
    [SerializeField] private float turnRateDegPerSec = 10;

    [Header("Line Renderer")]
    [SerializeField] private LineRenderer noAssistLine;
    [SerializeField] private LineRenderer rayRedirectLine;
    [SerializeField] private LineRenderer trajectoryBendLine;
    private Vector3[] pointsBufferNoAssist;
    private Vector3[] pointsBufferRayRedirect;
    private Vector3[] pointsBufferTrajectoryBend;
    private LineRenderer[] allLine;

    [Header("UI Guide")]
    public AssistMode assistMode = AssistMode.None;
    [SerializeField] private TMP_Text currentModeText;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        rb = GetComponent<Rigidbody>();
        arrowMath = GetComponent<ArrowMathCalculator>();
        rayToggle = GetComponent<TrajectoryPreviewToggle>();
        DrawRayCast(arrowTip.position, transform.forward);

        // Initialize
        allLine = new LineRenderer[] {noAssistLine, rayRedirectLine,  trajectoryBendLine};
        pointsBufferNoAssist = new Vector3[maxPoints];
        pointsBufferRayRedirect = new Vector3[maxPoints];
        pointsBufferTrajectoryBend = new Vector3[maxPoints];
        DrawNoAssistLine(launchSpeed);
        DrawRayRedirectLine(launchSpeed);
        DrawTrajectoryBendLine(launchSpeed);
        
    }


    public void DrawArrowRay(float pullPercent)
    {
        if (!rayToggle.enableRay)
        {
            HideRay();
            return;
        }

        float spd = GetArrowSpeed(pullPercent);

        DrawRayCast(arrowTip.position, transform.forward);
        DrawNoAssistLine(spd);
        DrawRayRedirectLine(spd);
        DrawTrajectoryBendLine(spd);
    }

    public void ShootArrow(float pullPercent, float triggerReleaseDelay)
    {
        Debug.Log($"Shoot! triggerReleaseDelay: {triggerReleaseDelay}");
        if (triggerReleaseDelay > 0) gameObject.SetActive(true);
        if (!gameObject.activeSelf) return;
        if (rayToggle != null) rayToggle.PlayArrowReleaseSound();
        if (rb != null)
        {
            // Enable physics for flight
            rb.isKinematic = false;

            // Calculate launch speed proportional to the distance between the two hands
            float speed = GetArrowSpeed(pullPercent);
            Debug.Log($"arrow speed {speed}");

            // Propel the arrow forward
            if (assistMode==AssistMode.RayRedirect) rb.linearVelocity = arrowMath.GetNewVelocityForRayRedirection(transform.forward * speed, arrowTip.position);
            else rb.linearVelocity = transform.forward * speed;
            if (raycastLine != null) StartCoroutine(Fadeline(raycastLine));
            if (noAssistLine != null) StartCoroutine(Fadeline(noAssistLine));
            if (rayRedirectLine != null) StartCoroutine(Fadeline(rayRedirectLine));
            if (trajectoryBendLine != null) StartCoroutine(Fadeline(trajectoryBendLine));
        }
    }

    private void DrawRayCast(Vector3 origin, Vector3 direction)
    {
        if (raycastLine == null) return;
        raycastLine.enabled = true;
        SetLineAlpha(raycastLine, 0.5f);

        raycastLine.positionCount = 2;
        raycastLine.SetPosition(0, origin);
        raycastLine.SetPosition(1, origin + direction * maxAimDistance);
    }

    public void DrawNoAssistLine(float speed)
    {
        if (noAssistLine == null) return;
        noAssistLine.enabled = true;
        SetLineAlpha(noAssistLine, assistMode==AssistMode.None? 1f: 0.5f);

        AddPointsToLine(noAssistLine, transform.forward * speed, pointsBufferNoAssist);
    }

    public void DrawRayRedirectLine(float speed)
    {
        if (rayRedirectLine == null || target == null) return;

        rayRedirectLine.enabled = true;
        SetLineAlpha(rayRedirectLine, assistMode==AssistMode.RayRedirect? 1f: 0.5f);

        // Use the arrowMath to calculate the adjusted velocity needed to hit the target's edge if the arrow is within the assist area
        Vector3 initialVelocity = arrowMath.GetNewVelocityForRayRedirection(transform.forward * speed, arrowTip.position);

        AddPointsToLine(rayRedirectLine, initialVelocity, pointsBufferRayRedirect);
    }

    public void DrawTrajectoryBendLine(float speed)
    {
        trajectoryBendLine.enabled = true;
        SetLineAlpha(trajectoryBendLine, assistMode==AssistMode.TrajectoryBend? 1f: 0.5f);

        AddPointsToLine(trajectoryBendLine, transform.forward * speed, pointsBufferTrajectoryBend, true);
    }

    void AddPointsToLine(LineRenderer lr, Vector3 initialVelocity, Vector3[] pointsBuffer, bool isTrajectoryBending = false)
    {
        int validPoints = 0;

        // For Trajecoty Bending Simulation
        Vector3 currentVel = initialVelocity;
        Vector3 currentPos = arrowTip.position;
        for (int i = 0; i < maxPoints; i++)
        {
            float t = i * timeStep;
            Vector3 currentPoint;

            // For Trajectory Bending
            if (isTrajectoryBending)
            {
                // Store current position first so i = 0 starts at arrowTip.position
                currentPoint = currentPos;

                // Gradually bend toward edge hit velocity and stop once past the target
                Vector3 edgeVel = arrowMath.VelocityNeededToHitEdge(currentVel, currentPos).Item3;
                float maxStepRad = turnRateDegPerSec * Mathf.Deg2Rad * timeStep;
                currentVel = Vector3.RotateTowards(currentVel, edgeVel, maxStepRad, 0f);

                // Advance simulation step (gravity + position)
                currentVel += Physics.gravity * timeStep;
                currentPos += currentVel * timeStep;
            }
            // For No Assist and Ray Redirection
            else
            {
                // Standard projectile motion: s_new = s + ut + (1/2)gt^2
                currentPoint = arrowTip.position + (initialVelocity * t) + (0.5f * t * t * Physics.gravity);
            }

            pointsBuffer[validPoints++] = currentPoint;
        }

        lr.positionCount = validPoints;
        lr.SetPositions(pointsBuffer);
    }

    // arrow speed is proportional to the pull percent, with a minimum threshold (m/s)
    float GetArrowSpeed(float pullPercent)
    {
        if (pullPercent < minPullPercent) return 0f;
        return Mathf.Lerp(arrowSpdRange.x, arrowSpdRange.y, pullPercent);
    }

    private void FixedUpdate()
    {
        if (rb == null || rb.isKinematic || rb.linearVelocity.sqrMagnitude <= 0.1) return;

        if (assistMode==AssistMode.TrajectoryBend)
        {
            Vector3 edgeHitVelocity = arrowMath.VelocityNeededToHitEdge(rb.linearVelocity, arrowTip.position).Item3;
            Vector3 newVelocity = Vector3.RotateTowards(rb.linearVelocity, edgeHitVelocity, turnRateDegPerSec * Mathf.Deg2Rad * Time.fixedDeltaTime, 0f);

            rb.linearVelocity = newVelocity;
        }

        // Rotate the arrow tip to follow its parabolic flight trajectory while airborne
        transform.rotation = Quaternion.LookRotation(rb.linearVelocity);
    }

    public void HideRay()
    {
        if (raycastLine != null) raycastLine.enabled = false;
        if (noAssistLine != null) noAssistLine.enabled = false;
        if (rayRedirectLine != null) rayRedirectLine.enabled = false;
        if (trajectoryBendLine != null) trajectoryBendLine.enabled = false;
    }

    private IEnumerator Fadeline(LineRenderer lr)
    {
        float elapsed = 0f;
        float from = lr.startColor.a;

        while (elapsed < 2f)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / 2f);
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

    public void SelectChoice(int choice)
    {
        print($"{gameObject.name} receive choice {choice}");

        assistMode = choice switch
        {
            0 => AssistMode.None,
            1 => AssistMode.RayRedirect,
            2 => AssistMode.TrajectoryBend,
            //3 => AssistMode.HitboxExpand,
            _ => assistMode // Default: keep current mode if choice is out of range
        };

        currentModeText.text = assistMode.ToString();
    }

    public void CustomizeChoice(GameObject[] choiceArray)
    {
        for (int i = 0; i < choiceArray.Length; i++)
        {
            Image img = choiceArray[i].GetComponent<Image>();
            if (i < allLine.Length)
            {
                Color c = allLine[i].startColor;
                c.a = 1f;
                img.color = c;
                //Debug.Log($"Set choice color to {allLine[i].startColor}");
            }
            else img.color = Color.white;
        }
    }
}
