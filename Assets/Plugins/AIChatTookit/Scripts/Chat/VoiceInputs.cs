using System;
using UnityEngine;

public class VoiceInputs : MonoBehaviour
{
    public int m_RecordingLength = 5;
    public AudioClip recording;
    public string LastError { get; private set; }
    private string deviceName;
    private float recordingStarted;
#if UNITY_WEBGL && !UNITY_EDITOR
    [SerializeField] private SignalManager signalManager;
#endif

    public bool StartRecordAudio()
    {
        LastError = null;
#if UNITY_WEBGL && !UNITY_EDITOR
        if (signalManager == null) { LastError = "录音组件未绑定。"; return false; }
        signalManager.onAudioClipDone = null;
        signalManager.StartRecordBinding();
        return true;
#else
        if (Microphone.devices.Length == 0) { LastError = "未检测到麦克风，请连接设备并允许麦克风访问。"; return false; }
        deviceName = Microphone.devices[0];
        foreach (string name in Microphone.devices)
            if (!name.Contains("虚拟") && !name.Contains("Virtual") && !name.Contains("VoiceMeeter")) { deviceName = name; break; }
        try
        {
            recordingStarted = Time.realtimeSinceStartup;
            recording = Microphone.Start(deviceName, false, m_RecordingLength, 16000);
        }
        catch (UnityException) { LastError = "无法开启麦克风，请检查系统麦克风权限。"; return false; }
        if (recording != null) return true;
        LastError = "麦克风未能开始录音。";
        return false;
#endif
    }

    public void StopRecordAudio(Action<AudioClip> callback)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        signalManager.onAudioClipDone += callback;
        signalManager.StopRecordBinding();
#else
        if (recording == null) { callback(null); return; }
        // GetPosition must be read from the same device before End resets its recording cursor.
        int frames = Microphone.GetPosition(deviceName);
        if (frames == 0 && Time.realtimeSinceStartup - recordingStarted >= recording.length) frames = recording.samples;
        Microphone.End(deviceName);
        if (frames < recording.frequency / 5)
        {
            Destroy(recording); recording = null;
            LastError = "录音太短，请按住按钮说完一句话再松开。";
            callback(null);
            return;
        }
        float[] samples = new float[frames * recording.channels];
        recording.GetData(samples, 0);
        var clip = AudioClip.Create("VoiceInput", frames, recording.channels, recording.frequency, false);
        clip.SetData(samples, 0);
        Destroy(recording); recording = null;
        callback(clip);
#endif
    }

    private void OnDisable()
    {
#if !UNITY_WEBGL || UNITY_EDITOR
        if (recording == null) return;
        Microphone.End(deviceName);
        Destroy(recording); recording = null;
#endif
    }
}