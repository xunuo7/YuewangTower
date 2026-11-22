using System.Collections;
using UnityEngine;

public class Fire : MonoBehaviour
{
    [SerializeField] private GameObject Fire_Object;
    [SerializeField] private Compelete_End End_Ui;
    [SerializeField] private China_CTR pottery;
    [SerializeField] private Print_Button finish;
    [SerializeField] private float duration = 7;
    [SerializeField] private Transform kilnAnchor;
    [SerializeField] private Camera workCamera;
    [SerializeField] private Transform kilnCameraPose;
    [SerializeField] private GameObject kilnStage;
    [SerializeField] private float kilnFieldOfView = 45;
    [SerializeField] private float kilnFarClip = 15;
    private Coroutine fireCoroutine;
    public float Progress { get; private set; }
    public bool IsFinished => Progress >= 1;
    public string Phase => Progress < .3f ? "升温" : Progress < .75f ? "烧成" : "冷却";
    private void Awake()
    {
        Fire_Object.SetActive(false);
        kilnStage.SetActive(false);
    }

    public void OnFire()
    {
        if (fireCoroutine != null || pottery.State != China_CTR.china_State.Fire || pottery.isGameOver) return;
        fireCoroutine = StartCoroutine(FireDelay());
    }

    private IEnumerator FireDelay()
    {
        Vector3 vesselPosition = pottery.transform.position;
        Quaternion vesselRotation = pottery.transform.rotation;
        Vector3 cameraPosition = workCamera.transform.position;
        Quaternion cameraRotation = workCamera.transform.rotation;
        float fieldOfView = workCamera.fieldOfView;
        float farClip = workCamera.farClipPlane;
        kilnStage.SetActive(true);
        pottery.transform.SetPositionAndRotation(kilnAnchor.position, kilnAnchor.rotation);
        workCamera.transform.SetPositionAndRotation(kilnCameraPose.position, kilnCameraPose.rotation);
        workCamera.fieldOfView = kilnFieldOfView;
        workCamera.farClipPlane = kilnFarClip;
        Fire_Object.SetActive(true);
        while (Progress < 1)
        {
            Progress = Mathf.Min(1, Progress + Time.deltaTime / duration);
            finish.SetHeat(Mathf.Sin(Progress * Mathf.PI) * .5f);
            if (Progress >= .75f) Fire_Object.SetActive(false);
            yield return null;
        }
        finish.SetHeat(0);
        pottery.transform.SetPositionAndRotation(vesselPosition, vesselRotation);
        workCamera.transform.SetPositionAndRotation(cameraPosition, cameraRotation);
        workCamera.fieldOfView = fieldOfView;
        workCamera.farClipPlane = farClip;
        kilnStage.SetActive(false);
        fireCoroutine = null;
        End_Ui.OnEnd();
    }
}
