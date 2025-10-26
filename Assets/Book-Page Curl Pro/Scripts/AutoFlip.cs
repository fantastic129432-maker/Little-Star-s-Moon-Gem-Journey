using UnityEngine;
using System.Collections;
using System;

[RequireComponent(typeof(BookPro))]
public class AutoFlip : MonoBehaviour
{
    public BookPro ControledBook;
    public FlipMode Mode;
    public float PageFlipTime = 1;
    public float DelayBeforeStart;
    public float TimeBetweenPages = 5;
    public bool AutoStartFlip = true;
    public bool AllowManualInteraction = true; // 新增：允许手动交互开关
    bool flippingStarted = false;
    bool isPageFlipping = false;
    float elapsedTime = 0;
    float nextPageCountDown = 0;

    void Start()
    {
        if (!ControledBook)
            ControledBook = GetComponent<BookPro>();
        
        // 修复：只在不允许手动交互时才禁用
        ControledBook.interactable = AllowManualInteraction;
        
        if (AutoStartFlip)
            StartFlipping();
    }

public void FlipRightPage()
{
    if (isPageFlipping) return;
    // 边界判断：确保当前页+1不超过最大页数
    if (ControledBook.CurrentPaper >= ControledBook.papers.Length - 1) return;
    
    // 目标页面为当前页+1，调用FlipToTargetPage实现翻页
    int targetIndex = ControledBook.CurrentPaper + 1;
    FlipToTargetPage(targetIndex);
}

    public void FlipLeftPage()
    {
        if (isPageFlipping) return;
        if (ControledBook.CurrentPaper <= 0) return;
        StartCoroutine(PerformFlip(FlipMode.LeftToRight));
    }

    // 新增：协程控制翻页状态，确保状态正确重置
    IEnumerator PerformFlip(FlipMode mode)
    {
    isPageFlipping = true;
    ControledBook.interactable = false;
    yield return null;
    
    Debug.Log($"开始翻页，当前页：{ControledBook.CurrentPaper}，模式：{mode}"); // 日志检查
    
    PageFlipper.FlipPage(ControledBook, PageFlipTime, mode, () => {
        isPageFlipping = false;
        ControledBook.interactable = AllowManualInteraction;
        Debug.Log($"翻页完成，当前页：{ControledBook.CurrentPaper}"); // 日志检查
    });
    }

    public void StartFlipping()
    {
        flippingStarted = true;
        elapsedTime = 0;
        nextPageCountDown = 0;
    }

    void Update()
    {
        if (flippingStarted && !isPageFlipping) // 修复：翻页中不触发新翻页
        {
            elapsedTime += Time.deltaTime;
            if (elapsedTime > DelayBeforeStart)
            {
                if (nextPageCountDown <= 0)
                {
                    bool canFlip = (Mode == FlipMode.RightToLeft && 
                                   ControledBook.CurrentPaper < ControledBook.papers.Length - 1) ||
                                  (Mode == FlipMode.LeftToRight && 
                                   ControledBook.CurrentPaper > 0);

                    if (canFlip)
                    {
                        StartCoroutine(PerformFlip(Mode));
                        nextPageCountDown = PageFlipTime + TimeBetweenPages;
                    }
                    else
                    {
                        flippingStarted = false;
                    }
                }
                nextPageCountDown -= Time.deltaTime;
            }
        }
    }
        // 在AutoFlip.cs中添加方法，确保翻页动画中源页面被翻动，底层显示目标页面
    public void FlipToTargetPage(int targetIndex)
    {
        if (isPageFlipping) return;
        if (targetIndex < 0 || targetIndex >= ControledBook.papers.Length) return;
        if (targetIndex == ControledBook.CurrentPaper) return;

        int sourcePage = ControledBook.CurrentPaper;
        FlipMode targetMode = targetIndex > sourcePage ? FlipMode.RightToLeft : FlipMode.LeftToRight;

        // 记录目标页面，动画期间临时显示
        int targetPage = targetIndex;

        isPageFlipping = true;
        // 传递源页面和目标页面到翻页器
        PageFlipper.FlipDirectPage(ControledBook, PageFlipTime, targetMode, sourcePage, targetPage, () =>
        {
            isPageFlipping = false;
            // 动画结束后正式更新当前页面
            ControledBook.CurrentPaper = targetPage;
        });
    }

}

