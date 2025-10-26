using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class TextDisplayer : MonoBehaviour
{
    [Header("文本设置")]
    [TextArea(5, 10)] public string fullText; // 完整文本内容
    public int maxCharPerPage = 100; // 每页最大显示字符数（建议设置大于1）
    public float typeSpeed = 0.05f; // 逐字显示速度（秒/字）

    [Header("UI引用")]
    public Text displayText; // 用于显示的文本组件（需在Inspector赋值）
    public GameObject completeIndicator; // 完成提示节点（默认隐藏）
    public Button textAreaButton; // 文本框点击区域（需在Inspector赋值）

    private int currentIndex = 0; // 当前显示到的字符索引
    private string currentDisplayText = ""; // 当前显示的文本
    private bool isTyping = false; // 是否正在逐字显示
    private bool isWaitingForClick = true; // 是否等待点击清空

    void Start()
    {

            displayText = GetComponent<UnityEngine.UI.Text>();
            textAreaButton = GetComponent<Button>();

        // 初始化检查（避免空引用）
        if (displayText == null)
        {
            Debug.LogError("请赋值displayText组件！");
            return;
        }
        if (textAreaButton == null)
        {
            Debug.LogError("请赋值textAreaButton组件！");
            return;
        }
        if (completeIndicator == null)
        {
            Debug.LogWarning("未赋值completeIndicator，完成后不会显示提示");
        }

        // 初始化UI状态
        displayText.text = "";
        if (completeIndicator != null)
            completeIndicator.SetActive(false);

        // 绑定点击事件
        textAreaButton.onClick.RemoveAllListeners(); // 清除旧事件，避免重复绑定
        textAreaButton.onClick.AddListener(OnTextAreaClicked);
    }

    public void StartText()
    {// 开始显示文本
        StartCoroutine(TypeText());
    }

    // 逐字显示文本协程（核心逻辑）
    private IEnumerator TypeText()
    {
        isTyping = true;
        isWaitingForClick = false;

        // 循环显示直到文本结束
        while (currentIndex < fullText.Length)
        {
            // 1. 添加下一个字符
            currentDisplayText += fullText[currentIndex];
            currentIndex++;
            displayText.text = currentDisplayText;

            // 调试日志：查看当前状态
            Debug.Log($"显示字符：{fullText[currentIndex - 1]}，当前长度：{currentDisplayText.Length}，总进度：{currentIndex}/{fullText.Length}");

            // 2. 检查是否达到每页限制（避免限制为0或1导致的立即暂停）
            if (currentDisplayText.Length >= maxCharPerPage && maxCharPerPage > 0)
            {
                Debug.Log($"已达每页限制（{maxCharPerPage}字），等待点击...");
                isTyping = false;
                isWaitingForClick = true;
                yield break; // 退出当前协程，等待点击后再继续
            }

            // 3. 等待下一个字符的显示时间（确保速度正常）
            yield return new WaitForSeconds(typeSpeed);
        }

        // 4. 所有文本显示完成
        isTyping = false;
        if (completeIndicator != null)
            completeIndicator.SetActive(true);
        Debug.Log("文本显示完成！");
    }

    // 文本框点击事件（清空并继续显示）
    private void OnTextAreaClicked()
    {
        if (isWaitingForClick && !isTyping)
        {
            Debug.Log("点击文本框，清空当前内容并继续显示...");
            currentDisplayText = ""; // 清空当前显示
            displayText.text = "";
            StartCoroutine(TypeText()); // 继续显示剩余文本
        }
    }

    // 重置显示（可绑定到"重新显示"按钮）
    public void ResetDisplay()
    {
        currentIndex = 0;
        currentDisplayText = "";
        displayText.text = "";
        if (completeIndicator != null)
            completeIndicator.SetActive(false);
        StopAllCoroutines(); // 停止所有协程，避免冲突
        StartCoroutine(TypeText());
        Debug.Log("已重置文本显示");
    }
}