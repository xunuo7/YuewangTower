using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Print_Button : MonoBehaviour
{
    public GameObject Scroll;
    [SerializeField] private China_CTR pottery;
    [SerializeField] private SkinnedMeshRenderer china_Renderer;
    [SerializeField] private Button[] choices;
    [SerializeField] private Material clay;
    [SerializeField] private Material[] glazes;
    [SerializeField] private TMP_Text selectionLabel;
    private MaterialPropertyBlock appearance;
    private static readonly int Glazed = Shader.PropertyToID("_Glazed");
    private static readonly int Crack = Shader.PropertyToID("_KeepCrack");
    private static readonly int Heat = Shader.PropertyToID("_KilnHeat");
    private static readonly string[] GlazeNames = { "青釉素盏", "水波雨纹", "流云纹" };
    private float glazeAmount;
    private float heat;
    public int SelectedIndex { get; private set; } = -1;
    public bool HasSelection => SelectedIndex >= 0;
    public string SelectedName => HasSelection ? GlazeNames[SelectedIndex] : "尚未选釉";

    private void Awake()
    {
        appearance = new MaterialPropertyBlock();
        for (int i = 0; i < choices.Length; i++)
        {
            int index = i;
            choices[i].onClick.AddListener(() => SelectGlaze(index));
        }
    }

    public void ResetSelection()
    {
        SelectedIndex = -1;
        glazeAmount = 0;
        heat = 0;
        Scroll.SetActive(false);
        selectionLabel.text = "请选择一种釉色";
        foreach (var choice in choices)
            choice.GetComponent<Image>().color = Color.clear;
        china_Renderer.sharedMaterial = clay;
        ApplyAppearance();
    }

    public void SelectGlaze(int index)
    {
        if (pottery.State != China_CTR.china_State.paint || pottery.isGameOver || index < 0 || index >= glazes.Length) return;
        SelectedIndex = index;
        glazeAmount = 0;
        china_Renderer.sharedMaterial = glazes[index];
        selectionLabel.text = "已选 · " + SelectedName;
        for (int i = 0; i < choices.Length; i++)
            choices[i].GetComponent<Image>().color = i == index ? new Color(.55f, .3f, .2f, .13f) : Color.clear;
        ApplyAppearance();
    }

    private void Update()
    {
        if (!HasSelection || glazeAmount >= 1) return;
        glazeAmount = Mathf.MoveTowards(glazeAmount, 1, Time.deltaTime / .4f);
        ApplyAppearance();
    }

    public void SetHeat(float value) { heat = value; ApplyAppearance(); }

    private void ApplyAppearance()
    {
        appearance.SetFloat(Glazed, glazeAmount);
        appearance.SetFloat(Crack, pottery.KeepCrack ? 1 : 0);
        appearance.SetFloat(Heat, heat);
        china_Renderer.SetPropertyBlock(appearance);
    }
}
