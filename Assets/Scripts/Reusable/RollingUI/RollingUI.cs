using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 旋转轮播UI - 3D风格的选项选择界面
/// 支持左右旋转、透明度渐变、缩放动画
/// </summary>
public class RollingUI : MonoBehaviour
{
    [Header("UI按钮")]
    public Button RB;                    // 向右旋转按钮
    public Button LB;                    // 向左旋转按钮

    [Header("视觉组件")]
    Text[] levelText;                   // 选项文本组件数组
    Image[] border;                      // 选项边框组件数组

    [Header("颜色设置")]
    [ColorUsage(true, false)]
    public Color originColor;            // 默认边框颜色
    [ColorUsage(true, false)]
    public Color firstColor;             // 选中项边框颜色

    [Header("选项配置")]
    public GameObject optionPrefab;      // 选项预制体（需包含Text和Image子组件）
    public Transform OptionGroup;        // 选项的父物体
    Transform[] options;                 // 选项数组
    CanvasGroup[] cg;                    // CanvasGroup数组（控制透明度）
    [Range(0, 20)]
    public int optionNum;                // 选项数量
    float halfNum;                       // 选项数量的一半

    [Header("位置管理")]
    Dictionary<Transform, Vector3> PosDic = new Dictionary<Transform, Vector3>();     // 选项当前位置字典
    Dictionary<Transform, int> SiblingDic = new Dictionary<Transform, int>();       // 选项层级索引字典

    Vector3 center = Vector3.zero;       // 旋转中心点

    [Header("运动参数")]
    public float R = 500f;              // 旋转半径
    [Range(1f, 10f)]
    public float speed;                 // 旋转速度
    public float yOffset;               // Y轴偏移量（用于弧形排列）
    [Range(0, 1)]
    public float minAlpha;              // 最小透明度（最远项）
    [Range(1, 5)]
    public float firstS;                // 选中项缩放大小
    [Range(0, 1)]
    public float minS;                 // 最小缩放大小（最远项）
    [Range(0, 1)]
    public float tempS;                // 临时缩放值
    [Range(0, 0.5f)]
    public float smoothSTime;          // 缩放平滑时间

    Coroutine currentPIE;              // 当前移动协程
    Coroutine[] SIE2;                  // 所有缩放协程数组

    int first;                          // 当前选中项索引

    /// <summary>
    /// 选项选中回调事件
    /// 参数：选中的选项索引
    /// </summary>
    public System.Action<int> OnOptionSelected;

    private void Awake()
    {
        if (optionPrefab == null || OptionGroup == null)
        {
            Debug.LogError("RollingUI: optionPrefab 或 OptionGroup 未设置");
            return;
        }

        // 根据选项数量实例化预制体
        for (int i = 0; i < optionNum; i++)
        {
            GameObject go = Object.Instantiate(optionPrefab, Vector3.zero, Quaternion.identity, OptionGroup);
            go.name = i.ToString();
        }

        halfNum = optionNum / 2;
        options = new Transform[optionNum];
        cg = new CanvasGroup[optionNum];
        border = new Image[optionNum];
        SIE2 = new Coroutine[optionNum];
        levelText = OptionGroup.GetComponentsInChildren<Text>();

        // 初始化每个选项的组件引用和基础属性
        for (int i = 0; i < optionNum; i++)
        {
            options[i] = OptionGroup.GetChild(i);
            cg[i] = options[i].GetComponent<CanvasGroup>();
            levelText[i].text = $"选项 {i + 1}";
            border[i] = options[i].GetChild(1).GetComponent<Image>();
            SetBorderColor(i, originColor);
        }

        // 初始化位置、层级、透明度、缩放
        InitPos();
        InitSibling();
        SetAlpha();
        SetScale();

        // 将选项组居中对齐
        StartCoroutine(AlignCenter());

        // 设置首个选项为选中状态
        first = 0;
        SetFirst();

        // 绑定按钮事件
        RB.onClick.AddListener(ClickRight);
        LB.onClick.AddListener(ClickLeft);
    }

    /// <summary>
    /// 将选项组垂直居中
    /// 考虑选中项的缩放大小进行补偿
    /// </summary>
    IEnumerator AlignCenter()
    {
        // 等待所有缩放动画完成
        for (int i = 0; i < optionNum; i++)
        {
            if (SIE2[i] != null)
            {
                yield return SIE2[i];
            }
        }

        // 获取首个选项的高度一半
        float a = options[0].GetComponent<RectTransform>().rect.height * options[0].localScale.x / 2f;

        if (optionNum % 2 == 0)  // 偶数个选项
        {
            float b = options[(int)halfNum].GetComponent<RectTransform>().rect.height * options[(int)halfNum].localScale.x / 2f;
            OptionGroup.localPosition = new Vector3(0, (-halfNum * yOffset + a - b) / 2f, 0);
        }
        else  // 奇数个选项
        {
            int temp = (optionNum - 1) / 2;
            float b = options[temp].GetComponent<RectTransform>().rect.height * options[temp].localScale.x / 2f;
            OptionGroup.localPosition = new Vector3(0, (-temp * yOffset + a - b) / 2f, 0);
        }
    }

