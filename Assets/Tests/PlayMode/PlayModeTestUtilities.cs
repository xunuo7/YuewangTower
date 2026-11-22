using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class PlayModeTestUtilities
{
    private static readonly string[] PersistentManagerTypeNames =
    {
        "GameFlowManager",
        "BrushGameManager",
        "StoryProgressionManager",
        "NPCGameStateManager",
        "OptimizedSceneManager",
        "SceneTransitionManager",
        "TowerTeleportManager"
    };

    public static IEnumerator LoadFreshMainScene()
    {
        Time.timeScale = 1f;
        PlayerControlGate.Reset();

        var objectsToDestroy = new HashSet<GameObject>();
        foreach (MonoBehaviour component in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID))
        {
            if (component != null && Array.IndexOf(PersistentManagerTypeNames, component.GetType().Name) >= 0)
            {
                objectsToDestroy.Add(component.gameObject);
            }
        }

        foreach (GameObject gameObject in objectsToDestroy)
        {
            UnityEngine.Object.Destroy(gameObject);
        }

        if (objectsToDestroy.Count > 0)
        {
            yield return null;
        }

        AsyncOperation loadOperation = SceneManager.LoadSceneAsync("MainScene", LoadSceneMode.Single);
        Assert.That(loadOperation, Is.Not.Null, "无法开始加载 MainScene。");
        yield return loadOperation;
        yield return null;

        Scene mainScene = SceneManager.GetSceneByName("MainScene");
        Assert.That(mainScene.IsValid() && mainScene.isLoaded, Is.True, "MainScene 未成功加载。");
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("MainScene"));
    }

    public static IEnumerator CompletePottery()
    {
        var pottery = FindComponent("China_CTR");
        var camera = GetPrivateField<Camera>(pottery, "workCamera");
        var bones = GetPrivateField<Transform[]>(pottery, "ListBones");
        for (int i = 0; i < 10; i++)
        {
            Vector2 point = camera.WorldToScreenPoint(bones[4 + i].position);
            InvokePublicMethod(pottery, "ShapeAt", point, i < 5 ? 1f : -1f, .2f);
        }
        Assert.That(GetProperty<bool>(pottery, "CanGlaze"), Is.True);
        InvokePublicMethod(pottery, "BeginGlaze");
        InvokePublicMethod(FindComponent("Print_Button"), "SelectGlaze", 0);
        SetPrivateField(FindComponent("Fire"), "duration", .2f);
        InvokePublicMethod(pottery, "BeginFire");
        yield return WaitForCondition(() => GetPrivateField<GameObject>(FindComponent("Compelete_End"), "End").activeSelf, 4, "真实制陶工序未到达结算");
    }

    public static MonoBehaviour FindComponent(string typeName)
    {
        foreach (MonoBehaviour component in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID))
        {
            if (component != null && component.GetType().Name == typeName)
            {
                return component;
            }
        }

        return null;
    }

    public static T GetProperty<T>(object target, string propertyName)
    {
        PropertyInfo property = target.GetType().GetProperty(
            propertyName,
            BindingFlags.Instance | BindingFlags.Public);
        Assert.That(property, Is.Not.Null, $"未找到公开属性 {propertyName}。");
        return (T)property.GetValue(target);
    }

    public static T GetPrivateField<T>(object target, string fieldName)
    {
        FieldInfo field = target.GetType().GetField(
            fieldName,
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"未找到私有字段 {fieldName}。");
        return (T)field.GetValue(target);
    }

    public static void SetPrivateField<T>(object target, string fieldName, T value)
    {
        FieldInfo field = target.GetType().GetField(
            fieldName,
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"未找到私有字段 {fieldName}。");
        field.SetValue(target, value);
    }

    public static void InvokePublicMethod(object target, string methodName, params object[] arguments)
    {
        MethodInfo method = target.GetType().GetMethod(
            methodName,
            BindingFlags.Instance | BindingFlags.Public);
        Assert.That(method, Is.Not.Null, $"未找到公开方法 {methodName}。");
        method.Invoke(target, arguments);
    }

    public static IEnumerator WaitForCondition(Func<bool> condition, float timeoutSeconds, string failureMessage)
    {
        float timeoutAt = Time.realtimeSinceStartup + timeoutSeconds;
        while (!condition() && Time.realtimeSinceStartup < timeoutAt)
        {
            yield return null;
        }

        Assert.That(condition(), Is.True, failureMessage);
    }
}
