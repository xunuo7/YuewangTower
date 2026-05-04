using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class VoiceInputs : MonoBehaviour
{
    public int m_RecordingLength = 5;

    public AudioClip recording;

#if UNITY_WEBGL && !UNITY_EDITOR
    [SerializeField] private SignalManager signalManager;
#endif

    public void StartRecordAudio()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        signalManager.onAudioClipDone = null;
        signalManager.StartRecordBinding();
#else
        if (Microphone.devices.Length == 0)
            return;

        string deviceName = Microphone.devices[0];
        for (int i = 0; i < Microphone.devices.Length; i++)
        {
            string name = Microphone.devices[i];
            if (!name.Contains("虚拟") && !name.Contains("Virtual") && !name.Contains("VoiceMeeter"))
            {
                deviceName = name;
                break;
            }
        }

        recording = Microphone.Start(deviceName, false, m_RecordingLength, 16000);
#endif
    }

    public void StopRecordAudio(Action<AudioClip> _callback)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        signalManager.onAudioClipDone += _callback;
        signalManager.StopRecordBinding();
#else
        StartCoroutine(StopRecordingCoroutine(_callback));
#endif
    }

    private IEnumerator StopRecordingCoroutine(Action<AudioClip> _callback)
    {
        Microphone.End(null);
        yield return new WaitForSeconds(0.1f);
        _callback(recording);
    }
}