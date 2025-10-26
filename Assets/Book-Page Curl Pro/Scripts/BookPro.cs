using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using System.Collections;
using System;

public enum FlipMode
{
    RightToLeft,
    LeftToRight
}

public class BookPro : MonoBehaviour
{
    Canvas canvas;
    [SerializeField]
    RectTransform BookPanel;
    public UnityEngine.UI.Image ClippingPlane;
    public UnityEngine.UI.Image Shadow;
    public UnityEngine.UI.Image LeftPageShadow;
    public UnityEngine.UI.Image RightPageShadow;
    public UnityEngine.UI.Image ShadowLTR;
    public RectTransform LeftPageTransform;
    public RectTransform RightPageTransform;
    public bool interactable = true;
    public bool enableShadowEffect = true;
    [Tooltip("Uncheck this if the book does not contain transparent pages to improve the overall performance")]
    public bool hasTransparentPages = true;
    [HideInInspector]
    public int currentPaper = 0;
    [HideInInspector]
    public Paper[] papers;

    /// <summary>
    /// OnFlip invocation list, called when any page flipped
    /// </summary>
    public UnityEvent OnFlip;

    /// <summary>
    /// The Current Shown paper (the paper its front shown in right part)
    /// </summary>
    // 修改BookPro.cs中的CurrentPaper属性（避免提前更新页面）
    public int CurrentPaper
    {
        get { return currentPaper; }
        set
        {
            if (value == currentPaper) return; // 相同值直接返回

            // 修复：边界判断修正（原逻辑可能导致越界）
            int newValue = Mathf.Clamp(value, 0, papers.Length - 1);
            if (newValue != currentPaper)
            {
                currentPaper = newValue;
                // 关键修复：只有非翻页状态才立即更新页面，避免动画中强制刷新
                if (!pageDragging && !GetComponent<PageFlipper>().isFlipping)
                {
                    UpdatePages();
                }
            }
        }
    }

    [HideInInspector]
    public int StartFlippingPaper = 0;
    [HideInInspector]
    public int EndFlippingPaper = 1;

    public Vector3 EndBottomLeft
    {
        get { return ebl; }
    }
    public Vector3 EndBottomRight
    {
        get { return ebr; }
    }
    public float Height
    {
        get
        {
            return BookPanel.rect.height;
        }
    }

    UnityEngine.UI.Image Left;
    UnityEngine.UI.Image Right;

    //current flip mode
    FlipMode mode;

    /// <summary>
    /// this value should e true while the user darg the page
    /// </summary>
    bool pageDragging = false;

    /// <summary>
    /// should be true when the page tween forward or backward after release
    /// </summary>
    bool tweening = false;

    // Use this for initialization
    void Start()
    {
        Canvas[] c = GetComponentsInParent<Canvas>();
        if (c.Length > 0)
            canvas = c[c.Length - 1];
        else
            UnityEngine.Debug.LogError("Book Must be a child to canvas diectly or indirectly");

        UpdatePages();

        CalcCurlCriticalPoints();

        float pageWidth = BookPanel.rect.width / 2.0f;
        float pageHeight = BookPanel.rect.height;

        ClippingPlane.rectTransform.sizeDelta = new Vector2(pageWidth * 2 + pageHeight, pageHeight + pageHeight * 2);

        //hypotenous (diagonal) page length
        float hyp = Mathf.Sqrt(pageWidth * pageWidth + pageHeight * pageHeight);
        float shadowPageHeight = pageWidth / 2 + hyp;

        Shadow.rectTransform.sizeDelta = new Vector2(pageWidth, shadowPageHeight);
        Shadow.rectTransform.pivot = new Vector2(1, (pageWidth / 2) / shadowPageHeight);

        ShadowLTR.rectTransform.sizeDelta = new Vector2(pageWidth, shadowPageHeight);
        ShadowLTR.rectTransform.pivot = new Vector2(0, (pageWidth / 2) / shadowPageHeight);

        RightPageShadow.rectTransform.sizeDelta = new Vector2(pageWidth, shadowPageHeight);
        RightPageShadow.rectTransform.pivot = new Vector2(0, (pageWidth / 2) / shadowPageHeight);

        LeftPageShadow.rectTransform.sizeDelta = new Vector2(pageWidth, shadowPageHeight);
        LeftPageShadow.rectTransform.pivot = new Vector2(1, (pageWidth / 2) / shadowPageHeight);
    }

    /// <summary>
    /// transform point from global (world-space) to local space
    /// </summary>
    /// <param name="global">poit iin world space</param>
    /// <returns></returns>
    public Vector3 transformPoint(Vector3 global)
    {
        Vector2 localPos = BookPanel.InverseTransformPoint(global);
        return localPos;
    }

