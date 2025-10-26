using System.Diagnostics;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ReloadSceneOnClick : MonoBehaviour
{
    // 可以在Inspector中手动指定按钮（如果脚本不挂载在按钮上）
    [SerializeField] private Button reloadButton;

    /// <summary>
    /// 重新加载当前场景
    /// </summary>
    public void ReloadCurrentScene()
    {
        // 获取当前激活的场景
        Scene currentScene = SceneManager.GetActiveScene();

        // 重新加载当前场景
        SceneManager.LoadScene(currentScene.buildIndex);

        // 可选：如果需要重新加载场景时重置时间尺度（比如暂停游戏后恢复）
        Time.timeScale = 1f;
    }
}