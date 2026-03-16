using UnityEngine;
using UnityEngine.UI;

public class HitDirectionIndicator : MonoBehaviour
{
    // ============================================================
    //  内部类：箭头槽位
    // ============================================================
    private class ChevronSlot
    {
        public RectTransform rectTransform;
        public CanvasGroup canvasGroup;
        public bool active;
        public float spawnTime;
        public float baseIntensity;
        public Transform sourceTransform;
    }

    // ============================================================
    //  Inspector 配置
    // ============================================================

    [Header("朝向参考")]
    [Tooltip("用于计算方位角的 Transform（通常是摄像机）。留空则使用自身 Transform。")]
    public Transform cameraTransform;

    [Header("准星")]
    [Tooltip("准星图片")]
    public Sprite crosshairSprite;

    [Tooltip("准星尺寸")]
    public Vector2 crosshairSize = new Vector2(64f, 64f);

    [Tooltip("准星颜色")]
    public Color crosshairColor = Color.white;

    [Header("受击指示")]
    [Tooltip("受击方向箭头图片")]
    public Sprite chevronSprite;

    [Tooltip("箭头颜色")]
    public Color chevronColor = new Color(0.9f, 0.1f, 0.1f, 1f);

    [Tooltip("箭头 UI 尺寸")]
    public Vector2 chevronSize = new Vector2(75f, 105f);

    [Header("对象池")]
    [Tooltip("箭头最大数量")]
    public int poolSize = 6;

    [Header("时间")]
    [Tooltip("箭头总显示时长（秒）")]
    public float totalDuration = 3f;

    [Tooltip("淡入时长（秒）")]
    public float fadeInDuration = 0.1f;

    [Tooltip("淡出时长（秒，从结束前倒计）")]
    public float fadeOutDuration = 0.5f;

    [Header("Canvas")]
    public int canvasSortOrder = 100;

    // ============================================================
    //  私有状态
    // ============================================================
    private ChevronSlot[] pool;
    private int nextIndex;

    // ============================================================
    //  生命周期
    // ============================================================

    private void Awake()
    {
        if (cameraTransform == null)
            cameraTransform = transform;

        CreateCanvasAndPool();
    }

    private void Update()
    {
        float now = Time.unscaledTime;

        for (int i = 0; i < pool.Length; i++)
        {
            ChevronSlot slot = pool[i];
            if (!slot.active) continue;

            float elapsed = now - slot.spawnTime;
            float progress = totalDuration > 0f ? elapsed / totalDuration : 1f;

            // 超时：回收
            if (progress >= 1f)
            {
                Deactivate(slot);
                continue;
            }

            // 攻击者被销毁：冻结最后角度，继续淡出
            if (slot.sourceTransform != null)
                UpdateAngle(slot);

            // 透明度：淡入 → 保持 → 淡出
            float alpha;
            if (elapsed < fadeInDuration)
            {
                alpha = (elapsed / fadeInDuration) * slot.baseIntensity;
            }
            else
            {
                float remaining = totalDuration - elapsed;
                if (remaining <= fadeOutDuration)
                    alpha = (remaining / fadeOutDuration) * slot.baseIntensity;
                else
                    alpha = slot.baseIntensity;
            }

            slot.canvasGroup.alpha = Mathf.Clamp01(alpha);
        }
    }

    // ============================================================
    //  公开 API
    // ============================================================

    /// <summary>
    /// 当玩家被击中时由外部（如 EnemyShooter）调用。
    /// </summary>
    public void OnHit(Transform attackerTransform, float intensity01 = 1f)
    {
        if (attackerTransform == null) return;

        // 去重：同一攻击者在显示期间再次命中，只刷新计时
        for (int i = 0; i < pool.Length; i++)
        {
            ChevronSlot slot = pool[i];
            if (!slot.active) continue;
            if (slot.sourceTransform == attackerTransform)
            {
                slot.spawnTime = Time.unscaledTime;
                return;
            }
        }

        // 分配新槽位
        ChevronSlot target = GetNextSlot();
        target.active = true;
        target.spawnTime = Time.unscaledTime;
        target.baseIntensity = Mathf.Clamp01(intensity01);
        target.sourceTransform = attackerTransform;
        target.canvasGroup.alpha = 0f;
        target.rectTransform.gameObject.SetActive(true);

        UpdateAngle(target);
    }