    /// <summary>
    /// transform mouse position to local space
    /// </summary>
    /// <param name="mouseScreenPos"></param>
    /// <returns></returns>
    public Vector3 transformPointMousePosition(Vector3 mouseScreenPos)
    {
        if (canvas.renderMode == RenderMode.ScreenSpaceCamera)
        {
            Vector3 mouseWorldPos = canvas.worldCamera.ScreenToWorldPoint(new Vector3(mouseScreenPos.x, mouseScreenPos.y, canvas.planeDistance));
            Vector2 localPos = BookPanel.InverseTransformPoint(mouseWorldPos);

            return localPos;
        }
        else if (canvas.renderMode == RenderMode.WorldSpace)
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            Vector3 globalEBR = transform.TransformPoint(ebr);
            Vector3 globalEBL = transform.TransformPoint(ebl);
            Vector3 globalSt = transform.TransformPoint(st);
            Plane p = new Plane(globalEBR, globalEBL, globalSt);
            float distance;
            p.Raycast(ray, out distance);
            Vector2 localPos = BookPanel.InverseTransformPoint(ray.GetPoint(distance));
            return localPos;
        }
        else
        {
            //Screen Space Overlay
            Vector2 localPos = BookPanel.InverseTransformPoint(mouseScreenPos);
            return localPos;
        }
    }

    /// <summary>
    /// Update page orders
    /// This function should be called whenever the current page changed, the dragging of the page started or the page has been flipped
    /// </summary>
    public void UpdatePages()
    {
        int previousPaper = pageDragging ? currentPaper - 2 : currentPaper - 1;
        // 修复：限制 previousPaper 在有效范围内（-1 表示无前置页面）
        previousPaper = Mathf.Clamp(previousPaper, -1, papers.Length - 1);

        // 隐藏所有页面，但保留正在翻页的页面（若处于翻页状态）
        for (int i = 0; i < papers.Length; i++)
        {
            if (pageDragging && (i == currentPaper - 1))
                continue;

            BookUtility.HidePage(papers[i].Front);
            papers[i].Front.transform.SetParent(BookPanel.transform);
            BookUtility.HidePage(papers[i].Back);
            papers[i].Back.transform.SetParent(BookPanel.transform);
        }

        if (hasTransparentPages)
        {
            // 显示所有前置页面的背面（添加索引检查）
            for (int i = 0; i <= previousPaper; i++)
            {
                // 修复：跳过无效索引
                if (i < 0 || i >= papers.Length) continue;
                BookUtility.ShowPage(papers[i].Back);
                papers[i].Back.transform.SetParent(BookPanel.transform);
                papers[i].Back.transform.SetSiblingIndex(i);
                BookUtility.CopyTransform(LeftPageTransform.transform, papers[i].Back.transform);
            }

            // 显示所有后置页面的正面（添加索引检查）
            for (int i = papers.Length - 1; i >= currentPaper; i--)
            {
                // 修复：跳过无效索引
                if (i < 0 || i >= papers.Length) continue;
                BookUtility.ShowPage(papers[i].Front);
                papers[i].Front.transform.SetSiblingIndex(papers.Length - i + previousPaper);
                BookUtility.CopyTransform(RightPageTransform.transform, papers[i].Front.transform);
            }
        }
        else
        {
            // 显示前置页面的背面（添加索引检查）
            if (previousPaper >= 0 && previousPaper < papers.Length) // 修复：检查有效性
            {
                BookUtility.ShowPage(papers[previousPaper].Back);
                BookUtility.CopyTransform(LeftPageTransform.transform, papers[previousPaper].Back.transform);
            }
            // 显示当前页面的正面（添加索引检查）
            if (currentPaper >= 0 && currentPaper < papers.Length) // 修复：检查有效性
            {
                BookUtility.ShowPage(papers[currentPaper].Front);
                papers[currentPaper].Front.transform.SetSiblingIndex(papers.Length - currentPaper + previousPaper);
                BookUtility.CopyTransform(RightPageTransform.transform, papers[currentPaper].Front.transform);
            }
        }

        // 阴影效果逻辑不变（保留原有安全校验）
        #region Shadow Effect
        if (enableShadowEffect)
        {
            if (previousPaper >= 0 && previousPaper < papers.Length)
            {
                LeftPageShadow.gameObject.SetActive(true);
                LeftPageShadow.transform.SetParent(papers[previousPaper].Back.transform, true);
                LeftPageShadow.rectTransform.anchoredPosition = new Vector3();
                LeftPageShadow.rectTransform.localRotation = Quaternion.identity;
            }
            else
            {
                LeftPageShadow.gameObject.SetActive(false);
                LeftPageShadow.transform.SetParent(BookPanel, true);
            }
            if (currentPaper < papers.Length)
            {
                RightPageShadow.gameObject.SetActive(true);
                RightPageShadow.transform.SetParent(papers[currentPaper].Front.transform, true);
                RightPageShadow.rectTransform.anchoredPosition = new Vector3();
                RightPageShadow.rectTransform.localRotation = Quaternion.identity;
            }
            else
            {
                RightPageShadow.gameObject.SetActive(false);
                RightPageShadow.transform.SetParent(BookPanel, true);
            }
        }
        else
        {
            LeftPageShadow.gameObject.SetActive(false);
            LeftPageShadow.transform.SetParent(BookPanel, true);
            RightPageShadow.gameObject.SetActive(false);
            RightPageShadow.transform.SetParent(BookPanel, true);
        }
        #endregion
    }

    //mouse interaction events call back
    public void OnMouseDragRightPage()
    {
        if (interactable && !tweening)
        {
            DragRightPageToPoint(transformPointMousePosition(Input.mousePosition));
        }
    }

    // 在BookPro.cs中添加直接翻页相关方法
    public void DragRightPageToPointDirect(Vector3 point, int sourcePage, int targetPage)
    {
        if (sourcePage > EndFlippingPaper) return;
        pageDragging = true;
        mode = FlipMode.RightToLeft;
        f = point;

        // 隐藏源页面和目标页面的粒子效果
        HideUIParticlesForPage(sourcePage);
        HideUIParticlesForPage(targetPage);

        ClippingPlane.rectTransform.pivot = new Vector2(1, 0.35f);

        // 强制显示目标页面作为底层
        ShowTargetPageAsBackground(targetPage, sourcePage);

        // 设置源页面为被翻动的页面
        Left = papers[sourcePage].Front.GetComponent<Image>();
        BookUtility.ShowPage(Left.gameObject); // 确保Alpha=1

        Left.rectTransform.pivot = new Vector2(0, 0);
        Left.transform.position = RightPageTransform.transform.position;
        Left.transform.localEulerAngles = Vector3.zero;

        Right = papers[sourcePage].Back.GetComponent<Image>();
        BookUtility.ShowPage(Right.gameObject); // 确保Alpha=1
        Right.transform.position = RightPageTransform.transform.position;
        Right.transform.localEulerAngles = Vector3.zero;

        if (enableShadowEffect) Shadow.gameObject.SetActive(true);
        ClippingPlane.gameObject.SetActive(true);

        UpdateBookRTLToPointDirect(f, sourcePage, targetPage);
        // 强制显示目标页面作为底层
        ShowTargetPageAsBackground(targetPage, sourcePage);

        // 重新激活源页面（关键修复）
        Left = papers[sourcePage].Front.GetComponent<Image>();
        BookUtility.ShowPage(Left.gameObject); // 覆盖之前的HidePage，设置Alpha=1
        Right = papers[sourcePage].Back.GetComponent<Image>();
        BookUtility.ShowPage(Right.gameObject); // 同理激活背面
    }
