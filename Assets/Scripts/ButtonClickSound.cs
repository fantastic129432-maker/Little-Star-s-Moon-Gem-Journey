using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Audio;

[RequireComponent(typeof(Button))] // 强制要求挂载对象有Button组件，避免遗漏
public class ButtonClickSound : MonoBehaviour
{
    [Header("音效设置")]
    [Tooltip("点击按钮时播放的音效")]
    [SerializeField] private AudioClip clickSound; // 点击音效资源

    [Tooltip("音效音量（0-1）")]
    [Range(0f, 1f)]
    [SerializeField] private float soundVolume = 0.8f; // 音效音量

    private Button targetButton; // 自身的按钮组件
    private AudioSource audioSource; // 用于播放音效的音频源


    private void Awake()
    {
        // 获取自身的Button组件
        targetButton = GetComponent<Button>();

        // 自动添加AudioSource组件（如果没有的话）
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        // 配置AudioSource属性（不循环、不自动播放）
        audioSource.loop = false;
        audioSource.playOnAwake = false;
        audioSource.volume = soundVolume;
    }


    private void OnEnable()
    {
        // 确保按钮存在时，绑定点击事件（OnEnable中绑定避免重复绑定）
        if (targetButton != null)
        {
            targetButton.onClick.AddListener(PlayClickSound);
        }
        else
        {
            Debug.LogError("当前对象没有Button组件！请检查挂载对象", this);
        }
    }


    private void OnDisable()
    {
        // 取消事件绑定（避免对象禁用后仍触发）
        if (targetButton != null)
        {
            targetButton.onClick.RemoveListener(PlayClickSound);
        }
    }


    /// <summary>
    /// 播放点击音效
    /// </summary>
    private void PlayClickSound()
    {
        // 检查音效资源是否存在
        if (clickSound != null && audioSource != null)
        {
            // 播放一次音效（使用PlayOneShot避免打断其他音效）
            audioSource.PlayOneShot(clickSound, soundVolume);
        }
        else if (clickSound == null)
        {
            Debug.LogWarning("未设置点击音效资源！请在Inspector中赋值", this);
        }
    }
}