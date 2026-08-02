using UnityEngine;

public class ExhibitData : MonoBehaviour
{
    [Header("展品独立信息（每个模型单独修改）")]
    public string exhibitTitle;
    public string exhibitInfo;

    private Vector3 originalPos;
    private Quaternion originalRot;
    private Vector3 originalScale;

    void Start()
    {
        // 保存模型在场景里的原始位置
        originalPos = transform.position;
        originalRot = transform.rotation;
        originalScale = transform.localScale;
    }

    // 核心：面板打开时，禁止点击任何模型！
    void OnMouseDown()
    {
        if (UIManager.Instance.isPanelOpen) return;

        UIManager.Instance.OpenExhibitPanel(this);
    }

    // 对齐到预览锚点
    public void AlignToAnchor(Transform anchor)
    {
        transform.position = anchor.position;
        transform.rotation = anchor.rotation;
        transform.localScale = anchor.localScale;
    }

    // 恢复场景原始位置
    public void ResetToOriginal()
    {
        transform.position = originalPos;
        transform.rotation = originalRot;
        transform.localScale = originalScale;
    }
}