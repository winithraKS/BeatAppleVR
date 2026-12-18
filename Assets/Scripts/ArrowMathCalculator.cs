using System;
using UnityEditor.PackageManager.UI;
using UnityEngine;
using UnityEngine.InputSystem;

public class ArrowMathCalculator : MonoBehaviour
{
    [SerializeField] private Transform arrowTip;

    // Scan from t = 0.4s in 0.005s time steps to find the closest sample point to the balloon center
    Vector3 FindClosetPointToTheBalloon(Vector3 initialVelocity, Vector3 balloonCenter)
    {
        Vector3 g = Physics.gravity;

        float timeWhenCloset = 0.4f;
        float closetDistSq = float.MaxValue;
        Vector3 closetPoint = GetArrowPosAtGivenTime(initialVelocity, g, timeWhenCloset);

        for (float t = 0.4f; t <= 2.0f; t += 0.005f)
        {
            Vector3 p = GetArrowPosAtGivenTime(initialVelocity, g, t);
            float distSq = (p - balloonCenter).sqrMagnitude;

            if (distSq < closetDistSq)
            {
                closetDistSq = distSq;
                timeWhenCloset = t;
                closetPoint = p;
            }
            // Early exit once distance starts increasing significantly
            else if (t > timeWhenCloset + 0.05f) break;
        }

        return closetPoint;
    }

    Vector3 FindNewLandingPoint(Vector3 bestPoint, Vector3 balloonCenter)
    {
        return Vector3.Lerp(bestPoint, balloonCenter, 0.5f);
    }

    // Calculate the arrow's position at a given time t using the equation of motion under constant acceleration (gravity)
    // s = s0 + v0*t + 0.5*a*t^2
    // where s0 is the initial position (arrowTip.transform.position), v0 is the initial velocity, a is the acceleration (gravity), and t is time
    private Vector3 GetArrowPosAtGivenTime(Vector3 v0, Vector3 g, float t)
    {
        return arrowTip.transform.position + (v0 * t) + (0.5f * t * t * g);
    }
}
