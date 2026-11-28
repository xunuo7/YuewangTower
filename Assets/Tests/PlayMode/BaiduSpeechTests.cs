using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.Networking;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class BaiduSpeechTests
{
    private const string HardwareTestEnvironment = "YUEWANG_MICROPHONE_TEST";
    private const string LiveTestEnvironment = "YUEWANG_SPEECH_LIVE_TEST";
    private const string OfficialSample = "https://platform.bj.bcebos.com/sdk/asr/asr_doc/doc_download_files/16k.pcm";

    [UnityTest]
    public IEnumerator ChatVoiceButtonIsBoundAndShortPressRecoversWithoutARequest()
    {
        if (Environment.GetEnvironmentVariable(HardwareTestEnvironment) != "1") Assert.Ignore("Hardware microphone test is opt-in.");
        if (Microphone.devices.Length == 0) Assert.Ignore("No microphone is available.");
        yield return PlayModeTestUtilities.LoadFreshMainScene();
        var scenes = PlayModeTestUtilities.FindComponent("OptimizedSceneManager");
        PlayModeTestUtilities.SetPrivateField(scenes, "useSceneTransition", false);
        PlayModeTestUtilities.SetPrivateField(scenes, "showLoadingScreen", false);
        PlayModeTestUtilities.SetPrivateField(scenes, "minLoadDelay", 0f);
        PlayModeTestUtilities.InvokePublicMethod(scenes, "LoadSubScene", "ChatScene");
        yield return PlayModeTestUtilities.WaitForCondition(() =>
            !PlayModeTestUtilities.GetProperty<bool>(scenes, "IsTransitioning") &&
            PlayModeTestUtilities.GetProperty<string>(scenes, "CurrentSubScene") == "ChatScene", 60, "ChatScene 未加载");
        var chat = PlayModeTestUtilities.FindComponent("ChatManager");
        var service = PlayModeTestUtilities.GetPrivateField<MonoBehaviour>(chat, "speech");
        Assert.That(service.GetType().Name, Is.EqualTo("BaiduSpeechService"));
        Assert.That(service.isActiveAndEnabled, Is.True);
        var button = PlayModeTestUtilities.GetPrivateField<Button>(chat, "m_VoiceInputBotton");
        var trigger = button.GetComponent<EventTrigger>();
        Assert.That(trigger.triggers.Any(e => e.eventID == EventTriggerType.PointerDown), Is.True);
        Assert.That(trigger.triggers.Any(e => e.eventID == EventTriggerType.PointerUp), Is.True);
        var data = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
        ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerDownHandler);
        Assert.That(PlayModeTestUtilities.GetPrivateField<bool>(chat, "recordingVoice"), Is.True);
        ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerUpHandler);
        Assert.That(PlayModeTestUtilities.GetPrivateField<bool>(chat, "recordingVoice"), Is.False);
        Assert.That(PlayModeTestUtilities.GetPrivateField<bool>(chat, "recognizingVoice"), Is.False);
        Assert.That(button.interactable, Is.True);
        var tips = PlayModeTestUtilities.GetPrivateField<MonoBehaviour>(chat, "m_RecordTips");
        Assert.That(PlayModeTestUtilities.GetProperty<string>(tips, "text"), Does.Contain("录音太短"));
        Assert.That(PlayModeTestUtilities.GetProperty<bool>(service, "TokenReady"), Is.False, "短录音不应上传或请求鉴权");
        Debug.Log("CHAT_VOICE_BUTTON_BINDING_AND_SHORT_PRESS_OK");
    }

    [UnityTest]
    public IEnumerator HardwareRecordingIsTrimmedToHeldDuration()
    {
        if (Environment.GetEnvironmentVariable(HardwareTestEnvironment) != "1") Assert.Ignore("Hardware microphone test is opt-in.");
        if (Microphone.devices.Length == 0) Assert.Ignore("No microphone is available.");
        var type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("VoiceInputs")).First(t => t != null);
        var go = new GameObject("VoiceHardwareTest");
        var input = (MonoBehaviour)go.AddComponent(type);
        AudioClip captured = null;
        try
        {
            bool started = (bool)type.GetMethod("StartRecordAudio").Invoke(input, null);
            Assert.That(started, Is.True, PlayModeTestUtilities.GetProperty<string>(input, "LastError"));
            yield return new WaitForSecondsRealtime(.6f);
            Action<AudioClip> callback = clip => captured = clip;
            type.GetMethod("StopRecordAudio").Invoke(input, new object[] { callback });
            Assert.That(captured, Is.Not.Null, PlayModeTestUtilities.GetProperty<string>(input, "LastError"));
            Assert.That(captured.length, Is.InRange(.2f, 2f), "上传片段应为实际按住时长，而非固定的 5 秒缓冲区");
            Assert.That(captured.frequency, Is.GreaterThan(0));
            float[] samples = new float[captured.samples * captured.channels];
            Assert.That(captured.GetData(samples, 0), Is.True);
            Debug.Log($"MICROPHONE_CAPTURE_OK length={captured.length:F3} rate={captured.frequency} channels={captured.channels} peak={samples.Max(v => Mathf.Abs(v)):F4}");
        }
        finally
        {
            if (captured != null) UnityEngine.Object.Destroy(captured);
            UnityEngine.Object.Destroy(go);
        }
    }

    [UnityTest]
    public IEnumerator OfficialSampleRecognizesWithConfiguredService()
    {
        if (Environment.GetEnvironmentVariable(LiveTestEnvironment) != "1") Assert.Ignore("Live Baidu API test is opt-in.");
        var type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("BaiduSpeechService")).First(t => t != null);
        var go = new GameObject("BaiduLiveSampleTest");
        var speech = (MonoBehaviour)go.AddComponent(type);
        AudioClip clip = null;
        try
        {
            yield return (IEnumerator)type.GetMethod("EnsureToken").Invoke(speech, null);
            Assert.That(PlayModeTestUtilities.GetProperty<bool>(speech, "TokenReady"), Is.True,
                PlayModeTestUtilities.GetProperty<string>(speech, "LastError"));
            byte[] bytes;
            using (var request = UnityWebRequest.Get(OfficialSample))
            {
                request.timeout = 20;
                yield return request.SendWebRequest();
                Assert.That(request.result, Is.EqualTo(UnityWebRequest.Result.Success));
                bytes = request.downloadHandler.data;
            }
            float[] samples = new float[bytes.Length / 2];
            for (int i = 0; i < samples.Length; i++) samples[i] = (short)(bytes[i * 2] | bytes[i * 2 + 1] << 8) / 32768f;
            clip = AudioClip.Create("BaiduOfficialSample", samples.Length, 1, 16000, false);
            clip.SetData(samples, 0);
            bool complete = false;
            string recognized = null;
            Action<string> result = text => { recognized = text; complete = true; };
            type.GetMethod("RecognizeAudio").Invoke(speech, new object[] { clip, result });
            yield return PlayModeTestUtilities.WaitForCondition(() => complete, 35, "百度识别没有返回");
            Assert.That(recognized, Is.Not.Null.And.Not.Empty, PlayModeTestUtilities.GetProperty<string>(speech, "LastError"));
            Debug.Log("BAIDU_LIVE_SAMPLE_OK result=" + recognized);
        }
        finally
        {
            if (clip != null) UnityEngine.Object.Destroy(clip);
            UnityEngine.Object.Destroy(go);
        }
    }

    [Test]
    public void Stereo48kAudioIsConvertedTo16kMonoPcm16()
    {
        var type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("BaiduSpeechService")).First(t => t != null);
        var clip = AudioClip.Create("StereoTest", 4800, 2, 48000, false);
        try
        {
            float[] samples = new float[9600];
            for (int i = 0; i < 4800; i++) { samples[i * 2] = .25f; samples[i * 2 + 1] = .75f; }
            clip.SetData(samples, 0);
            var pcm = (byte[])type.GetMethod("EncodePcm16", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { clip });
            Assert.That(pcm.Length, Is.EqualTo(3200), "0.1 秒 16kHz 单声道 PCM16 应为 3200 字节");
            Assert.That(BitConverter.ToInt16(pcm, 0), Is.EqualTo(16383).Within(1), "左右声道应合成为单声道");
            Assert.That(BitConverter.ToInt16(pcm, pcm.Length - 2), Is.EqualTo(16383).Within(1));
        }
        finally { UnityEngine.Object.DestroyImmediate(clip); }
    }

    [UnityTest]
    public IEnumerator MissingCredentialsReturnFailureInsteadOfWaitingForever()
    {
        var type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("BaiduSpeechService")).First(t => t != null);
        var go = new GameObject("BaiduSpeechMissingConfigTest");
        var speech = (MonoBehaviour)go.AddComponent(type);
        PlayModeTestUtilities.SetPrivateField<object>(speech, "config", null);
        var clip = AudioClip.Create("VoiceTest", 3200, 1, 16000, false);
        try
        {
            int callbacks = 0;
            Action<string> result = text => { Assert.That(text, Is.Null); callbacks++; };
            type.GetMethod("RecognizeAudio").Invoke(speech, new object[] { clip, result });
            yield return PlayModeTestUtilities.WaitForCondition(() => callbacks > 0, 2, "缺少配置时不应无限显示识别中");
            Assert.That(callbacks, Is.EqualTo(1));
            Assert.That(PlayModeTestUtilities.GetProperty<string>(speech, "LastError"), Does.Contain("baidu"));
        }
        finally { UnityEngine.Object.Destroy(clip); UnityEngine.Object.Destroy(go); }
    }
}
