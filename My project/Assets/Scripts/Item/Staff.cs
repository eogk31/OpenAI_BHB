using UnityEngine;

// 도구 지팡이 영역
public class Staff : BaseItem
{
    [Header("도구 사용 설정")]
    [SerializeField] private float range = 1.5f;          // 도구 사용 거리
    [SerializeField] private float radius = 0.7f;         // SphereCast 반경
    [SerializeField] private LayerMask targetLayerMask;   // 상호작용 대상 레이어
    [SerializeField] private float cooldown = 0.5f;       // 쿨타임

    private float lastUseTime;

    protected override void Awake()
    {
        base.Awake();
    }

    private void Start()
    {
        // 아이템 기본 정보
        itemName = "Staff";
        itemDescription = "솥과 상호작용하는 데 사용하는 지팡이.";

        // RightHand 기준 장착 위치/회전
        equipLocalPosition = new Vector3(0f, -0.1f, 0f);
        equipLocalEuler = Vector3.zero;

        // 바닥에 놓여 있는 아이템 Active 유지
        gameObject.SetActive(true);
    }

    // 손에 들면 물리와 콜라이더 정리하고 Active 유지
    public override void Equip()
    {
        base.Equip();

        gameObject.SetActive(true);
    }

    // 내리거나 던지기
    public override void Unequip()
    {
        base.Unequip();

        WasDropped = true;
    }

    public override void UseTool()
    {
        if (Time.time - lastUseTime < cooldown) return;
        lastUseTime = Time.time;

        var cam = Camera.main;
        if (cam == null) return;

        Vector3 origin = cam.transform.position;
        Vector3 direction = cam.transform.forward;

        if (Physics.SphereCast(origin, radius, direction, out RaycastHit hit, range, targetLayerMask))
        {
            Debug.Log($"Staff hit: {hit.collider.name}");
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (!Application.isPlaying) return;

        var cam = Camera.main;
        if (cam == null) return;

        Vector3 origin = cam.transform.position;
        Vector3 direction = cam.transform.forward;

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(origin, radius);

        Vector3 endPos = origin + direction * range;
        Gizmos.DrawWireSphere(endPos, radius);
        Gizmos.DrawLine(origin, endPos);
    }
}