using UnityEngine;
using YuewangTower.Input;

public class ExhibitData : MonoBehaviour
{
    [Header("չƷ������Ϣ��ÿ��ģ�͵����޸ģ�")]
    public string exhibitTitle;
    public string exhibitInfo;

    private Vector3 originalPos;
    private Quaternion originalRot;
    private Vector3 originalScale;

    void Start()
    {
        // ����ģ���ڳ������ԭʼλ��
        originalPos = transform.position;
        originalRot = transform.rotation;
        originalScale = transform.localScale;
    }

    private void Update()
    {
        if (PlayerControlGate.IsBlocked(PlayerControlChannel.Interact))
            return;

        if (!GameInput.Primary.WasPressedThisFrame())
            return;

        if (UIManager.Instance == null || UIManager.Instance.isPanelOpen)
            return;

        Camera camera = Camera.main;
        if (camera == null)
            return;

        Ray ray = camera.ScreenPointToRay(GameInput.Pointer.ReadValue<Vector2>());
        if (!Physics.Raycast(ray, out RaycastHit hit))
            return;
        if (hit.collider.GetComponentInParent<ExhibitData>() != this)
            return;

        UIManager.Instance.OpenExhibitPanel(this);
    }

    // ���뵽Ԥ��ê��
    public void AlignToAnchor(Transform anchor)
    {
        transform.position = anchor.position;
        transform.rotation = anchor.rotation;
        transform.localScale = anchor.localScale;
    }

    // �ָ�����ԭʼλ��
    public void ResetToOriginal()
    {
        transform.position = originalPos;
        transform.rotation = originalRot;
        transform.localScale = originalScale;
    }
}