using UnityEngine;

// 솥에 넣으면 사라지는 아이템 영역
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Collider))]
public class PotConsumableItem : BaseItem
{
    [SerializeField] private bool destroyOnPotUse = true;

    private static readonly Vector3 ForcedEquipPos = new Vector3(0.2f, -0.1f, 0.3f);
    private static readonly Vector3 ForcedEquipEuler = Vector3.zero;

    private Rigidbody rb;
    private Collider col;

    protected override void Awake()
    {
        base.Awake();

        rb = GetComponent<Rigidbody>();
        col = GetComponent<Collider>();

        // 월드에 있을 때 기본은 물리
        rb.useGravity = true;
        rb.isKinematic = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
    }

    private void Reset()
    {
        equipLocalPosition = ForcedEquipPos;
        equipLocalEuler = ForcedEquipEuler;
    }

    public override void Equip()
    {
        equipLocalPosition = ForcedEquipPos;
        equipLocalEuler = ForcedEquipEuler;

        // 장착 중엔 물리 끄기
        if (rb == null) rb = GetComponent<Rigidbody>();
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.useGravity = false;
        rb.isKinematic = true;
        rb.constraints = RigidbodyConstraints.FreezeAll;

        // 손에 붙어있을 때 플레이어랑 충돌, 떨림 방지
        if (col == null) col = GetComponent<Collider>();
        col.enabled = false;

        base.Equip();
        gameObject.SetActive(true);
    }

    public override void Unequip()
    {
        // 손에서 나올 땐 다시 물리 켜기
        if (rb == null) rb = GetComponent<Rigidbody>();
        rb.isKinematic = false;
        rb.useGravity = true;
        rb.constraints = RigidbodyConstraints.None;

        if (col == null) col = GetComponent<Collider>();
        col.enabled = true;

        base.Unequip();
    }

    public void ConsumeIntoPot(GameObject pot)
    {
        if (destroyOnPotUse)
            Destroy(gameObject);
        else
            gameObject.SetActive(false);
    }
}