    /// <summary>
    /// 初始化所有选项的位置
    /// 按圆形排列，根据索引计算角度和位置
    /// </summary>
    void InitPos()
    {
        for (int i = 0; i < optionNum; i++)
        {
            // 计算当前选项在圆上的角度
            float angle = (360.0f / (float)optionNum) * i * Mathf.Deg2Rad;
            float x = Mathf.Sin(angle) * R;      // X = sin(角度) * 半径
            float z = -Mathf.Cos(angle) * R;     // Z = -cos(角度) * 半径（负号使前方为Z正方向）

            // 计算Y轴偏移，形成弧形效果
            float y = 0;
            if (i != 0)
            {
                if (i > halfNum)
                {
                    y = (optionNum - i) * yOffset;
                }
                else
                {
                    y = i * yOffset;
                }
            }

            Vector3 temp = options[i].localPosition = new Vector3(x, y, z);
            PosDic.Add(options[i], temp);
        }
    }

    /// <summary>
    /// 初始化所有选项的层级顺序
    /// 确保在3D空间中正确的遮挡关系
    /// </summary>
    void InitSibling()
    {
        for (int i = 0; i < optionNum; i++)
        {
            if (i <= halfNum)
            {
                if (optionNum % 2 == 0)
                    options[i].SetSiblingIndex((int)halfNum - i);
                else
                    options[i].SetSiblingIndex((int)((optionNum - 1) / 2) - i);
            }
            else
            {
                options[i].SetSiblingIndex(options[optionNum - i].GetSiblingIndex());
            }
        }

        for (int i = 0; i < optionNum; i++)
        {
            SiblingDic.Add(options[i], options[i].GetSiblingIndex());
        }
    }

    /// <summary>
    /// 根据选项距离的深度（Z值）设置透明度
    /// 越靠近相机越不透明，越远越透明
    /// </summary>
    void SetAlpha()
    {
        float startz = center.z - R;  // 相机所在位置的Z值
        for (int i = 0; i < optionNum; i++)
        {
            // 透明度 = 1 - (当前Z值与起点Z值之差) / (2 * 半径) * (1 - 最小透明度)
            cg[i].alpha = 1 - Mathf.Abs(options[i].localPosition.z - startz) / (2 * R) * (1 - minAlpha);
        }
    }

    /// <summary>
    /// 根据选项距离的深度（Z值）设置缩放
    /// 越靠近相机越大，越远越小
    /// </summary>
    void SetScale()
    {
        float startz = center.z - R;
        for (int i = 0; i < optionNum; i++)
        {
            if (i == first)
            {
                // 选中项使用特殊的放大缩放
                SIE2[i] = StartCoroutine(SmoothScale(options[i], firstS));
            }
            else
            {
                // 其他项根据距离计算缩放值
                float val = 1 - Mathf.Abs(options[i].localPosition.z - startz) / (2 * R) * (1 - minS);
                SIE2[i] = StartCoroutine(SmoothScale(options[i], val));
            }
        }
    }

    /// <summary>
    /// 平滑缩放到目标值
    /// </summary>
    IEnumerator SmoothScale(Transform tf, float targetS)
    {
        float temp = 0;
        while (Mathf.Abs(tf.localScale.x - targetS) > 0.001f)
        {
            // 使用SmoothDamp实现平滑阻尼效果
            float s = Mathf.SmoothDamp(tf.localScale.x, targetS, ref temp, smoothSTime);
            tf.localScale = Vector3.one * s;
            yield return null;
        }
    }

    /// <summary>
    /// 重置所有选项的缩放为临时值
    /// </summary>
    void ResetScale()
    {
        foreach (Transform tf in options)
        {
            tf.localScale = Vector3.one * tempS;
        }
    }

    /// <summary>
    /// 设置指定选项的边框颜色
    /// </summary>
    void SetBorderColor(int i, Color c)
    {
        if (border[i] != null)
            border[i].color = c;
    }

    /// <summary>
    /// 设置当前选中项的特殊样式
    /// </summary>
    void SetFirst()
    {
        SetBorderColor(first, firstColor);  // 边框变亮
        cg[first].blocksRaycasts = true;    // 允许射线检测（可点击）
    }

