using UnityEngine;

public class Bullet : MonoBehaviour
{
    public float speed = 15f;
    public float lifetime = 3f;
    public int damage = 10;
    public bool fromPlayer = false;     // set by Gun; only the player's hits show a hit marker
    public GameObject impactEffect;     // sparks where the bullet hits

    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.linearVelocity = -transform.right * speed;
        Destroy(gameObject, lifetime);
    }

    void OnCollisionEnter(Collision collision)
    {
        if (impactEffect != null && collision.contactCount > 0)
        {
            ContactPoint contact = collision.GetContact(0);
            Instantiate(impactEffect, contact.point, Quaternion.LookRotation(contact.normal));
        }

        Destroy(gameObject);
    }
}
