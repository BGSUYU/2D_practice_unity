using UnityEngine;

public class Elevation_entry : MonoBehaviour
{
    public Collider2D[] mountainColliders;
    public Collider2D[] boundaryCollider;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            foreach (Collider2D mountainCollider in mountainColliders)
            {
                mountainCollider.enabled = false;
            }

            foreach (Collider2D boundary in boundaryCollider)
            {
                boundary.enabled = true;
            }

            other.GetComponent<SpriteRenderer>().sortingOrder = 15;
        }
    }
}
