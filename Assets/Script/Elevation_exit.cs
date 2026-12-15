using UnityEngine;

public class Elevation_exit : MonoBehaviour
{
    public Collider2D[] mountainColliders;
    public Collider2D[] boundaryCollider;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            foreach (Collider2D boundary in boundaryCollider)
            {
                boundary.enabled = false;
            }

            foreach (Collider2D mountainCollider in mountainColliders)
            {
                mountainCollider.enabled = true;
            }

            other.GetComponent<SpriteRenderer>().sortingOrder = 5;
        }
    }
}
