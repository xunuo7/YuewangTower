using UnityEngine;
using YuewangTower.Input;
using TMPro;

public class TowerVideoTrigger : MonoBehaviour
{
    [Header("视频配置")]
    [SerializeField] private string videoKey = VideoKeys.TOWER_FLOOR2;

    [Header("UI提示")]
    [SerializeField] private GameObject promptUI;
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private string promptMessage = "按E交互";

    [Header("检测配置")]
    [SerializeField] private float detectionRadius = 3f;
    [SerializeField] private string playerTag = "Player";

    [Header("触发设置")]
    [SerializeField] private bool triggerOnce = true;

    private bool playerInRange = false;
    private bool hasTriggered = false;
    private Transform playerTransform;

    private void Start()
    {
        if (promptUI != null)
            promptUI.SetActive(false);

        if (promptText != null && !string.IsNullOrEmpty(promptMessage))
            promptText.text = promptMessage;
    }

    private void Update()
    {
        if (hasTriggered && triggerOnce) return;

        DetectPlayer();

        if (playerInRange && GameInput.Interact.WasPressedThisFrame() && !hasTriggered)
        {
            TriggerVideo();
        }
    }

    private void DetectPlayer()
    {
        if (playerTransform == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag(playerTag);
            if (player != null)
                playerTransform = player.transform;
        }

        if (playerTransform == null) return;

        float distance = Vector3.Distance(transform.position, playerTransform.position);
        bool wasInRange = playerInRange;
        playerInRange = distance <= detectionRadius;

        if (playerInRange != wasInRange && promptUI != null)
        {
            promptUI.SetActive(playerInRange && !hasTriggered);
        }
    }

    private void TriggerVideo()
    {
        hasTriggered = true;

        if (promptUI != null)
            promptUI.SetActive(false);

        if (VideoManager.Instance != null)
        {
            VideoManager.Instance.Play(videoKey, OnVideoFinished);
            Debug.Log($"[TowerVideoTrigger] 播放视频: {videoKey}");
        }
        else
        {
            Debug.LogWarning("[TowerVideoTrigger] VideoManager 未找到");
        }
    }

    private void OnVideoFinished()
    {
        Debug.Log($"[TowerVideoTrigger] 视频 {videoKey} 播放完成");
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);
    }
}
