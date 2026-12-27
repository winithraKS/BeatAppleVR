using System;
using Unity.VisualScripting;
using UnityEditor.PackageManager.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEditor.ShaderGraph.Internal.KeywordDependentCollection;

public class ArrowMathCalculator : MonoBehaviour
{
    [SerializeField] private Transform arrowTip; // Represent the arrow position
    [SerializeField] private Transform target; // Spherical target for the arrow to hit
    [SerializeField] private GameObject assistArea; // Visual representation of the assist area (e.g., a sphere around the target)

    public Vector3 GetNewVelocityForBulletMagnetism(Vector3 originalVelocity)
    {
        // if it's already hitting the target, no need to adjust
        // if not hitting the target, check if it's in the assist area, if yes, adjust the velocity to hit the edge of the target
        var (isInAssistArea, isHittingTarget, newVelocity) = BulletMagnetismCalculation(originalVelocity);
        return newVelocity;

        // 4 cases:
        // 1. The arrow is already hitting the target: return originalVelocity (true, true, originalVelocity)
        // 2. The arrow is in the assist area but not hitting the target: return newVelocity to hit the edge of the target (true, false, newVelocity)
        // 3. The arrow is possible to hit the target from this point with this speed but not in the assist area: return originalVelocity (false, false, originalVelocity)
        // 4. The arrow is NOT POSSIBLE to hit the target from this point with this speed: return originalVelocity (false, true, originalVelocity)

        // note for case 4: normally, there should no case return (false, true). But we still return (false, true) for the impossible case to seperate it from case 3.
        // The difference between case 3 and case 4 is that in case 3, the arrow can still hit the target if it was aimed correctly, while in case 4, it's impossible to hit the target with this speed and position.

        // impossible case: the arrow is too slow to reach the target, or the target is too far away, or the target is too high for the arrow to reach with this speed. In this case, we don't want to adjust the velocity because it won't help.
    }

    // ( whether the arrow is in the assist area, whether the arrow is already hitting the target, the new velocity to hit the edge of the target)
    // example: (true, false, newVelocity) means the arrow is in the assist area but not hitting the target, and we return a new velocity to hit the edge of the target.
    (bool, bool, Vector3) BulletMagnetismCalculation(Vector3 originalVelocity)
    {
        Vector3 directionToTarget = target.position - arrowTip.position;
        float distance = directionToTarget.magnitude;

        // 1. Calculate the velocity needed to hit the center of the target
        var (isPossibleToHitTarget, centerHitVelocity) = VelocityNeededToHitCenter(arrowTip.position, originalVelocity, directionToTarget);
        if (!isPossibleToHitTarget) return (false, true, originalVelocity); // No valid trajectory to hit the target with the given speed

        float angleDifference = Vector3.Angle(originalVelocity, centerHitVelocity);

        // 2. Calculate the angular radius of the target and assist area
        float targetRadius = target.transform.localScale.x / 2f;
        float targetAngularRadius = Mathf.Asin(Mathf.Clamp01(targetRadius / Mathf.Max(distance, 0.001f))) * Mathf.Rad2Deg;

        float assistRadius = assistArea.transform.localScale.x / 2f;
        float assistAngularRadius = Mathf.Asin(Mathf.Clamp01(assistRadius / Mathf.Max(distance, 0.001f))) * Mathf.Rad2Deg;

        // 3. The arrow is considered to be in the assist area if the angle difference is less than or equal to the assist area's angular radius.
        bool isInAssistArea = angleDifference <= assistAngularRadius;
        if (!isInAssistArea) return (false, false, originalVelocity);

        // 4. Rotate originalVelocity to hit the edge of the target
        float rotateAngleRad = (angleDifference - targetAngularRadius) * Mathf.Deg2Rad;
        Vector3 edgeHitVelocity = Vector3.RotateTowards(originalVelocity, centerHitVelocity, rotateAngleRad, 0f);

        // 5. If the arrow is within the target's angular radius, don't adjust the velocity; otherwise, rotate to hit the edge of the target.
        Vector3 finalVelocity = angleDifference <= targetAngularRadius ? originalVelocity : edgeHitVelocity;
        return (true, angleDifference <= targetAngularRadius, finalVelocity);
    }

    // Whether it's possible to hit the target with the given speed and the velocity needed to hit the center of the target
    // if possible, return the velocity needed to hit the center of the target
    (bool, Vector3) VelocityNeededToHitCenter(Vector3 arrowPosition, Vector3 originalVelocity, Vector3 distanceToTarget)
    {
        // 1. Calculate the projectile motion equation parameters, in 2D, xz plane is horizontal, y is vertical
        float g = Mathf.Abs(Physics.gravity.y);

        Vector3 horizontal = new(distanceToTarget.x, 0f, distanceToTarget.z);
        float x = horizontal.magnitude;
        float y = distanceToTarget.y;
        float v = originalVelocity.magnitude;

        // 2. Check if the target is reachable with the given speed using the projectile motion equation
        float distance = Mathf.Sqrt(x * x + y * y);
        if (v * v < g * (y + distance)) return (false, originalVelocity); // No valid trajectory to hit the target with the given speed

        // 3. solve the equation for theta using the quadratic formula, choosing the lower trajectory
        // y = v*sin(theta)*t - 0.5*gt^2
        // apply "t = x / (v*cos(theta))" -> y = x*tan(theta) - (g*x^2)/(2*v^2*cos^2(theta))
        // apply "1 / cos^2(theta) = 1 + tan^2(theta)" -> y = x * tan(theta) - (gx^2)(1 + tan^2(theta)) / (2*v^2)

        // (gx^2)tan^2(theta) - (2xv^2)tan(theta) + (2*v^2)y + (gx^2) = 0
        // tan(theta) = (-b - sqrt(b^2 - 4ac)) / 2a
        float a = g * x * x;
        float b = - 2 * v * v * x;
        float c = (g * x * x) + (2 * v * v * y);

        // check if the discriminant is non-negative to determine if a solution exists
        float discriminant = (b * b) - (4 * a * c);
        if (discriminant < 0) return (false, originalVelocity); // No valid trajectory to hit the target with the given speed

        // 4. Calculate the angle theta to hit the center of the target and compute the velocity vector needed to hit the center of the target
        // theta is the angle in xz and y plane.
        float theta = Mathf.Atan((-b - Mathf.Sqrt(discriminant)) / (2 * a));
        Vector3 centerHitTarget = Mathf.Cos(theta) * v * horizontal.normalized + Mathf.Sin(theta) * v * Vector3.up;

        return (true, centerHitTarget);
    }
}