    // ============================================================
    //  角度计算
    // ============================================================

    private void UpdateAngle(ChevronSlot slot)
    {
        Vector3 dirToPlayer = transform.position - slot.sourceTransform.position;
        Vector3 localDir = cameraTransform.InverseTransformDirection(dirToPlayer);
        float angleDeg = Mathf.Atan2(-localDir.x, -localDir.z) * Mathf.Rad2Deg;
        slot.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -angleDeg);
    }

    // ============================================================
    //  对象池
    // ============================================================

    private ChevronSlot GetNextSlot()
    {
        for (int i = 0; i < pool.Length; i++)
        {
            int idx = (nextIndex + i) % pool.Length;
            if (!pool[idx].active)
            {
                nextIndex = (idx + 1) % pool.Length;
                return pool[idx];
            }
        }

        ChevronSlot oldest = pool[0];
        float oldestProgress = 0f;
        for (int i = 0; i < pool.Length; i++)
        {
            float p = (Time.unscaledTime - pool[i].spawnTime) / totalDuration;
            if (p > oldestProgress)
            {
                oldestProgress = p;
                oldest = pool[i];
            }
        }
        Deactivate(oldest);
        return oldest;
    }

    private void Deactivate(ChevronSlot slot)
    {
        slot.active = false;
        slot.canvasGroup.alpha = 0f;
        slot.rectTransform.gameObject.SetActive(false);
        slot.sourceTransform = null;
    }

    // ============================================================
    //  准星 + 受击指示对象池
    // ============================================================

    private void CreateCanvasAndPool()
    {
        // --- Canvas ---
        GameObject canvasObj = new GameObject("HitIndicatorCanvas");
        canvasObj.transform.SetParent(transform, false);

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = canvasSortOrder;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();

        // --- 准星（屏幕中心，始终显示） ---
        if (crosshairSprite != null)
        {
            GameObject crosshairObj = new GameObject("Crosshair");
            crosshairObj.transform.SetParent(canvasObj.transform, false);

            RectTransform crosshairRect = crosshairObj.AddComponent<RectTransform>();
            crosshairRect.anchorMin = new Vector2(0.5f, 0.5f);
            crosshairRect.anchorMax = new Vector2(0.5f, 0.5f);
            crosshairRect.pivot = new Vector2(0.5f, 0.5f);
            crosshairRect.sizeDelta = crosshairSize;
            crosshairRect.anchoredPosition = Vector2.zero;

            Image crosshairImg = crosshairObj.AddComponent<Image>();
            crosshairImg.sprite = crosshairSprite;
            crosshairImg.color = crosshairColor;
            crosshairImg.raycastTarget = false;
        }

        // --- 受击指示根节点（锚点居中，箭头围绕此点旋转） ---
        GameObject rootObj = new GameObject("IndicatorRoot");
        rootObj.transform.SetParent(canvasObj.transform, false);
        RectTransform rootRect = rootObj.AddComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0.5f, 0.5f);
        rootRect.anchorMax = new Vector2(0.5f, 0.5f);
        rootRect.sizeDelta = Vector2.zero;

        // --- 受击指示对象池 ---
        pool = new ChevronSlot[poolSize];
        for (int i = 0; i < poolSize; i++)
        {
            GameObject chevObj = new GameObject("Chevron_" + i);
            chevObj.transform.SetParent(rootObj.transform, false);

            RectTransform rect = chevObj.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.sizeDelta = chevronSize;
            rect.anchoredPosition = Vector2.zero;

            Image img = chevObj.AddComponent<Image>();
            img.sprite = chevronSprite;
            img.color = chevronColor;
            img.raycastTarget = false;

            CanvasGroup cg = chevObj.AddComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.blocksRaycasts = false;
            cg.interactable = false;

            chevObj.SetActive(false);

            pool[i] = new ChevronSlot
            {
                rectTransform = rect,
                canvasGroup = cg,
                active = false
            };
        }
    }
}
