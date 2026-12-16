using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class BulletProjectile : MonoBehaviour
{
    public float speed = 40f;
    public float damage = 20f;
    public float lifeTime = 2f;

    [Min(0.01f)]
    public float castRadius = 0.075f;

    private Rigidbody rb;
    private Collider[] bulletColliders;
    private Vector3 previousPosition;
    private bool hasHit;
    private int hitMask;
    private int projectileLayer;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();

        bulletColliders =
            GetComponentsInChildren<Collider>();

        previousPosition = rb.position;

        projectileLayer =
            LayerMask.NameToLayer("Projectile");

        int foliageLayer =
            LayerMask.NameToLayer("Foliage");

        // Ignore bullets, grass, and the forest floor.
        hitMask = ~LayerMask.GetMask(
            "Projectile",
            "Foliage"
        );

        // Also disable physical collisions with foliage.
        if (projectileLayer >= 0 &&
            foliageLayer >= 0 &&
            !Physics.GetIgnoreLayerCollision(
                projectileLayer,
                foliageLayer))
        {
            Physics.IgnoreLayerCollision(
                projectileLayer,
                foliageLayer,
                true
            );
        }

        Destroy(gameObject, lifeTime);
    }

    public void Launch(Vector3 direction)
    {
        previousPosition = rb.position;

        rb.linearVelocity =
            direction.normalized * speed;
    }

    void FixedUpdate()
    {
        if (hasHit)
            return;

        if (!CheckSweptMovement())
            previousPosition = rb.position;
    }

    private bool CheckSweptMovement()
    {
        Vector3 movement =
            rb.position - previousPosition;

        if (movement.sqrMagnitude <= 0.000001f)
            return false;

        RaycastHit[] hits = Physics.SphereCastAll(
            previousPosition,
            castRadius,
            movement.normalized,
            movement.magnitude,
            hitMask,
            QueryTriggerInteraction.Collide
        );

        Collider nearestCollider = null;

        float nearestDistance =
            float.PositiveInfinity;

        foreach (RaycastHit hit in hits)
        {
            if (CanHit(hit.collider) &&
                hit.distance < nearestDistance)
            {
                nearestCollider = hit.collider;
                nearestDistance = hit.distance;
            }
        }

        if (nearestCollider == null)
            return false;

        HandleImpact(nearestCollider);

        return hasHit;
    }

    void OnCollisionEnter(Collision collision)
    {
        if (!hasHit && !CheckSweptMovement())
        {
            HandleImpact(collision.collider);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (!hasHit && !CheckSweptMovement())
        {
            HandleImpact(other);
        }
    }

    private bool CanHit(Collider other)
    {
        if (other == null ||
            !other.enabled ||
            other.transform == transform ||
            other.transform.IsChildOf(transform))
        {
            return false;
        }

        // Ignore projectiles and everything
        // assigned to the Foliage layer.
        if ((hitMask &
            (1 << other.gameObject.layer)) == 0)
        {
            return false;
        }

        if (other.GetComponentInParent<BulletProjectile>() != null)
        {
            return false;
        }

        // Ignore the player.
        Transform ancestor = other.transform;

        while (ancestor != null)
        {
            if (ancestor.CompareTag("Player"))
                return false;

            ancestor = ancestor.parent;
        }

        // Respect collision exclusions from GunController.
        foreach (Collider bulletCollider in bulletColliders)
        {
            if (bulletCollider != null &&
                Physics.GetIgnoreCollision(
                    bulletCollider,
                    other))
            {
                return false;
            }
        }

        TargetHealth target =
            other.GetComponentInParent<TargetHealth>();

        if (target != null)
            return !target.IsDead;

        // Ignore non-enemy triggers.
        return !other.isTrigger;
    }

    private void HandleImpact(Collider other)
    {
        if (hasHit || !CanHit(other))
            return;

        hasHit = true;

        TargetHealth target =
            other.GetComponentInParent<TargetHealth>();

        if (target != null && !target.IsDead)
        {
            target.TakeDamage(damage);
        }

        foreach (Collider col in bulletColliders)
        {
            if (col != null)
                col.enabled = false;
        }

        Destroy(gameObject);
    }
}