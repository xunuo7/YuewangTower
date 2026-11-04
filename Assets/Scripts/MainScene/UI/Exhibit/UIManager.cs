using UnityEngine;
using YuewangTower.Input;
using TMPro;

public class UIManager : MonoBehaviour
{
    [Header("UI����")]
    public GameObject Panel;
    public TMP_Text TxtTitle;
    public TMP_Text TxtInfo;

    [Header("Ԥ��ê�㣨��ק��Ŀ����������")]
    public Transform PreviewAnchor;

    [Header("��Ϸ������")]
    public PlayerControl playerControl;
    public PlayerCameraController cameraController;

    // ���Ŀ��أ�����Ƿ�פ
    public bool isPanelOpen = false;

    public static UIManager Instance;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        Panel.SetActive(false);
        if (playerControl == null)
            playerControl = FindFirstObjectByType<PlayerControl>();
        if (cameraController == null)
            cameraController = FindFirstObjectByType<PlayerCameraController>();
    }

    void Update()
    {
        // �س��ر����
        if (isPanelOpen && GameInput.CloseExhibit.WasPressedThisFrame())
        {
            ClosePanel();
        }
    }

    // ����� + ����ê�� + �������
    public void OpenExhibitPanel(ExhibitData data)
    {
        isPanelOpen = true;

        DisablePlayerControl();

        // 1. ����ģ�����أ�ͼ���л���
        GameObject[] all = GameObject.FindGameObjectsWithTag("Exhibit");
        foreach (var obj in all)
        {
            obj.layer = LayerMask.NameToLayer("Default");
        }

        // 2. ��ǰģ��ǿ�ƶ���ê�㣨�޸�λ�����⣡��
        data.AlignToAnchor(PreviewAnchor);
        data.gameObject.layer = LayerMask.NameToLayer("ExhibitLayer");

        // 3. ���¶�������
        TxtTitle.text = data.exhibitTitle;
        TxtInfo.text = data.exhibitInfo;
        Panel.SetActive(true);
    }

    // �ر���� + �ָ�λ�� + �������
    public void ClosePanel()
    {
        isPanelOpen = false;
        Panel.SetActive(false);

        EnablePlayerControl();

        // �ָ�����ģ��λ�� + ͼ��
        GameObject[] all = GameObject.FindGameObjectsWithTag("Exhibit");
        foreach (var obj in all)
        {
            obj.GetComponent<ExhibitData>().ResetToOriginal();
            obj.layer = LayerMask.NameToLayer("ExhibitLayer");
        }
    }

    void DisablePlayerControl()
    {
        PlayerControlGate.Acquire(
            PlayerControlSource.Exhibit,
            PlayerControlChannel.Move | PlayerControlChannel.Look | PlayerControlChannel.Interact);

        if (cameraController != null)
            cameraController.enabled = false;
    }

    void EnablePlayerControl()
    {
        PlayerControlGate.Release(PlayerControlSource.Exhibit);

        if (cameraController != null)
            cameraController.enabled = true;
    }

    private void OnDisable()
    {
        PlayerControlGate.Release(PlayerControlSource.Exhibit);
    }
}
