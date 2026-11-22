using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Compelete_End : MonoBehaviour
{
    [SerializeField] private Print_Button print_Button;
    [SerializeField] private China_CTR chinaCTR;
    [SerializeField] private Fire kiln;
    [SerializeField] private GameObject End;
    [SerializeField] private Button end_Button;
    [SerializeField] private Button retryButton;
    [SerializeField] private TMP_Text resultText;
    private void Start()
    {
        End.SetActive(false);
        end_Button.onClick.AddListener(() => OptimizedSceneManager.Instance.ReturnToMainScene());
        retryButton.onClick.AddListener(Reset);
    }
    public void OnEnd()
    {
        if (chinaCTR.isGameOver || !kiln.IsFinished) return;
        chinaCTR.isGameOver = true;
        StartCoroutine(ShowEndDelay());
    }

    private void LateUpdate()
    {
        if (End.activeSelf && !GameplayOverlay.IsSceneVisible(gameObject.scene)) End.SetActive(false);
    }
    private IEnumerator ShowEndDelay()
    {
        yield return new WaitForSeconds(.5f);
        print_Button.Scroll.SetActive(false);
        resultText.text = "「" + print_Button.SelectedName + "」已出窑\n" +
            (chinaCTR.KeepCrack ? "保留了旧盏的裂纹。" : "新盏表面完整。") +
            "\n\n返回制陶坊后，可带着祈雨陶盏与奉越王书登楼。";
        End.SetActive(true);
        GameFlowManager.Instance?.PauseGame();
        var story = StoryProgressionManager.Instance;
        if (story != null && !story.GetFlag(StoryFlagKeys.CHINA_SCENE_COMPLETED))
        {
            story.SetFlag(StoryFlagKeys.POTTERY_CUTSCENE_PENDING, true);
            story.SetFlag(StoryFlagKeys.CHINA_SCENE_COMPLETED, true);
        }
    }
    public void Reset()
    {
        GameFlowManager.Instance?.ResetTimeScale();
        OptimizedSceneManager.Instance.ReloadCurrentSubScene();
    }
}
