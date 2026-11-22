using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>统一保存剧情与主场景检查点。子场景中的未完成训练不保存模拟状态。</summary>
public class NPCGameStateManager : MonoBehaviour
{
    public static NPCGameStateManager Instance;
    public const string DefaultSaveKey = "YuewangTower.UnifiedSave.v1";
    private const string LegacySessionKey = "LastNPCSession";
    private const string LegacyInTowerFlag = "inYueWangTower";
    private const string LegacyHorseKey = "HorseGameCompleted";
    private const int SaveVersion = 1;
    private const int TowerLayoutRevision = 1;
    private const float AutosaveInterval = 10f;

    [SerializeField] private string saveKey = DefaultSaveKey;
    private Checkpoint checkpoint;
    private Checkpoint initialCheckpoint;
    private bool dirty;
    private float nextAutosave;

    public bool IsSessionActive { get; private set; }
    public string SaveStatus { get; private set; } = "尚未开始";
    public string LastError { get; private set; }
    public bool HasSave => PlayerPrefs.HasKey(saveKey) || (saveKey == DefaultSaveKey &&
        (PlayerPrefs.HasKey(LegacySessionKey) || PlayerPrefs.GetInt(LegacyHorseKey, 0) == 1));

    [Serializable]
    private class SaveData
    {
        public int version;
        public StoryProgressSnapshot story;
        public Checkpoint checkpoint;
    }

    [Serializable]
    private class Checkpoint
    {
        public string sceneName;
        public Vector3 position;
        public Quaternion rotation;
        public float lookPitch;
        public int towerLevel;
        public int towerLayoutRevision;
    }

