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
        yueWangDialogues.OnDialogueFinished += LeaveForRitual;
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
        yueWangDialogues.OnDialogueFinished -= LeaveForRitual;
        IsRunning = TowerTeleportManager.Instance.TryTeleport(0, ContinueRitual);
        if (IsRunning)
            StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.YUEWANG_TALKED, true);
    }

    private void ContinueRitual()
    {
        var story = StoryProgressionManager.Instance;
        if (story.GetFlag(StoryFlagKeys.CUTSCENE2_TRIGGERED)) StartRainOrEnd();
        else CutsceneService.Skip(() =>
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

    private void FinishRitual() => CutsceneService.Skip(() =>
    {
        StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.TOWER_STORY_COMPLETED, true);
        IsRunning = false;
    });

    private void OnDestroy()
    {
        if (yueWangDialogues != null) yueWangDialogues.OnDialogueFinished -= LeaveForRitual;
    }
}
