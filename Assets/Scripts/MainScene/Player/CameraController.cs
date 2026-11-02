using UnityEngine;
using YuewangTower.Input;
using UnityEngine.SceneManagement;

public class PlayerCameraController : MonoBehaviour
{
    // Look 输入已在 Input Actions 中按 0.1 缩放；直接乘像素 delta，避免帧率影响手感。
    public float mouseSensitivity = 4.2f;
    public float xRotation = 0f;
    public Transform playerBody;
    public Vector3 InitialLocalPosition { get; private set; }

    private float mouseX, mouseY;

    void Awake()
    {
        InitialLocalPosition = transform.localPosition;
    }

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        Camera camera = GetComponent<Camera>();
        if (camera != null)
            CameraShake.Stop(camera);
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Debug.Log($"CameraController 场景已加载: {scene.name}, 重新查找playerBody");
        RefreshPlayerBodyReference();
    }

    private void RefreshPlayerBodyReference()
    {
        FindPlayerInMainScene();
    }

    void Update()
    {
        if (!enabled || !PlayerControl.iscanplay)
        {
            return;
        }

        Vector2 look = GameInput.Look.ReadValue<Vector2>();
        mouseX = look.x * mouseSensitivity;
        mouseY = look.y * mouseSensitivity;

        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -70f, 70f);

        if (playerBody != null)
            playerBody.Rotate(Vector3.up * mouseX);
        transform.localRotation = Quaternion.Euler(xRotation, 0, 0);

        if (GameInput.ToggleCursor.WasPressedThisFrame())
        {
            Cursor.lockState = Cursor.lockState == CursorLockMode.Locked ?
                CursorLockMode.None : CursorLockMode.Locked;
        }
    }

    /// <summary>
    /// 强制重置相机控制
    /// </summary>
    /// <param name="enabledState">是否启用相机控制</param>
    /// <param name="resetPlayerBody">是否强制重新查找playerBody</param>
    public void ForceReset(bool enabledState, bool resetPlayerBody = true)
    {
        Debug.Log("=== CameraController.ForceReset 被调用 ===");

        Camera camera = GetComponent<Camera>();
        if (camera != null)
            CameraShake.Stop(camera);
        transform.localPosition = InitialLocalPosition;

        // 1. 启用/禁用组件
        enabled = enabledState;
        Debug.Log($"组件启用状态: {enabled}");

        // 2. 强制重置鼠标状态
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        Debug.Log($"鼠标状态: 锁定={Cursor.lockState}, 可见={Cursor.visible}");

        // 3. 重置旋转角度
        xRotation = 0f;
        transform.localRotation = Quaternion.Euler(xRotation, 0, 0);
        Debug.Log("相机旋转已重置");

        // 4. 重新查找playerBody引用（在主场景中查找PlayerControl组件）
        if (resetPlayerBody)
        {
            Debug.Log("强制重新查找playerBody引用");
            FindPlayerInMainScene();
        }

        Debug.Log("=== CameraController.ForceReset 完成 ===");
    }

    /// <summary>
    /// 在主场景中查找玩家（避免子场景干扰）
    /// </summary>
    private void FindPlayerInMainScene()
    {
        string mainSceneName = "MainScene";
        Scene mainScene = SceneManager.GetSceneByName(mainSceneName);

        if (!mainScene.IsValid())
        {
            Debug.LogWarning("主场景无效，尝试使用Tag查找");
            GameObject player = FindPlayerInScene(mainScene);
            if (player != null)
            {
                playerBody = player.transform;
                Debug.Log($"已重新设置playerBody引用: {player.name}");
            }
            return;
        }

        GameObject[] rootObjects = mainScene.GetRootGameObjects();
        foreach (GameObject obj in rootObjects)
        {
            PlayerControl playerControl = obj.GetComponentInChildren<PlayerControl>();
            if (playerControl != null)
            {
                playerBody = playerControl.transform;
                Debug.Log($"已重新设置playerBody引用（主场景查找）: {playerControl.name}");
                return;
            }
        }

        Debug.LogWarning("在主场景中未找到PlayerControl，尝试在主场景中使用Tag查找");
        GameObject playerByTag = FindPlayerInScene(mainScene);
        if (playerByTag != null)
        {
            playerBody = playerByTag.transform;
            Debug.Log($"已重新设置playerBody引用（Tag方式）: {playerByTag.name}");
        }
    }

    /// <summary>
    /// 在指定场景中查找Player对象
    /// </summary>
    private GameObject FindPlayerInScene(Scene targetScene)
    {
        if (!targetScene.IsValid()) return null;

        GameObject[] rootObjects = targetScene.GetRootGameObjects();
        foreach (GameObject obj in rootObjects)
        {
            if (obj.CompareTag("Player"))
            {
                return obj;
            }

            GameObject child = FindChildByTag(obj.transform, "Player");
            if (child != null) return child;
        }
        return null;
    }

    /// <summary>
    /// 在子对象中递归查找带指定Tag的对象
    /// </summary>
    private GameObject FindChildByTag(Transform parent, string tag)
    {
        foreach (Transform child in parent)
        {
            if (child.CompareTag(tag))
            {
                return child.gameObject;
            }

            GameObject result = FindChildByTag(child, tag);
            if (result != null) return result;
        }
        return null;
    }
}
