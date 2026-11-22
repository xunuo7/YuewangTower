using UnityEngine;

public sealed class MoYanAttack : MonoBehaviour
{
    private MoYanBossController owner;
    private Vector3 velocity;
    private float lifetime;
    private float nextTick;
    private int damage;
    private float radius;
    private bool pool;

    public void Initialize(MoYanBossController encounter, Vector3 motion, int hitDamage, float duration, float areaRadius)
    {
        owner = encounter;
        velocity = motion;
        damage = hitDamage;
        lifetime = duration;
        radius = areaRadius;
        pool = motion == Vector3.zero;
    }

    private void Update()
    {
        if (!owner.IsFighting) { Destroy(gameObject); return; }
        if (Time.deltaTime == 0) return;
        lifetime -= Time.deltaTime;
        if (lifetime <= 0) { Destroy(gameObject); return; }
        if (pool)
        {
            Vector3 difference = owner.Player.transform.position - transform.position;
            difference.y = 0;
            if (difference.sqrMagnitude <= radius * radius && Time.time >= nextTick)
            {
                owner.Player.ReceiveDamage(damage);
                nextTick = Time.time + 1;
            }
            return;
        }

        Vector3 step = velocity * Time.deltaTime;
        RaycastHit closest = default;
        float distance = float.PositiveInfinity;
        foreach (var hit in Physics.SphereCastAll(transform.position, radius, step.normalized, step.magnitude,
                     Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider.transform.IsChildOf(owner.ActorRoot) || hit.distance >= distance) continue;
            closest = hit;
            distance = hit.distance;
        }
        if (!float.IsPositiveInfinity(distance))
        {
            var health = closest.collider.GetComponentInParent<PlayerHealth>();
            if (health != null) health.ReceiveDamage(damage);
            BrushInkEffect.Play(BrushTechnique.Bomb, closest.point, .6f, Vector3.up);
            Destroy(gameObject);
            return;
        }
        transform.position += step;
    }
}
