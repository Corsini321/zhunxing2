using UnityEngine;

/// <summary>
/// 敌人射击器 - 定时向玩家发射射线，命中后通知玩家的 HitDirectionIndicator。
/// 挂在每个敌人身上即可。
/// </summary>
public class EnemyShooter : MonoBehaviour
{
    [Header("目标")]
    [Tooltip("玩家 Transform（留空则通过 Player Tag 自动查找）")]
    public Transform playerTarget;

    [Header("射击")]
    [Tooltip("射击基础间隔（秒）")]
    public float fireInterval = 2.5f;

    [Tooltip("间隔随机浮动范围（±秒）")]
    public float fireIntervalVariance = 1f;

    [Tooltip("射线最大距离")]
    public float maxRange = 50f;

    [Tooltip("射线检测层级")]
    public LayerMask hitLayers = ~0;

    [Header("指示器强度")]
    [Range(0f, 1f)]
    [Tooltip("箭头透明度基础值")]
    public float intensity = 0.8f;

    [Tooltip("强度随机浮动范围（±）")]
    public float intensityVariance = 0.2f;

    [Header("弹道拖尾")]
    [Tooltip("是否显示弹道线")]
    public bool showBulletTrail = true;

    [Tooltip("拖尾持续时间（秒）")]
    public float trailDuration = 0.3f;

    [Tooltip("拖尾颜色")]
    public Color trailColor = new Color(1f, 0.6f, 0.1f, 0.8f);

    [Tooltip("拖尾线宽")]
    public float trailWidth = 0.03f;

    // ---- 内部 ----
    private float nextFireTime;
    private HitDirectionIndicator cachedIndicator;

    private void Start()
    {
        if (playerTarget == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null)
                playerTarget = player.transform;
        }

        nextFireTime = Time.unscaledTime + Random.Range(1f, 2f);
    }

    private void Update()
    {
        if (playerTarget == null) return;
        if (Time.unscaledTime < nextFireTime) return;

        Fire();
        nextFireTime = Time.unscaledTime + fireInterval
            + Random.Range(-fireIntervalVariance, fireIntervalVariance);
    }

    private void Fire()
    {
        Vector3 origin = transform.position;
        Vector3 dir = (playerTarget.position - origin).normalized;

        RaycastHit hit;
        if (Physics.Raycast(origin, dir, out hit, maxRange, hitLayers))
        {
            // 尝试获取玩家身上的方向指示器
            HitDirectionIndicator indicator = hit.collider.GetComponentInParent<HitDirectionIndicator>();
            if (indicator != null)
            {
                float finalIntensity = Mathf.Clamp01(
                    intensity + Random.Range(-intensityVariance, intensityVariance));
                indicator.OnHit(transform, finalIntensity);
                cachedIndicator = indicator;
            }

            if (showBulletTrail)
                ShowBulletTrail(origin, hit.point);
        }
        else
        {
            // 未命中，但如果有缓存的指示器引用也可以直接调用（保底逻辑）
            if (cachedIndicator != null)
            {
                float finalIntensity = Mathf.Clamp01(
                    intensity + Random.Range(-intensityVariance, intensityVariance));
                cachedIndicator.OnHit(transform, finalIntensity);
            }

            if (showBulletTrail)
                ShowBulletTrail(origin, origin + dir * maxRange);
        }
    }

    private void ShowBulletTrail(Vector3 from, Vector3 to)
    {
        GameObject trailObj = new GameObject("BulletTrail");
        LineRenderer lr = trailObj.AddComponent<LineRenderer>();

        lr.positionCount = 2;
        lr.SetPosition(0, from);
        lr.SetPosition(1, to);

        lr.startWidth = trailWidth;
        lr.endWidth = trailWidth;
        lr.material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        lr.startColor = trailColor;
        lr.endColor = trailColor;
        lr.receiveShadows = false;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        Destroy(trailObj, trailDuration);
    }
}
