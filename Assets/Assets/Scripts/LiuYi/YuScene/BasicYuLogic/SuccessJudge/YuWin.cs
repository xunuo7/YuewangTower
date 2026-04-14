using UnityEngine;

public class AirWallTriggerHandler : MonoBehaviour
{
    public GameObject collisionUIPanel; // 拖入你要显示的 UI 提示 Panel

    // 当其他物体进入这个 Trigger（空气墙）时触发
    private void OnTriggerEnter(Collider other)
    {
        Debug.Log("成功 Trigger：" + other.gameObject.name);

        // 可选：判断是否是玩家（通过 Tag 或 Layer 更准确）
        if (collisionUIPanel != null)
        {
            collisionUIPanel.SetActive(true); // 显示提示 UI
        }
    }
}