    /// <summary>
    /// 旋转前重置所有选项的状态
    /// </summary>
    void Re()
    {
        cg[first].blocksRaycasts = false;   // 禁用射线检测
        ResetScale();                        // 重置缩放
        SetBorderColor(first, originColor);  // 重置边框颜色
    }

    /// <summary>
    /// 向左旋转（上一个选项）
    /// </summary>
    public void ClickLeft()
    {
        StartCoroutine(MoveLeft());
    }

    /// <summary>
    /// 向右旋转（下一个选项）
    /// </summary>
    public void ClickRight()
    {
        StartCoroutine(MoveRight());
    }

    /// <summary>
    /// 确认选择当前选项，触发回调事件
    /// </summary>
    public void SelectCurrent()
    {
        OnOptionSelected?.Invoke(first);
    }

    /// <summary>
    /// 获取当前选中项的索引
    /// </summary>
    public int GetCurrentIndex()
    {
        return first;
    }

    /// <summary>
    /// 设置指定选项的文本内容
    /// </summary>
    public void SetOptionText(int index, string text)
    {
        if (index >= 0 && index < optionNum && levelText[index] != null)
        {
            levelText[index].text = text;
        }
    }

    /// <summary>
    /// 向左移动动画
    /// 所有选项向左循环移动，最左边的选项移动到最右边
    /// </summary>
    IEnumerator MoveLeft()
    {
        // 等待当前所有动画完成
        if (currentPIE != null) yield return currentPIE;
        for (int i = 0; i < optionNum; i++)
            if (SIE2[i] != null) yield return SIE2[i];

        Re();  // 重置状态

        // 保存第一个选项的信息
        Vector3 p = PosDic[options[0]];
        int s = SiblingDic[options[0]];
        Vector3 targetP;

        // 从左到右，每个选项移动到右边选项的位置
        for (int i = 0; i < optionNum; i++)
        {
            if (i == optionNum - 1)
            {
                targetP = p;  // 最后一个移动到原来第一个的位置
                SiblingDic[options[i]] = s;
            }
            else
            {
                targetP = options[i + 1].localPosition;
                SiblingDic[options[i]] = SiblingDic[options[i + 1]];
            }
            options[i].SetSiblingIndex(SiblingDic[options[i]]);
            currentPIE = StartCoroutine(MoveToTarget(options[i], targetP));
        }

        // 更新选中索引
        if (first == 0)
            first = optionNum - 1;
        else
            first--;
        SetFirst();

        // 完成后更新透明度和缩放
        if (currentPIE != null) yield return currentPIE;
        SetAlpha();
        SetScale();
    }

    /// <summary>
    /// 向右移动动画
    /// 所有选项向右循环移动，最右边的选项移动到最左边
    /// </summary>
    IEnumerator MoveRight()
    {
        // 等待当前所有动画完成
        if (currentPIE != null) yield return currentPIE;
        for (int i = 0; i < optionNum; i++)
            if (SIE2[i] != null) yield return SIE2[i];

        Re();  // 重置状态

        // 保存最后一个选项的信息
        Vector3 p = PosDic[options[optionNum - 1]];
        int s = SiblingDic[options[optionNum - 1]];
        Vector3 targetP;

        // 从右到左，每个选项移动到左边选项的位置
        for (int i = optionNum - 1; i >= 0; i--)
        {
            if (i == 0)
            {
                targetP = p;  // 第一个移动到原来最后一个的位置
                SiblingDic[options[i]] = s;
            }
            else
            {
                targetP = options[i - 1].localPosition;
                SiblingDic[options[i]] = SiblingDic[options[i - 1]];
            }
            options[i].SetSiblingIndex(SiblingDic[options[i]]);
            currentPIE = StartCoroutine(MoveToTarget(options[i], targetP));
        }

        // 更新选中索引
        if (first == optionNum - 1)
            first = 0;
        else
            first++;
        SetFirst();

        // 完成后更新透明度和缩放
        if (currentPIE != null) yield return currentPIE;
        SetAlpha();
        SetScale();
    }

    /// <summary>
    /// 将选项移动到目标位置
    /// </summary>
    IEnumerator MoveToTarget(Transform tf, Vector3 target)
    {
        // 速度根据距离动态调整
        float tempspeed = (tf.localPosition - target).magnitude * speed;
        while (tf.localPosition != target)
        {
            tf.localPosition = Vector3.MoveTowards(tf.localPosition, target, tempspeed * Time.deltaTime);
            yield return null;
        }
        // 更新位置字典
        PosDic[tf] = target;
    }
}
