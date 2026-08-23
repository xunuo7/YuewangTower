using System.Collections;
using UnityEngine;

public class BombScript : MonoBehaviour
{
    [Min(0f)] public float explosionTime = 2f;
    public GameObject explosionPrefab;

    void Start()
    {
        StartCoroutine(ExplosionRoutine());

        IEnumerator ExplosionRoutine()
        {
            yield return new WaitForSecondsRealtime(explosionTime);
            CameraShake.Shake(duration: 0.3f, strength: 0.5f);
            if (explosionPrefab != null)
                Instantiate(explosionPrefab, transform.position, Quaternion.identity);
            Destroy(gameObject);
        }
    }

}
