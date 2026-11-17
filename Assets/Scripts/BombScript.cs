using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BombScript : MonoBehaviour
{
    [Min(0f)] public float explosionTime = 2f;
    public GameObject explosionPrefab;
    [Min(0f)] public float explosionRadius = 3f;
    public LayerMask targetLayers = Physics.DefaultRaycastLayers;

    private IEnumerator Start()
    {
        // 引线跟随游戏时间；再次进入笔业时暂停倒计时。
        yield return new WaitForSeconds(explosionTime);
        var targets = new HashSet<BrushCombatTarget>();
        foreach (Collider collider in Physics.OverlapSphere(transform.position, explosionRadius,
                     targetLayers, QueryTriggerInteraction.Ignore))
        {
            BrushCombatTarget target = collider.GetComponentInParent<BrushCombatTarget>();
            if (target != null && targets.Add(target))
                target.ReceiveHit(BrushTechnique.Bomb, collider.ClosestPoint(transform.position));
        }
        CameraShake.Shake(duration: 0.3f, strength: 0.5f);
        if (explosionPrefab != null)
            Instantiate(explosionPrefab, transform.position, Quaternion.identity);
        Destroy(gameObject);
    }
}
