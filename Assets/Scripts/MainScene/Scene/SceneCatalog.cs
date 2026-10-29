using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 可配置场景目录：声明主场景与允许叠加的子场景。
/// 场景数量不写死；新增场景只需在资源里添加条目并加入 Build Settings。
/// </summary>
[CreateAssetMenu(menuName = "YuewangTower/Scene Catalog", fileName = "SceneCatalog")]
public sealed class SceneCatalog : ScriptableObject
{
    [Serializable]
    public sealed class Entry
    {
        public string key;
        public string sceneName;
        public string displayName;
        public bool allowReentry = true;
    }

    [SerializeField] private string mainSceneName = "MainScene";
    [SerializeField] private List<Entry> entries = new List<Entry>();

    public string MainSceneName => mainSceneName;
    public IReadOnlyList<Entry> Entries => entries;

    public bool TryGet(string keyOrSceneName, out Entry entry)
    {
        if (!string.IsNullOrEmpty(keyOrSceneName))
        {
            foreach (Entry candidate in entries)
            {
                if (candidate == null || string.IsNullOrEmpty(candidate.sceneName))
                    continue;

                if (string.Equals(candidate.key, keyOrSceneName, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(candidate.sceneName, keyOrSceneName, StringComparison.OrdinalIgnoreCase))
                {
                    entry = candidate;
                    return true;
                }
            }
        }

        entry = null;
        return false;
    }

    public bool ContainsScene(string sceneName) => TryGet(sceneName, out _);

    public static SceneCatalog LoadFromResources()
    {
        SceneCatalog catalog = Resources.Load<SceneCatalog>("SceneCatalog");
        if (catalog == null)
            Debug.LogWarning("[SceneCatalog] 未找到 Resources/SceneCatalog.asset，回退 Build Settings 校验。");
        return catalog;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var scenes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (Entry entry in entries)
        {
            if (entry == null)
                continue;

            if (string.IsNullOrWhiteSpace(entry.key))
                Debug.LogWarning($"[SceneCatalog] 条目缺少 key: {entry.sceneName}", this);
            else if (!keys.Add(entry.key))
                Debug.LogWarning($"[SceneCatalog] 重复 key: {entry.key}", this);

            if (string.IsNullOrWhiteSpace(entry.sceneName))
                Debug.LogWarning($"[SceneCatalog] 条目缺少 sceneName: {entry.key}", this);
            else if (!scenes.Add(entry.sceneName))
                Debug.LogWarning($"[SceneCatalog] 重复 sceneName: {entry.sceneName}", this);
        }

        if (string.IsNullOrWhiteSpace(mainSceneName))
            Debug.LogWarning("[SceneCatalog] mainSceneName 为空", this);
    }
#endif
}
