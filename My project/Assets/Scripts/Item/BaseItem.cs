using System.Collections;
using UnityEditor;
using UnityEngine;

// 모든 아이템의 Base 영역
[RequireComponent(typeof(AudioSource))]
public abstract class BaseItem : MonoBehaviour, IAdvancedInteractable
{
    [Header("UI 프롬프트")]
    [SerializeField] private string promptText = "Q : 잡기";

    [Header("아이템 정보")]
    [SerializeField] protected string itemName;
    [SerializeField] protected string itemDescription;

    [Header("장착 위치(RightHand)")]
    public Vector3 equipLocalPosition = new Vector3(0f, 0f, 0.3f);
    public Vector3 equipLocalEuler = Vector3.zero;

    [Header("효과음")]
    public AudioClip equipSfx;
    public AudioClip unequipSfx;

    protected AudioSource audioSource;
    protected Vector3 originalScale;

    public virtual bool CanThrow => true;
    public bool WasDropped { get; set; } = false;

    public virtual InteractionType InteractionType => InteractionType.ItemPickup;
    public virtual InteractionMode InteractionMode => InteractionMode.Instant;

    protected virtual void Awake()
    {
        originalScale = transform.localScale;
        audioSource = GetComponent<AudioSource>();
    }

    public virtual string GetPromptText() => promptText;

    // 기존 시스템과의 호환을 위해 Interact()는 고급 상호작용의 시작으로 연결
    public virtual void Interact()
    {
        BeginInteraction();
    }

    // 상호작용 시작 시 호출
    public virtual void BeginInteraction()
    {
        Debug.Log($"{itemName} 상호작용 시작 (기본: 아이템 획득)");
    }

    // 누르고 있는 동안 호출
    public virtual void ContinueInteraction(float heldTime) { }

    // 상호작용 종료 시 호출
    public virtual void EndInteraction() { }

    // 아이템 획득
    public virtual void Equip()
    {
        PlayOneShot(equipSfx);

        foreach (var col in GetComponentsInChildren<Collider>())
            col.enabled = false;

        var rb = GetComponent<Rigidbody>();
        if (rb == null) rb = GetComponentInChildren<Rigidbody>();

        if (rb != null)
        {
            if (!rb.isKinematic)
            {
                rb.velocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            rb.useGravity = false;
            rb.isKinematic = true;
            rb.constraints = RigidbodyConstraints.FreezeAll;
            rb.detectCollisions = false;
        }

        transform.localScale = originalScale;
    }

    // 물건 놓기
    public virtual void Unequip()
    {
        PlayOneShot(unequipSfx);

        var rb = GetComponent<Rigidbody>();
        if (rb == null) rb = GetComponentInChildren<Rigidbody>();

        if (rb != null)
        {
            rb.isKinematic = false;
            rb.useGravity = true;
            rb.detectCollisions = true;
            rb.constraints = RigidbodyConstraints.None;

            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.WakeUp();
        }

        foreach (var col in GetComponentsInChildren<Collider>(true))
        {
            col.enabled = true;
            col.isTrigger = false;
        }

        transform.localScale = originalScale;
    }


    // 도구 사용
    public virtual void UseTool() {}

    // 효과음 재생
    protected void PlayOneShot(AudioClip clip)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip);
    }

    public void DropWithoutRigidbody(Transform dropOrigin, float maxDropDistance = 5f)
    {
        Vector3 startPos = dropOrigin.position + dropOrigin.forward * 0.5f;

        // 바닥 탐색
        if (Physics.Raycast(startPos, Vector3.down, out RaycastHit hit, maxDropDistance))
        {
            // 코루틴으로 부드럽게 내려놓기
            StartCoroutine(DropLerp(startPos, hit.point));
        }
        else
        {
            // 바닥 못 찾으면 그냥 앞에 둠
            transform.position = startPos;
        }
    }

    private IEnumerator DropLerp(Vector3 from, Vector3 to)
    {
        float t = 0f;
        float duration = 0.25f; // 내려오는 연출 시간

        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            transform.position = Vector3.Lerp(from, to, t);
            yield return null;
        }

        transform.position = to;
    }

}