    [Serializable]
    private class LegacySession
    {
        public string sceneName;
        public Vector3 playerPosition;
        public Quaternion playerRotation;
    }

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(transform.root.gameObject);
        StoryProgressionManager.OnProgressChanged += OnProgressChanged;
    }

    private void Start()
    {
        CaptureCheckpoint();
        initialCheckpoint = checkpoint;
    }

    private void OnDestroy()
    {
        if (Instance != this) return;
        StoryProgressionManager.OnProgressChanged -= OnProgressChanged;
        Instance = null;
    }

    private void OnProgressChanged() => dirty = true;

    private void LateUpdate()
    {
        if (!IsSessionActive) return;
        if (Time.unscaledTime >= nextAutosave)
        {
            CaptureCheckpoint();
            dirty = true;
        }
        if (dirty) SaveNow();
    }

    public void StartNewGame()
    {
        IsSessionActive = false;
        StoryProgressionManager.Instance.ResetProgress();
        checkpoint = initialCheckpoint;
        ApplyCheckpoint();
        IsSessionActive = true;
        SaveNow();
    }

    public bool ContinueGame()
    {
        LastError = null;
        SaveData data;
        try
        {
            if (PlayerPrefs.HasKey(saveKey))
                data = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(saveKey));
            else
            {
                // 旧版只存过 NPC 会话和御马结果，无法恢复从未保存过的其他剧情。
                data = new SaveData { version = SaveVersion, story = StoryProgressionManager.Instance.CaptureSnapshot(), checkpoint = initialCheckpoint };
                if (saveKey != DefaultSaveKey || !HasSave) throw new ArgumentException("没有可继续的存档");
                if (PlayerPrefs.HasKey(LegacySessionKey))
                {
                    var legacy = JsonUtility.FromJson<LegacySession>(PlayerPrefs.GetString(LegacySessionKey));
                    if (legacy == null) throw new ArgumentException("旧版 NPC 会话无效");
                    data.checkpoint = new Checkpoint { sceneName = legacy.sceneName, position = legacy.playerPosition, rotation = legacy.playerRotation };
                }
                if (PlayerPrefs.GetInt(LegacyHorseKey, 0) == 1)
                {
                    data.story.flags.RemoveAll(flag => flag.key == StoryFlagKeys.YU_SCENE_COMPLETED);
                    data.story.flags.Add(new StoryProgressSnapshot.FlagValue { key = StoryFlagKeys.YU_SCENE_COMPLETED, value = true });
                }
            }
            if (data == null || data.version != SaveVersion || data.story == null || data.story.act < 1 ||
                data.story.flags == null || data.story.progress == null || data.checkpoint == null ||
                data.checkpoint.sceneName != SceneNames.MAIN || data.checkpoint.towerLevel < 0 || data.checkpoint.towerLevel > 3 ||
                !IsFinite(data.checkpoint.position.x) || !IsFinite(data.checkpoint.position.y) || !IsFinite(data.checkpoint.position.z) ||
                !IsFinite(data.checkpoint.rotation.x) || !IsFinite(data.checkpoint.rotation.y) || !IsFinite(data.checkpoint.rotation.z) ||
                !IsFinite(data.checkpoint.rotation.w) || Mathf.Abs(Quaternion.Dot(data.checkpoint.rotation, data.checkpoint.rotation) - 1f) > 0.01f ||
                !IsFinite(data.checkpoint.lookPitch) || Mathf.Abs(data.checkpoint.lookPitch) > 70f)
                throw new ArgumentException("存档内容不完整或版本不兼容");
            var keys = new HashSet<string>();
            foreach (var flag in data.story.flags)
                if (string.IsNullOrWhiteSpace(flag.key) || !keys.Add(flag.key)) throw new ArgumentException("剧情标记无效");
            keys.Clear();
            foreach (var progress in data.story.progress)
                if (string.IsNullOrWhiteSpace(progress.key) || !keys.Add(progress.key)) throw new ArgumentException("剧情进度无效");
        }
        catch (ArgumentException exception)
        {
            LastError = "读取存档失败：" + exception.Message + "。原存档已保留。";
            return false;
        }

        IsSessionActive = false;
        data.story.flags.RemoveAll(flag => flag.key == LegacyInTowerFlag);
        StoryProgressionManager.Instance.RestoreSnapshot(data.story);
        checkpoint = data.checkpoint;
        ApplyCheckpoint();
        IsSessionActive = true;
        SaveNow();
        return true;
    }

    private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

    /// <summary>只捕获主场景的安全位置；对话镜头、传送途中和训练场景沿用最近检查点。</summary>
    public void CaptureCheckpoint()
    {
        IPlayerRig rig = PlayerRigService.Active;
        if (rig == null || rig.Root.gameObject.scene.name != SceneNames.MAIN ||
            (OptimizedSceneManager.Instance?.IsTransitioning ?? false) ||
            !string.IsNullOrEmpty(OptimizedSceneManager.Instance?.CurrentSubScene) ||
            (TowerTeleportManager.Instance?.IsTeleporting ?? false) ||
            (MoYanBossController.Instance?.IsEncounterRunning ?? false)) return;
        var camera = rig.ViewCamera != null ? rig.ViewCamera.GetComponent<PlayerCameraController>() : null;
        checkpoint = new Checkpoint
        {
            sceneName = SceneNames.MAIN,
            position = rig.Root.position,
            rotation = rig.Root.rotation,
            lookPitch = camera != null && camera.enabled ? camera.xRotation : checkpoint?.lookPitch ?? 0f,
            towerLevel = TowerTeleportManager.Instance != null ? TowerTeleportManager.Instance.CurrentTowerLevel : 0,
            towerLayoutRevision = TowerLayoutRevision
        };
        dirty = true;
    }

    private void ApplyCheckpoint()
    {
        IPlayerRig rig = PlayerRigService.Active;
        var tower = TowerTeleportManager.Instance;
        if (checkpoint.towerLevel > 0 && checkpoint.towerLayoutRevision < TowerLayoutRevision)
        {
            var relocatedSpawn = tower.GetDestination(checkpoint.towerLevel);
            checkpoint.position = relocatedSpawn.position;
            checkpoint.rotation = relocatedSpawn.rotation;
            checkpoint.lookPitch = 0f;
            checkpoint.towerLayoutRevision = TowerLayoutRevision;
        }
        rig.SetPose(checkpoint.position, checkpoint.rotation);
        rig.ForceReset();
        tower.RestoreLevel(checkpoint.towerLevel);
        var camera = rig.ViewCamera != null ? rig.ViewCamera.GetComponent<PlayerCameraController>() : null;
        if (camera != null) camera.ForceReset(true, checkpoint.lookPitch);
    }

    public void SaveNow()
    {
        if (!IsSessionActive || checkpoint == null) return;
        var story = StoryProgressionManager.Instance.CaptureSnapshot();
        try
        {
            PlayerPrefs.SetString(saveKey, JsonUtility.ToJson(new SaveData { version = SaveVersion, story = story, checkpoint = checkpoint }));
            PlayerPrefs.Save();
            SaveStatus = "已自动保存 " + DateTime.Now.ToString("HH:mm:ss");
            LastError = null;
        }
        catch (PlayerPrefsException exception)
        {
            LastError = "保存失败：" + exception.Message;
            SaveStatus = LastError;
        }
        dirty = false;
        nextAutosave = Time.unscaledTime + AutosaveInterval;
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused && IsSessionActive) { CaptureCheckpoint(); SaveNow(); }
    }

    private void OnApplicationQuit()
    {
        if (IsSessionActive) { CaptureCheckpoint(); SaveNow(); }
    }
}
