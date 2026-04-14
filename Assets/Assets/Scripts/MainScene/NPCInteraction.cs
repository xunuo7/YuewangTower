using UnityEngine;
using UnityEngine.Events;
using System.Collections;

public class NPCInteraction : MonoBehaviour
{
    [Header("基础设置")]
    public Transform cameraFocusPoint;
    public float moveDuration = 1.5f;
    public float targetDistance = 3f;
    public GameObject dialoguePanel;

    [Header("调试")]
    public float clickCooldown = 0.5f;

    private Camera mainCamera;
    private CameraController cameraController;
    private Vector3 originalCamPosition;
    private Quaternion originalCamRotation;
    private float lastClickTime = -1f;
    private Collider npcCollider;

    void Start()
    {
        mainCamera = Camera.main;
        cameraController = mainCamera.GetComponent<CameraController>();
        npcCollider = GetComponent<Collider>();

    }

    public void Interact()
    {
        if (Time.time - lastClickTime < clickCooldown) return;
        lastClickTime = Time.time;

        StartCoroutine(InteractionRoutine());
    }

    IEnumerator InteractionRoutine()
    {
        if (npcCollider) npcCollider.enabled = false;
        if (cameraController) cameraController.enabled = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // 保存原始相机位置
        originalCamPosition = mainCamera.transform.position;
        originalCamRotation = mainCamera.transform.rotation;
        //Debug.Log("成功保存原始位置");
        Transform focus = cameraFocusPoint ? cameraFocusPoint : transform;
        Vector3 targetPos = focus.position - focus.forward * targetDistance;
        Vector3 lookAtPos = focus.position;

        yield return StartCoroutine(MoveCamera(targetPos, lookAtPos));

        dialoguePanel.SetActive(true);
        //Debug.Log("成功显示对话框");
    }

    IEnumerator MoveCamera(Vector3 targetPos, Vector3 lookAtPos)
    {
        float elapsedTime = 0f;
        Vector3 startPos = mainCamera.transform.position;
        Quaternion startRot = mainCamera.transform.rotation;
        Quaternion targetRot = Quaternion.LookRotation(lookAtPos - targetPos);

        while (elapsedTime < moveDuration)
        {
            float t = elapsedTime / moveDuration;
            mainCamera.transform.position = Vector3.Lerp(startPos, targetPos, t);
            mainCamera.transform.rotation = Quaternion.Slerp(startRot, targetRot, t);
            elapsedTime += Time.deltaTime;
            yield return null;
        }

        mainCamera.transform.position = targetPos;
        mainCamera.transform.rotation = targetRot;
    }

    public void EndInteraction()
    {
        StartCoroutine(EndInteractionRoutine());
    }

    IEnumerator EndInteractionRoutine()
    {
        dialoguePanel.SetActive(false);
        //Debug.Log("隐藏对话框");
        float elapsedTime = 0f;
        Vector3 currentPos = mainCamera.transform.position;
        Quaternion currentRot = mainCamera.transform.rotation;
        //Debug.Log("相机移回原位");

        while (elapsedTime < moveDuration)
        {
            float t = elapsedTime / moveDuration;
            mainCamera.transform.position = Vector3.Lerp(currentPos, originalCamPosition, t);
            mainCamera.transform.rotation = Quaternion.Slerp(currentRot, originalCamRotation, t);
            elapsedTime += Time.deltaTime;
            yield return null;
        }
        mainCamera.transform.position = originalCamPosition;
        mainCamera.transform.rotation = originalCamRotation;

        if (cameraController) cameraController.enabled = true;
        if (npcCollider) npcCollider.enabled = true;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
    void OnMouseDown()
    {
        Interact();
    }
}