using System.Collections;
using UnityEngine;

public class YueWangTowerInteraction : MonoBehaviour
{
    [SerializeField] private DialoguesModern yueWangDialogues;
    [SerializeField] private string yueWangDialogueFile;
    [SerializeField] private string yueWangReturnDialogueFile;
    [SerializeField] private bool enableRainAfterCutscene2 = true;
    [SerializeField] private float rainDuration = 5f;
    [SerializeField] private bool useRandomRainParams = true;
    [SerializeField] private float fixedRainIntensity = 0.7f;

    public bool IsRunning { get; private set; }

    private void OnEnable() => yueWangDialogues.OnDialogueFinished += OnAudienceFinished;

    private void OnDisable() => yueWangDialogues.OnDialogueFinished -= OnAudienceFinished;

    private void OnAudienceFinished()
    {
        if (TowerTeleportManager.Instance.CurrentTowerLevel > 0)
            StartCoroutine(ExitAfterDialogue());
    }

    private IEnumerator ExitAfterDialogue()
    {
        // 对话回调先于 NPC 释放交互锁；等关闭流程结束再使用现有传送入口。
        yield return null;
        if (StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.TOWER_STORY_COMPLETED))
            TowerTeleportManager.Instance.TeleportToExit();
        else LeaveForRitual();
    }

    public bool TryStartAtExit()
    {
        var story = StoryProgressionManager.Instance;
        if (IsRunning || story.GetFlag(StoryFlagKeys.TOWER_STORY_COMPLETED)) return false;

        if (story.GetFlag(StoryFlagKeys.YUEWANG_TALKED))
        {
            LeaveForRitual();
            return true;
        }

        string file = story.GetFlag(StoryFlagKeys.YUEWANG_TRUTH_HEARD)
            ? yueWangReturnDialogueFile : yueWangDialogueFile;
        yueWangDialogues.gameObject.SetActive(true);
        yueWangDialogues.LoadDialoguesFromFile(file);
        if (!yueWangDialogues.IsDialogueActive)
        {
            yueWangDialogues.gameObject.SetActive(false);
            return true;
        }

        IsRunning = true;
        return true;
    }

    public void ResumeFromCheckpoint()
    {
        var story = StoryProgressionManager.Instance;
        if (IsRunning || !story.GetFlag(StoryFlagKeys.YUEWANG_TALKED) ||
            story.GetFlag(StoryFlagKeys.TOWER_STORY_COMPLETED)) return;

        if (TowerTeleportManager.Instance.CurrentTowerLevel > 0) LeaveForRitual();
        else
        {
            IsRunning = true;
            ContinueRitual();
        }
    }

    private void LeaveForRitual()
    {
        IsRunning = TowerTeleportManager.Instance.TryTeleport(0, ContinueRitual);
        if (IsRunning)
            StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.YUEWANG_TALKED, true);
    }

    private void ContinueRitual()
    {
        var story = StoryProgressionManager.Instance;
        if (story.GetFlag(StoryFlagKeys.CUTSCENE2_TRIGGERED)) StartRainOrEnd();
        else CutsceneService.PlayRitual(() =>
        {
            story.SetFlag(StoryFlagKeys.CUTSCENE2_TRIGGERED, true);
            StartRainOrEnd();
        });
    }

    private void StartRainOrEnd()
    {
        if (!enableRainAfterCutscene2)
        {
            FinishRitual();
            return;
        }

        var rain = RainEffectController.Instance;
        if (rain == null)
        {
            StartCoroutine(WaitForRainDuration());
            return;
        }

        float intensity = useRandomRainParams ? rain.GenerateRandomIntensity() : fixedRainIntensity;
        rain.StartRain(intensity, rainDuration, FinishRitual);
    }

    private IEnumerator WaitForRainDuration()
    {
        yield return new WaitForSeconds(rainDuration);
        FinishRitual();
    }

    private void FinishRitual()
    {
        StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.TOWER_STORY_COMPLETED, true);
        IsRunning = false;
    }

}
