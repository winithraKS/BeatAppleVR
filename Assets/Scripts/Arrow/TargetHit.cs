using UnityEngine;

public class TargetHit : MonoBehaviour
{
    [SerializeField] private AudioClip hitSound;
    private string arrowTag = "Arrow";
    [SerializeField] private bool selfDestructOnHit = false;
    [SerializeField] private bool arrowStruckOnHit = false;
    [SerializeField] private bool playSoundOnCollision = true;

    private void OnCollisionEnter(Collision collision)
    {
        if (!IsArrow(collision.gameObject)) return;

        if (playSoundOnCollision && hitSound != null)
        {
            AudioSource.PlayClipAtPoint(hitSound, transform.position);
        }

        if (arrowStruckOnHit)
        {
            Rigidbody rb = collision.gameObject.GetComponentInParent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.isKinematic = true;
            }
        }

        if (selfDestructOnHit)
        {
            gameObject.SetActive(false);
        }
    }

    private bool IsArrow(GameObject obj)
    {
        // If arrowTag is empty, allow any collision to trigger the sound
        if (string.IsNullOrEmpty(arrowTag)) return true;

        // Check tag on both the colliding object and its root parent
        return obj.CompareTag(arrowTag) || obj.transform.root.CompareTag(arrowTag);
    }
}
