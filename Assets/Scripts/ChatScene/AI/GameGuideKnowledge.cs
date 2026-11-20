using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using YuewangTower.Input;

internal sealed class GameGuideKnowledge
{
    private const string ResourceName = "GameGuideKnowledge";
    private const string TopicHint = "可以问我游戏键位，例如“怎么移动”“怎么交谈”或“怎么使用笔业”。";
    private const string BindingToken = "{key}";

    private readonly Catalog catalog;

    private GameGuideKnowledge(Catalog catalog) => this.catalog = catalog;

    public static GameGuideKnowledge Load()
    {
        var asset = Resources.Load<TextAsset>(ResourceName);
        try
        {
            var data = asset == null ? null : JsonUtility.FromJson<Catalog>(asset.text);
            if (data?.controls == null || data.background == null || data.overviewKeywords == null)
                throw new ArgumentException("缺少知识库或条目列表");

            foreach (var control in data.controls)
            {
                if (control == null || string.IsNullOrWhiteSpace(control.action) ||
                    control.keywords == null || control.instruction?.Contains(BindingToken) != true)
                    throw new ArgumentException("键位条目缺少动作、关键词或键位占位符");
                control.binding = GameInput.Get(control.action);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in data.background)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.id) || !ids.Add(entry.id) ||
                    entry.keywords == null || string.IsNullOrWhiteSpace(entry.title) ||
                    string.IsNullOrWhiteSpace(entry.content))
                    throw new ArgumentException("背景条目缺少必要字段或 ID 重复");
            }
            return new GameGuideKnowledge(data);
        }
        catch (Exception exception) when (exception is ArgumentException || exception is KeyNotFoundException)
        {
            Debug.LogError($"无法加载 {ResourceName}：{exception.Message}");
            return null;
        }
    }

    public (string reply, string background) Lookup(string question)
    {
        bool Matches(string[] keywords) => Array.Exists(keywords, keyword =>
            !string.IsNullOrWhiteSpace(keyword) && question.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0);

        var controls = new List<string>();
        bool overview = question.TrimEnd('？', '?') == "键位" || Matches(catalog.overviewKeywords);
        foreach (var control in catalog.controls)
        {
            if (!overview && !Matches(control.keywords)) continue;
            string binding = control.binding.bindings.Count == 1 &&
                control.binding.bindings[0].effectivePath == "<Mouse>/delta"
                ? "移动鼠标" : control.binding.GetBindingDisplayString();
            controls.Add(control.instruction.Replace(BindingToken,
                string.IsNullOrEmpty(binding) ? "未绑定" : binding));
        }
        if (controls.Count > 0) return (string.Join("\n", controls), null);

        var available = new List<string>();
        bool knownTopic = false;
        foreach (var entry in catalog.background)
        {
            if (!Matches(entry.keywords)) continue;
            knownTopic = true;
            if (entry.placeholder || !StoryConditionEvaluator.AreMet(entry.conditions, true)) continue;
            available.Add($"{entry.title}（{entry.id}）：{entry.content}");
        }
        if (available.Count > 0) return (null, string.Join("\n", available));
        return (knownTopic ? "这部分游戏背景资料暂未开放。" : TopicHint, null);
    }

    [Serializable]
    private sealed class Catalog
    {
        public string[] overviewKeywords;
        public Control[] controls;
        public Background[] background;
    }

    [Serializable]
    private sealed class Control
    {
        public string action;
        public string[] keywords;
        public string instruction;
        [NonSerialized] public InputAction binding;
    }

    [Serializable]
    private sealed class Background
    {
        public string id;
        public string title;
        public string[] keywords;
        public bool placeholder = true;
        public string content;
        public List<StoryCondition> conditions;
    }
}
