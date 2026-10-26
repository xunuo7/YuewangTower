using UnityEngine;

public class TriggerBridge : MonoBehaviour
{
    [SerializeField] private float checkRadius = 2f;
    [SerializeField] private string targetTag = "Player";

    private YueWangTowerInteraction cachedManager;
    private bool isPlayerInRange = false;

    private YueWangTowerInteraction GetManager()
    {
        if (cachedManager == null)
        {
            cachedManager = FindFirstObjectByType<YueWangTowerInteraction>();
        }
        return cachedManager;
    }

    private void Update()
    {
        var manager = GetManager();
        if (manager == null) return;

        Collider[] hitColliders = Physics.OverlapSphere(transform.position, checkRadius);
        bool playerFound = false;

        foreach (var hit in hitColliders)
        {
            if (hit.CompareTag(targetTag))
            {
                playerFound = true;
                break;
            }
        }

        if (playerFound && !isPlayerInRange)
        {
            isPlayerInRange = true;
            Debug.Log($"[TriggerBridge] {name} detected player in range");
            manager.OnTriggerHit(gameObject);
        }
        else if (!playerFound && isPlayerInRange)
        {
            isPlayerInRange = false;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, checkRadius);
    }
}
