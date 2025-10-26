using UnityEngine;
using System.Collections;
using System;

public class PageFlipper : MonoBehaviour
{
    public float duration;
    public BookPro book;
    public bool isFlipping = false;
    Action finish;
    float elapsedTime = 0;
    //center x-coordinate 
    float xc, pageWidth, pageHeight;
    FlipMode flipMode;
    public static void FlipPage(BookPro book, float duration, FlipMode mode, Action OnComplete)
    {
        PageFlipper flipper = book.GetComponent<PageFlipper>();
        if (!flipper)
            flipper = book.gameObject.AddComponent<PageFlipper>();
        flipper.enabled = true;
        flipper.book = book;
        flipper.isFlipping = true;
        flipper.duration = duration; // 修复：直接使用传入的duration
        flipper.finish = OnComplete;
        flipper.xc = (book.EndBottomLeft.x + book.EndBottomRight.x) / 2;
        flipper.pageWidth = (book.EndBottomRight.x - book.EndBottomLeft.x) / 2;
        flipper.pageHeight = Mathf.Abs(book.EndBottomRight.y);
        flipper.flipMode = mode;
        flipper.elapsedTime = 0;
        float x;
        if (mode == FlipMode.RightToLeft)
        {
            x = flipper.xc + (flipper.pageWidth * 0.99f);
            float y = (-flipper.pageHeight / (flipper.pageWidth * flipper.pageWidth)) * (x - flipper.xc) * (x - flipper.xc);
            book.DragRightPageToPoint(new Vector3(x, y, 0));
        }
        else
        {
            x = flipper.xc - (flipper.pageWidth * 0.99f);
            float y = (-flipper.pageHeight / (flipper.pageWidth * flipper.pageWidth)) * (x - flipper.xc) * (x - flipper.xc);
            book.DragLeftPageToPoint(new Vector3(x, y, 0));
        }
    }
    // 修改PageFlipper.cs的Update方法（确保动画完整执行）
    // 修改PageFlipper.cs的Update方法
    void Update()
{
    if (isFlipping)
    {
        elapsedTime += Time.deltaTime;
        float t = Mathf.Min(elapsedTime / duration, 1f); 
        
        if (t < 1f)
        {
            // 现有动画更新逻辑保持不变
            if (flipMode == FlipMode.RightToLeft)
            {
                float x = xc + (0.5f - t) * 2 * pageWidth;
                float y = (-pageHeight / (pageWidth * pageWidth)) * (x - xc) * (x - xc);
                // 直接翻页时使用专用更新方法
                if (isDirectFlip)
                    book.UpdateBookRTLToPointDirect(new Vector3(x, y, 0), sourcePage, targetPage);
                else
                    book.UpdateBookRTLToPoint(new Vector3(x, y, 0));
            }
            else
            {
                float x = xc - (0.5f - t) * 2 * pageWidth;
                float y = (-pageHeight / (pageWidth * pageWidth)) * (x - xc) * (x - xc);
                // 直接翻页时使用专用更新方法
                if (isDirectFlip)
                    book.UpdateBookLTRToPointDirect(new Vector3(x, y, 0), sourcePage, targetPage);
                else
                    book.UpdateBookLTRToPoint(new Vector3(x, y, 0));
            }
        }
        else
        {
            // 区分普通翻页和直接翻页的结束处理
            if (isDirectFlip)
                book.FlipDirect(targetPage); // 直接跳页专用结束方法
            else
                book.Flip(); // 普通翻页结束方法
                
            isFlipping = false;
            isDirectFlip = false; // 重置标志
            this.enabled = false;
            finish?.Invoke();
        }
    }
}

    // 添加直接翻页标志
    public bool isDirectFlip;
    // 在PageFlipper.cs中修改静态方法，支持传递目标页面
    public static void FlipDirectPage(BookPro book, float duration, FlipMode mode, int sourcePage, int targetPage, Action OnComplete)
    {
        PageFlipper flipper = book.GetComponent<PageFlipper>();
        if (!flipper)
            flipper = book.gameObject.AddComponent<PageFlipper>();
        flipper.enabled = true;
        flipper.book = book;
        flipper.isFlipping = true;
        flipper.duration = duration;
        flipper.finish = OnComplete;
        flipper.xc = (book.EndBottomLeft.x + book.EndBottomRight.x) / 2;
        flipper.pageWidth = (book.EndBottomRight.x - book.EndBottomLeft.x) / 2;
        flipper.pageHeight = Mathf.Abs(book.EndBottomRight.y);
        flipper.flipMode = mode;
        flipper.elapsedTime = 0;
        flipper.sourcePage = sourcePage;
        flipper.targetPage = targetPage;
        flipper.isDirectFlip = true; // 设置直接翻页标志

        float x;
        if (mode == FlipMode.RightToLeft)
        {
            x = flipper.xc + (flipper.pageWidth * 0.99f);
            float y = (-flipper.pageHeight / (flipper.pageWidth * flipper.pageWidth)) * (x - flipper.xc) * (x - flipper.xc);
            book.DragRightPageToPointDirect(new Vector3(x, y, 0), sourcePage, targetPage);
        }
        else
        {
            x = flipper.xc - (flipper.pageWidth * 0.99f);
            float y = (-flipper.pageHeight / (flipper.pageWidth * flipper.pageWidth)) * (x - flipper.xc) * (x - flipper.xc);
            book.DragLeftPageToPointDirect(new Vector3(x, y, 0), sourcePage, targetPage);
        }
        // 强制显示源页面（若存在Canvas Group，重置Alpha）
        var sourcePageObj = book.papers[sourcePage].Front; // 或Back，根据方向判断
        BookUtility.ShowPage(sourcePageObj);
        var cg = sourcePageObj.GetComponent<CanvasGroup>();
        if (cg != null)
        {
            cg.alpha = 1;
        }
    }

    // 在PageFlipper类中添加字段
    public int sourcePage;
    public int targetPage;
}