public void DragRightPageToPoint(Vector3 point)
{
    // 三重边界防护：避免索引越界
    if (papers == null || papers.Length <= 1) return; // 至少2页才允许翻
    if (currentPaper < 0 || currentPaper >= papers.Length - 1) return; // 第一页可翻，最后一页不可翻
    if (currentPaper > EndFlippingPaper) return;

    pageDragging = true;
    mode = FlipMode.RightToLeft;
    f = point;

    // 安全隐藏粒子（只操作有效索引）
    HideUIParticlesForPage(currentPaper);
    if (currentPaper + 1 < papers.Length)
        HideUIParticlesForPage(currentPaper + 1);

    ClippingPlane.rectTransform.pivot = new Vector2(1, 0.35f);
    // 不提前修改 currentPaper！

    UpdatePages();

    // 安全获取当前页组件（非空判断+索引校验）
    Left = null;
    Right = null;
    if (currentPaper >= 0 && currentPaper < papers.Length)
    {
        Left = papers[currentPaper].Front?.GetComponent<UnityEngine.UI.Image>();
        Right = papers[currentPaper].Back?.GetComponent<UnityEngine.UI.Image>();
    }

    // 组件非空才初始化（避免空引用）
    if (Left != null && Right != null)
    {
        BookUtility.ShowPage(Left.gameObject);
        Left.rectTransform.pivot = new Vector2(0, 0);
        Left.transform.position = RightPageTransform.transform.position;
        Left.transform.localEulerAngles = Vector3.zero;
        Left.transform.SetAsLastSibling();

        BookUtility.ShowPage(Right.gameObject);
        Right.transform.position = RightPageTransform.transform.position;
        Right.transform.localEulerAngles = Vector3.zero;
        Right.transform.SetAsLastSibling();
    }

    // 组件存在才激活阴影和裁剪面
    if (enableShadowEffect && Shadow != null)
        Shadow.gameObject.SetActive(true);
    if (ClippingPlane != null)
        ClippingPlane.gameObject.SetActive(true);

    UpdateBookRTLToPoint(f);
}
    public void OnMouseDragLeftPage()
    {
        if (interactable && !tweening)
        {
            DragLeftPageToPoint(transformPointMousePosition(Input.mousePosition));
        }
    }

    public void DragLeftPageToPoint(Vector3 point)
    {
        if (currentPaper <= StartFlippingPaper) return;
        pageDragging = true;
        mode = FlipMode.LeftToRight;
        f = point;

        // 隐藏当前页和上一页的 UIParticle
        HideUIParticlesForPage(currentPaper - 1);
        HideUIParticlesForPage(currentPaper - 2);

        UpdatePages();

        ClippingPlane.rectTransform.pivot = new Vector2(0, 0.35f);

        Right = papers[currentPaper - 1].Back.GetComponent<UnityEngine.UI.Image>();
        BookUtility.ShowPage(Right.gameObject);
        Right.transform.position = LeftPageTransform.transform.position;
        Right.transform.localEulerAngles = new Vector3(0, 0, 0);
        Right.transform.SetAsFirstSibling();

        Left = papers[currentPaper - 1].Front.GetComponent<UnityEngine.UI.Image>();
        BookUtility.ShowPage(Left.gameObject);
        Left.gameObject.SetActive(true);
        Left.rectTransform.pivot = new Vector2(1, 0);
        Left.transform.position = LeftPageTransform.transform.position;
        Left.transform.localEulerAngles = new Vector3(0, 0, 0);

        if (enableShadowEffect) ShadowLTR.gameObject.SetActive(true);
        ClippingPlane.gameObject.SetActive(true);
        UpdateBookLTRToPoint(f);
    }

    public void OnMouseRelease()
    {
        if (interactable)
            ReleasePage();
    }

    public void ReleasePage()
    {
        if (pageDragging)
        {
            pageDragging = false;
            float distanceToLeft = Vector2.Distance(c, ebl);
            float distanceToRight = Vector2.Distance(c, ebr);
            if (distanceToRight < distanceToLeft && mode == FlipMode.RightToLeft)
                TweenBack();
            else if (distanceToRight > distanceToLeft && mode == FlipMode.LeftToRight)
                TweenBack();
            else
                TweenForward();
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (pageDragging && interactable)
        {
            UpdateBook();
        }
    }

    public void UpdateBook()
    {
        f = Vector3.Lerp(f, transformPointMousePosition(Input.mousePosition), Time.deltaTime * 10);
        if (mode == FlipMode.RightToLeft)
            UpdateBookRTLToPoint(f);
        else
            UpdateBookLTRToPoint(f);
    }

    /// <summary>
    /// This function called when the page dragging point reached its distenation after releasing the mouse
    /// This function will call the OnFlip invocation list
    /// if you need to call any fnction after the page flipped just add it to the OnFlip invocation list
    /// </summary>
    // 修改Flip方法（确保动画完成后再更新页面状态）
    public void Flip()
    {
        pageDragging = false;

        if (mode == FlipMode.LeftToRight)
            currentPaper = Mathf.Clamp(currentPaper - 1, 0, papers.Length - 1);
        else
            currentPaper = Mathf.Clamp(currentPaper + 1, 0, papers.Length - 1);

        // 修复：延迟一帧更新页面，确保动画完全结束
        StartCoroutine(DelayUpdatePages());
    }
    IEnumerator DelayUpdatePages()
{
    yield return null; // 等待动画帧结束
    Left.transform.SetParent(BookPanel.transform, true);
    Left.rectTransform.pivot = new Vector2(0, 0);
    Right.transform.SetParent(BookPanel.transform, true);
    UpdatePages();
    Shadow.gameObject.SetActive(false);
    ShadowLTR.gameObject.SetActive(false);
    ClippingPlane.gameObject.SetActive(false);

    ShowAllUIParticles();
    OnFlip?.Invoke();
}

    public void TweenForward()
    {
        if (mode == FlipMode.RightToLeft)
        {
            tweening = true;
            Tween.ValueTo(gameObject, f, ebl * 0.98f, 0.3f, TweenUpdate, () =>
            {
                Flip();
                tweening = false;
            });
        }
        else
        {
            tweening = true;
            Tween.ValueTo(gameObject, f, ebr * 0.98f, 0.3f, TweenUpdate, () =>
            {
                Flip();
                tweening = false;
            });
        }
    }

    void TweenUpdate(Vector3 follow)
    {
        if (mode == FlipMode.RightToLeft)
            UpdateBookRTLToPoint(follow);
        else
            UpdateBookLTRToPoint(follow);
    }

    public void TweenBack()
    {
        if (mode == FlipMode.RightToLeft)
        {
            tweening = true;
            Tween.ValueTo(gameObject, f, ebr * 0.98f, 0.3f, TweenUpdate, () =>
            {
                // 修复：确保 currentPaper 不小于 0
                currentPaper = Mathf.Clamp(currentPaper - 1, 0, papers.Length - 1);
                Right.transform.SetParent(BookPanel.transform);
                Left.transform.SetParent(BookPanel.transform);
                tweening = false;
                Shadow.gameObject.SetActive(false);
                ShadowLTR.gameObject.SetActive(false);
                UpdatePages();

                ShowAllUIParticles();
            });
        }
        else
        {
            tweening = true;
            Tween.ValueTo(gameObject, f, ebl * 0.98f, 0.3f, TweenUpdate, () =>
            {
                // 修复：确保 currentPaper 不超过最大值
                currentPaper = Mathf.Clamp(currentPaper + 1, 0, papers.Length - 1);
                Left.transform.SetParent(BookPanel.transform);
                Right.transform.SetParent(BookPanel.transform);
                tweening = false;
                Shadow.gameObject.SetActive(false);
                ShadowLTR.gameObject.SetActive(false);
                UpdatePages();

                ShowAllUIParticles();
            });
        }
    }

    #region UIParticle Control Methods
    /// <summary>
    /// 隐藏指定页面的 UIParticle 子节点
    /// </summary>
    /// <param name="pageIndex">页面索引</param>
    private void HideUIParticlesForPage(int pageIndex)
    {
        if (pageIndex < 0 || pageIndex >= papers.Length) return;

        // 隐藏 Front 页的 UIParticle
        Transform frontUIParticle = papers[pageIndex].Front.transform.Find("UIParticle");
        if (frontUIParticle != null)
            frontUIParticle.gameObject.SetActive(false);

        // 隐藏 Back 页的 UIParticle
        Transform backUIParticle = papers[pageIndex].Back.transform.Find("UIParticle");
        if (backUIParticle != null)
            backUIParticle.gameObject.SetActive(false);
    }

    /// <summary>
    /// 显示所有页面的 UIParticle 子节点
    /// </summary>
    public void ShowAllUIParticles()
    {
        for (int i = 0; i < papers.Length; i++)
        {
            // 显示 Front 页的 UIParticle
            Transform frontUIParticle = papers[i].Front.transform.Find("UIParticle");
            if (frontUIParticle != null)
                frontUIParticle.gameObject.SetActive(true);

            // 显示 Back 页的 UIParticle
            Transform backUIParticle = papers[i].Back.transform.Find("UIParticle");
            if (backUIParticle != null)
                backUIParticle.gameObject.SetActive(true);
        }
    }
    #endregion

    #region Page Curl Internal Calculations
    //for more info about this part please check this link : http://rbarraza.com/html5-canvas-pageflip/

    float radius1, radius2;
    //Spine Bottom
    Vector3 sb;
    //Spine Top
    Vector3 st;
    //corner of the page
    Vector3 c;
    //Edge Bottom Right
    Vector3 ebr;
    //Edge Bottom Left
    Vector3 ebl;
    //follow point 
    Vector3 f;

    private void CalcCurlCriticalPoints()
    {
        sb = new Vector3(0, -BookPanel.rect.height / 2);
        ebr = new Vector3(BookPanel.rect.width / 2, -BookPanel.rect.height / 2);
        ebl = new Vector3(-BookPanel.rect.width / 2, -BookPanel.rect.height / 2);
        st = new Vector3(0, BookPanel.rect.height / 2);
        radius1 = Vector2.Distance(sb, ebr);
        float pageWidth = BookPanel.rect.width / 2.0f;
        float pageHeight = BookPanel.rect.height;
        radius2 = Mathf.Sqrt(pageWidth * pageWidth + pageHeight * pageHeight);
    }


    public void DragLeftPageToPointDirect(Vector3 point, int sourcePage, int targetPage)
    {
        if (sourcePage <= StartFlippingPaper) return;
        pageDragging = true;
        mode = FlipMode.LeftToRight;
        f = point;

        HideUIParticlesForPage(sourcePage);
        HideUIParticlesForPage(targetPage);

        // 强制显示目标页面作为底层
        ShowTargetPageAsBackground(targetPage, sourcePage);

        ClippingPlane.rectTransform.pivot = new Vector2(0, 0.35f);

        // 设置源页面为被翻动的页面
        Right = papers[sourcePage].Back.GetComponent<Image>();
        BookUtility.ShowPage(Right.gameObject);
        Right.transform.position = LeftPageTransform.transform.position;
        Right.transform.localEulerAngles = Vector3.zero;
        Right.transform.SetAsFirstSibling();

        Left = papers[sourcePage].Front.GetComponent<Image>();
        BookUtility.ShowPage(Left.gameObject);
        Left.rectTransform.pivot = new Vector2(1, 0);
        Left.transform.position = LeftPageTransform.transform.position;
        Left.transform.localEulerAngles = Vector3.zero;

        if (enableShadowEffect) ShadowLTR.gameObject.SetActive(true);
        ClippingPlane.gameObject.SetActive(true);
        UpdateBookLTRToPointDirect(f, sourcePage, targetPage);
    }

    // 新增参数sourcePage，避免隐藏源页面
    private void ShowTargetPageAsBackground(int targetPage, int sourcePage)
    {
        for (int i = 0; i < papers.Length; i++)
        {
            // 跳过源页面（不隐藏）
            if (i == sourcePage) continue;

            BookUtility.HidePage(papers[i].Front);
            BookUtility.HidePage(papers[i].Back);
        }
        // 显示目标页面
        if (targetPage >= 0 && targetPage < papers.Length)
        {
            BookUtility.ShowPage(papers[targetPage].Front);
            BookUtility.CopyTransform(RightPageTransform, papers[targetPage].Front.transform);
        }
    }

    // 更新翻页动画时的页面状态（确保底层是目标页面）
    public void UpdateBookRTLToPointDirect(Vector3 followLocation, int sourcePage, int targetPage)
    {
        mode = FlipMode.RightToLeft;
        f = followLocation;

        // 确保目标页面始终显示在底层


        ShowTargetPageAsBackground(targetPage, sourcePage);

        if (enableShadowEffect)
        {
            Shadow.transform.SetParent(ClippingPlane.transform, true);
            Shadow.transform.localPosition = Vector3.zero;
            Shadow.transform.localEulerAngles = Vector3.zero;
            ShadowLTR.transform.SetParent(Left.transform);
            ShadowLTR.rectTransform.anchoredPosition = Vector2.zero;
            ShadowLTR.transform.localEulerAngles = Vector3.zero;
            ShadowLTR.gameObject.SetActive(true);
        }

        Right.transform.SetParent(ClippingPlane.transform, true);
        Left.transform.SetParent(BookPanel.transform, true);

        c = Calc_C_Position(followLocation);
        Vector3 t1;
        float T0_T1_Angle = Calc_T0_T1_Angle(c, ebr, out t1);
        if (T0_T1_Angle >= -90) T0_T1_Angle -= 180;

        ClippingPlane.rectTransform.pivot = new Vector2(1, 0.35f);
        ClippingPlane.transform.localEulerAngles = new Vector3(0, 0, T0_T1_Angle + 90);
        ClippingPlane.transform.position = BookPanel.TransformPoint(t1);

        RightPageShadow.transform.localEulerAngles = new Vector3(0, 0, T0_T1_Angle + 90);
        RightPageShadow.transform.position = BookPanel.TransformPoint(t1);

        Right.transform.position = BookPanel.TransformPoint(c);
        float C_T1_dy = t1.y - c.y;
        float C_T1_dx = t1.x - c.x;
        float C_T1_Angle = Mathf.Atan2(C_T1_dy, C_T1_dx) * Mathf.Rad2Deg;
        Right.transform.localEulerAngles = new Vector3(0, 0, C_T1_Angle - (T0_T1_Angle + 90));

        Left.transform.SetParent(ClippingPlane.transform, true);
        Left.transform.SetAsFirstSibling();
        Shadow.rectTransform.SetParent(Right.rectTransform, true);
    }

    public void UpdateBookLTRToPointDirect(Vector3 followLocation, int sourcePage, int targetPage)
    {
        mode = FlipMode.LeftToRight;
        f = followLocation;

        // 确保目标页面始终显示在底层
        ShowTargetPageAsBackground(targetPage, sourcePage);

        if (enableShadowEffect)
        {
            ShadowLTR.transform.SetParent(ClippingPlane.transform, true);
            ShadowLTR.transform.localPosition = Vector3.zero;
            ShadowLTR.transform.localEulerAngles = Vector3.zero;
            Shadow.transform.SetParent(Right.transform);
            Shadow.rectTransform.anchoredPosition = Vector2.zero;
            Shadow.transform.localEulerAngles = Vector3.zero;
            Shadow.gameObject.SetActive(true);
        }

        Left.transform.SetParent(ClippingPlane.transform, true);
        Right.transform.SetParent(BookPanel.transform, true);

        c = Calc_C_Position(followLocation);
        Vector3 t1;
        float T0_T1_Angle = Calc_T0_T1_Angle(c, ebl, out t1);
        if (T0_T1_Angle < 0) T0_T1_Angle += 180;

        ClippingPlane.transform.localEulerAngles = new Vector3(0, 0, T0_T1_Angle - 90);
        ClippingPlane.transform.position = BookPanel.TransformPoint(t1);

        LeftPageShadow.transform.localEulerAngles = new Vector3(0, 0, T0_T1_Angle - 90);
        LeftPageShadow.transform.position = BookPanel.TransformPoint(t1);

        // 源页面位置和角度计算
        Left.transform.position = BookPanel.TransformPoint(c);
        float C_T1_dy = t1.y - c.y;
        float C_T1_dx = t1.x - c.x;
        float C_T1_Angle = Mathf.Atan2(C_T1_dy, C_T1_dx) * Mathf.Rad2Deg;
        Left.transform.localEulerAngles = new Vector3(0, 0, C_T1_Angle - 180 - (T0_T1_Angle - 90));

        Right.transform.SetParent(ClippingPlane.transform, true);
        Right.transform.SetAsFirstSibling();

        ShadowLTR.rectTransform.SetParent(Left.rectTransform, true);
    }

public void FlipDirect(int targetPage)
{
    pageDragging = false;
    // 修复：确保目标页在有效范围内
    currentPaper = Mathf.Clamp(targetPage, 0, papers.Length - 1); 
    
    Left.transform.SetParent(BookPanel.transform, true);
    Left.rectTransform.pivot = new Vector2(0, 0);
    Right.transform.SetParent(BookPanel.transform, true);
    UpdatePages(); 
    
    Shadow.gameObject.SetActive(false);
    ShadowLTR.gameObject.SetActive(false);
    ClippingPlane.gameObject.SetActive(false);

    ShowAllUIParticles();
    OnFlip?.Invoke();
}
    public void UpdateBookRTLToPoint(Vector3 followLocation)
    {
        // 空引用终极防护：任何关键组件为空直接返回
        if (Left == null || Right == null || ClippingPlane == null || Shadow == null || ShadowLTR == null)
            return;

        mode = FlipMode.RightToLeft;
        f = followLocation;

        if (enableShadowEffect)
        {
            Shadow.transform.SetParent(ClippingPlane.transform, true);
            Shadow.transform.localPosition = new Vector3(0, 0, 0);
            Shadow.transform.localEulerAngles = new Vector3(0, 0, 0);
            ShadowLTR.transform.SetParent(Left.transform);
            ShadowLTR.rectTransform.anchoredPosition = new Vector3();
            ShadowLTR.transform.localEulerAngles = Vector3.zero;
            ShadowLTR.gameObject.SetActive(true);
        }

        Right.transform.SetParent(ClippingPlane.transform, true);
        Left.transform.SetParent(BookPanel.transform, true);
        c = Calc_C_Position(followLocation);
        Vector3 t1;
        float T0_T1_Angle = Calc_T0_T1_Angle(c, ebr, out t1);
        if (T0_T1_Angle >= -90) T0_T1_Angle -= 180;
        ClippingPlane.rectTransform.pivot = new Vector2(1, 0.35f);
        ClippingPlane.transform.localEulerAngles = new Vector3(0, 0, T0_T1_Angle + 90);
        ClippingPlane.transform.position = BookPanel.TransformPoint(t1);
        if (RightPageShadow != null)
        {
            RightPageShadow.transform.localEulerAngles = new Vector3(0, 0, T0_T1_Angle + 90);
            RightPageShadow.transform.position = BookPanel.TransformPoint(t1);
        }

        Right.transform.position = BookPanel.TransformPoint(c);
        float C_T1_dy = t1.y - c.y;
        float C_T1_dx = t1.x - c.x;
        float C_T1_Angle = Mathf.Atan2(C_T1_dy, C_T1_dx) * Mathf.Rad2Deg;
        Right.transform.localEulerAngles = new Vector3(0, 0, C_T1_Angle - (T0_T1_Angle + 90));
        Left.transform.SetParent(ClippingPlane.transform, true);
        Left.transform.SetAsFirstSibling();
        if (Shadow.rectTransform != null)
            Shadow.rectTransform.SetParent(Right.rectTransform, true);
    }

    public void UpdateBookLTRToPoint(Vector3 followLocation)
    {
        mode = FlipMode.LeftToRight;
        f = followLocation;
        if (enableShadowEffect)
        {
            ShadowLTR.transform.SetParent(ClippingPlane.transform, true);
            ShadowLTR.transform.localPosition = new Vector3(0, 0, 0);
            ShadowLTR.transform.localEulerAngles = new Vector3(0, 0, 0);

            Shadow.transform.SetParent(Right.transform);
            Shadow.rectTransform.anchoredPosition = new Vector3(0, 0, 0);
            Shadow.transform.localEulerAngles = Vector3.zero;
            Shadow.gameObject.SetActive(true);
        }
        Left.transform.SetParent(ClippingPlane.transform, true);
        Right.transform.SetParent(BookPanel.transform, true);

        c = Calc_C_Position(followLocation);
        Vector3 t1;
        float T0_T1_Angle = Calc_T0_T1_Angle(c, ebl, out t1);
        if (T0_T1_Angle < 0) T0_T1_Angle += 180;

        ClippingPlane.transform.localEulerAngles = new Vector3(0, 0, T0_T1_Angle - 90);
        ClippingPlane.transform.position = BookPanel.TransformPoint(t1);

        LeftPageShadow.transform.localEulerAngles = new Vector3(0, 0, T0_T1_Angle - 90);
        LeftPageShadow.transform.position = BookPanel.TransformPoint(t1);

        //page position and angle
        Left.transform.position = BookPanel.TransformPoint(c);
        float C_T1_dy = t1.y - c.y;
        float C_T1_dx = t1.x - c.x;
        float C_T1_Angle = Mathf.Atan2(C_T1_dy, C_T1_dx) * Mathf.Rad2Deg;
        Left.transform.localEulerAngles = new Vector3(0, 0, C_T1_Angle - 180 - (T0_T1_Angle - 90));

        Right.transform.SetParent(ClippingPlane.transform, true);
        Right.transform.SetAsFirstSibling();

        ShadowLTR.rectTransform.SetParent(Left.rectTransform, true);
    }

    private float Calc_T0_T1_Angle(Vector3 c, Vector3 bookCorner, out Vector3 t1)
    {
        Vector3 t0 = (c + bookCorner) / 2;
        float T0_CORNER_dy = bookCorner.y - t0.y;
        float T0_CORNER_dx = bookCorner.x - t0.x;
        float T0_CORNER_Angle = Mathf.Atan2(T0_CORNER_dy, T0_CORNER_dx);
        float T0_T1_Angle = 90 - T0_CORNER_Angle;

        float T1_X = t0.x - T0_CORNER_dy * Mathf.Tan(T0_CORNER_Angle);
        T1_X = normalizeT1X(T1_X, bookCorner, sb);
        t1 = new Vector3(T1_X, sb.y, 0);
        ////////////////////////////////////////////////
        //clipping plane angle=T0_T1_Angle
        float T0_T1_dy = t1.y - t0.y;
        float T0_T1_dx = t1.x - t0.x;
        T0_T1_Angle = Mathf.Atan2(T0_T1_dy, T0_T1_dx) * Mathf.Rad2Deg;
        return T0_T1_Angle;
    }

    private float normalizeT1X(float t1, Vector3 corner, Vector3 sb)
    {
        if (t1 > sb.x && sb.x > corner.x)
            return sb.x;
        if (t1 < sb.x && sb.x < corner.x)
            return sb.x;
        return t1;
    }

    private Vector3 Calc_C_Position(Vector3 followLocation)
    {
        Vector3 c;
        f = followLocation;
        float F_SB_dy = f.y - sb.y;
        float F_SB_dx = f.x - sb.x;
        float F_SB_Angle = Mathf.Atan2(F_SB_dy, F_SB_dx);
        Vector3 r1 = new Vector3(radius1 * Mathf.Cos(F_SB_Angle), radius1 * Mathf.Sin(F_SB_Angle), 0) + sb;

        float F_SB_distance = Vector2.Distance(f, sb);
        if (F_SB_distance < radius1)
            c = f;
        else
            c = r1;
        float F_ST_dy = c.y - st.y;
        float F_ST_dx = c.x - st.x;
        float F_ST_Angle = Mathf.Atan2(F_ST_dy, F_ST_dx);
        Vector3 r2 = new Vector3(radius2 * Mathf.Cos(F_ST_Angle),
           radius2 * Mathf.Sin(F_ST_Angle), 0) + st;
        float C_ST_distance = Vector2.Distance(c, st);
        if (C_ST_distance > radius2)
            c = r2;
        return c;
    }
    #endregion
}

[Serializable]
public class Paper
{
    public GameObject Front;
    public GameObject Back;
}

public static class BookUtility
{
    /// <summary>
    /// Call this function to Show a Hidden Page
    /// </summary>
    /// <param name="page">the page to be shown</param>
    public static void ShowPage(GameObject page)
    {
        CanvasGroup cgf = page.GetComponent<CanvasGroup>();
        cgf.alpha = 1;
        cgf.blocksRaycasts = true;
    }

    /// <summary>
    /// Call this function to hide any page
    /// </summary>
    /// <param name="page">the page to be hidden</param>
    public static void HidePage(GameObject page)
    {
        CanvasGroup cgf = page.GetComponent<CanvasGroup>();
        cgf.alpha = 0;
        cgf.blocksRaycasts = false;
        page.transform.SetAsFirstSibling();
    }

    public static void CopyTransform(Transform from, Transform to)
    {
        to.position = from.position;
        to.rotation = from.rotation;
        to.localScale = from.localScale;
    }
}