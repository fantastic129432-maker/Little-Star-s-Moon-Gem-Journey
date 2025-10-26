using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class ButtonResize : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private Vector3 originalScale;  // 初始缩放
    private Vector3 targetScale;    // 目标缩放（用于插值）
    [SerializeField] private float scaleSpeed = 10f;  // 缩放过渡速度（可在Inspector调整）

    private void Start()
    {
        originalScale = transform.localScale;
        targetScale = originalScale;  // 初始目标为原始大小
    }

    private void Update()
    {
        // 每帧平滑过渡到目标缩放
        transform.localScale = Vector3.Lerp(
            transform.localScale,
            targetScale,
            scaleSpeed * Time.deltaTime  // 乘以时间确保不同帧率下速度一致
        );
    }

    // 鼠标进入时，设置目标缩放为放大后的大小
    public void OnPointerEnter(PointerEventData eventData)
    {
        targetScale = originalScale * 1.2f;
    }

    // 鼠标离开时，设置目标缩放为原始大小
    public void OnPointerExit(PointerEventData eventData)
    {
        targetScale = originalScale;
    }
}