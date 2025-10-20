using UnityEngine;
using UnityEngine.Audio;
using System.Collections.Generic;
using System; // Array.Findを使うために必要

/// <summary>
/// BGMとSEの再生・管理を行うシングルトンクラス
/// </summary>
public class AudioManager : MonoBehaviour
{
    // シングルトンインスタンス
    public static AudioManager Instance { get; private set; }

    [Header("■ Audio Mixer")]
    [SerializeField] private AudioMixer audioMixer; // 音量調整に使用するAudioMixer

    [Header("■ Audio Sources")]
    [SerializeField] private AudioSource bgmSource; // BGM再生用のAudioSource
    [SerializeField] private AudioSource seSource;  // SE再生用のAudioSource

    [Header("■ Audio Clip Lists")]
    [SerializeField] private List<Sound> bgmList; // BGMのリスト
    [SerializeField] private List<Sound> seList;  // SEのリスト

    // AudioMixerのボリュームを操作するためのキー
    public const string BGM_VOLUME_KEY = "BGM_Volume";
    public const string SE_VOLUME_KEY = "SE_Volume";

    private void Awake()
    {
        // シングルトンパターンの実装
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // シーンをまたいで存在させる
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// BGMを再生します
    /// </summary>
    /// <param name="name">再生したいBGMの名前</param>
    public void PlayBGM(string name)
    {
        // 名前に一致するSoundをリストから探す
        Sound sound = bgmList.Find(s => s.name == name);
        if (sound == null)
        {
            Debug.LogWarning("BGM: " + name + " が見つかりません。");
            return;
        }

        bgmSource.clip = sound.clip;
        bgmSource.loop = true; // BGMはループ再生
        bgmSource.Play();
    }

    /// <summary>
    /// BGMを停止します
    /// </summary>
    public void StopBGM()
    {
        bgmSource.Stop();
    }

    /// <summary>
    /// SEを再生します
    /// </summary>
    /// <param name="name">再生したいSEの名前</param>
    public void PlaySE(string name)
    {
        // 名前に一致するSoundをリストから探す
        Sound sound = seList.Find(s => s.name == name);
        if (sound == null)
        {
            Debug.LogWarning("SE: " + name + " が見つかりません。");
            return;
        }
        
        // PlayOneShotで再生することで、複数のSEが重なって鳴らせる
        seSource.PlayOneShot(sound.clip);
    }

    /// <summary>
    /// BGMの音量を設定します
    /// </summary>
    /// <param name="volume">音量 (0.0 to 1.0)</param>
    public void SetBGMVolume(float volume)
    {
        // 0~1の値をデシベルに変換
        float db = Mathf.Clamp(Mathf.Log10(volume) * 20f, -80f, 0f);
        audioMixer.SetFloat(BGM_VOLUME_KEY, db);
    }

    /// <summary>
    /// SEの音量を設定します
    /// </summary>
    /// <param name="volume">音量 (0.0 to 1.0)</param>
    public void SetSEVolume(float volume)
    {
        float db = Mathf.Clamp(Mathf.Log10(volume) * 20f, -80f, 0f);
        audioMixer.SetFloat(SE_VOLUME_KEY, db);
    }
}


/// <summary>
/// 音源（AudioClip）とその名前を管理するクラス
/// </summary>
[System.Serializable]
public class Sound
{
    public string name;   // 音源の名前
    public AudioClip clip; // オーディオクリップ
}