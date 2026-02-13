using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Unity.VisualScripting;
using UnityEngine;

// 플레이어 이동을 임시로 설정하는 스크립트
public class PlayerController : MonoBehaviour
{
    [Header("스피드 조정 변수")]
    [SerializeField] private float WalkSpeed; // 플레이어 이동 속도
    [SerializeField] private float runSpeed; // 플레이어 달리기 속도
    [SerializeField] private float applySpeed; // 플레이어 통합 움직임 제어 함수 
    [SerializeField] private float crouchSpeed; // 플레이어 앉아 걷기 속도

    [Header("점프 조정 변수")]
    [SerializeField] private float jumpForce; // 점프에 사용되는 힘

    // 상태 변수
    private bool isRun = false;
    private bool isGround = false;
    private bool isCrouch = false;

    // 앉았을 때 얼마나 앉을지 결정하는 변수
    [SerializeField] private float crouchPosY; // 앉을 때 높이
    [SerializeField] private float originPosY; // 원래 높이
    [SerializeField] private float applyCrouchPosY; // 위 2개의 값을 넣는 영역

    private Rigidbody PlayerRigid; // 플레이어 리지드바디
    private CapsuleCollider capsuleCollider; // 캡슐 콜라이더

    [Header("카메라 한계")]
    [SerializeField] private Camera TheCamera; // 카메라 오브젝트
    [SerializeField] private float lookSensitivity; // 카메라 민감도 설정 영역
    [SerializeField] private float cameraRotationLimit; // 카메라 
    private float currentCamearRotationX = 0; // 카메라 X축

    [Header("아이템 상호작용")]
    [SerializeField] private Transform rightHand;
    [SerializeField] private float interactDistance = 2.0f;
    [SerializeField] private LayerMask itemLayerMask;   // Item 레이어만 체크하도록 세팅 권장

    [SerializeField] private KeyCode pickupKey = KeyCode.Q;
    [SerializeField] private KeyCode throwKey = KeyCode.R;

    [SerializeField] private float throwForce = 6.0f;    // 던지는 힘

    [SerializeField] private LayerMask potLayerMask;
    private BaseItem currentItem;

    void Start()
    {
        capsuleCollider = GetComponent<CapsuleCollider>();
        TheCamera = FindObjectOfType<Camera>();
        PlayerRigid = GetComponent<Rigidbody>();
        applySpeed = WalkSpeed;
        originPosY = TheCamera.transform.localPosition.y;
        applyCrouchPosY = originPosY;
    }

    void Update()
    {
        isGrounded();
        TryJump();
        TryRun();
        TryCrouch();
        Move();
        CameraRotation();
        CharacterRotation();
        HandleItemInput();
        HandlePotRightClick();
    }

    // 플레이어 이동
    void Move()
    {
        float moveX = Input.GetAxisRaw("Horizontal"); // x 좌표 입력
        float moveZ = Input.GetAxisRaw("Vertical"); // z 좌표 입력

        Vector3 moveHorizontal = transform.right * moveX; // 좌우 이동
        Vector3 moveVertical = transform.forward * moveZ; // 상하 이동

        Vector3 velocity = (moveHorizontal + moveVertical).normalized * applySpeed; // 속도 정규화

        PlayerRigid.MovePosition(transform.position + velocity * Time.deltaTime);
    }

    // 마우스로 카메라를 움직여 상하 시야
    void CameraRotation()
    {
        // 상하 카메라 설정
        float RotationX = Input.GetAxisRaw("Mouse Y");
        float cameraRotationX = RotationX * lookSensitivity;
        currentCamearRotationX -= cameraRotationX;
        currentCamearRotationX = Mathf.Clamp(currentCamearRotationX, -cameraRotationLimit, cameraRotationLimit);

        TheCamera.transform.localEulerAngles = new Vector3(currentCamearRotationX, 0f, 0f);
    }

    // 캐릭터를 움직여 좌우 시야
    void CharacterRotation()
    {
        // 좌우 카메라 설정
        float RotationY = Input.GetAxisRaw("Mouse X");
        Vector3 characterRotationY = new Vector3(0f, RotationY, 0f) * lookSensitivity;
        PlayerRigid.MoveRotation(PlayerRigid.rotation * Quaternion.Euler(characterRotationY));
    }

    // 달리기 시도 여부 함수
    void TryRun()
    {
        if (Input.GetKey(KeyCode.LeftShift))
        {
            Running();
        }
        if (Input.GetKeyUp(KeyCode.LeftShift))
        {
            RunningCancel();
        }
    }

    void Running()
    {
        isRun = true;
        applySpeed = runSpeed;
    }

    void RunningCancel()
    {
        isRun = false;
        applySpeed = WalkSpeed;
    }

    // 점프 시도 여부 함수
    void TryJump()
    {
        if (Input.GetKey(KeyCode.Space) && isGround)
        {
            Jumpping();
        }
    }

    void Jumpping()
    {
        if (isCrouch) // 앉은 상태에서 점프하면 앉기 해제
        {
            Crouch();
        }
        PlayerRigid.velocity = transform.up * jumpForce;
    }

    void isGrounded()
    {
        isGround = Physics.Raycast(transform.position, Vector3.down, capsuleCollider.bounds.extents.y + 0.1f);
    }

    // 앉기 시도 여부 함수
    void TryCrouch()
    {
        if (Input.GetKeyDown(KeyCode.LeftControl))
        {
            Crouch();
        }
    }

    void Crouch()
    {
        isCrouch = !isCrouch;
        if (isCrouch)
        {
            applySpeed = crouchSpeed;
            applyCrouchPosY = crouchPosY;
        }
        else
        {
            applySpeed = WalkSpeed;
            applyCrouchPosY = originPosY;
        }

        StartCoroutine(CrouchCoroutine());

    }

    IEnumerator CrouchCoroutine()
    {
        float _posY = TheCamera.transform.localPosition.y;
        int count = 0;

        while (_posY != applyCrouchPosY)
        {
            count++;
            _posY = Mathf.Lerp(_posY, applyCrouchPosY, 0.1f);
            TheCamera.transform.localPosition = new Vector3(0, _posY, 0);
            if (count > 15)
                break;
            yield return null;
        }

        TheCamera.transform.localPosition = new Vector3(0, applyCrouchPosY, 0);
    }

    // 아이템 줍기 및 던지기
    private void HandleItemInput()
    {
        if (Input.GetKeyDown(pickupKey))
            TryPickupOrSwap();

        if (Input.GetKeyDown(throwKey))
            TryThrowCurrent();
    }

    private void TryPickupOrSwap()
    {
        if (rightHand == null || TheCamera == null) return;

        // 화면 중앙 기준 레이캐스트
        Ray ray = TheCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        if (!Physics.Raycast(ray, out RaycastHit hit, interactDistance, itemLayerMask)) return;

        BaseItem targetItem = hit.collider.GetComponentInParent<BaseItem>();
        if (targetItem == null) return;

        // 이미 들고 있는 아이템과 동일하면 무시
        if (currentItem == targetItem) return;

        PickupItem(targetItem);
    }

    private void PickupItem(BaseItem item)
    {
        if (currentItem != null)
            DropCurrentItemToGround();

        currentItem = item;

        // 부모 바꾸기 전에 리지드바디 잡기
        var rb = GetRootRigidbody(item);
        if (rb == null) return;

        // 부모를 RightHand로
        item.transform.SetParent(rightHand, false);

        // 잡힌 물건의 물리 완전 정지
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.useGravity = false;
        rb.isKinematic = true;
        rb.constraints = RigidbodyConstraints.FreezeAll;
        rb.detectCollisions = false;
        rb.interpolation = RigidbodyInterpolation.None;

        item.Equip();
        item.transform.localPosition = item.equipLocalPosition;
        item.transform.localRotation = Quaternion.Euler(item.equipLocalEuler);

        StartCoroutine(SnapToHandNextFrame(item));
    }


    private IEnumerator SnapToHandNextFrame(BaseItem item)
    {
        yield return null;
        if (item == null) yield break;
        if (item.transform.parent != rightHand) yield break;

        item.transform.localPosition = item.equipLocalPosition;
        item.transform.localRotation = Quaternion.Euler(item.equipLocalEuler);
    }


    private void DropCurrentItemToGround()
    {
        if (currentItem == null) return;

        var item = currentItem;
        currentItem = null;

        item.transform.SetParent(null, true);

        Vector3 dropPos = transform.position + transform.forward * 1.0f;
        dropPos.y = transform.position.y;
        item.transform.position = dropPos;

        item.Unequip();
    }

    private void TryThrowCurrent()
    {
        if (currentItem == null) return;
        if (!currentItem.CanThrow) return;

        BaseItem throwing = currentItem;
        currentItem = null;

        var rb = GetRootRigidbody(throwing);
        if (rb == null) return;

        // 손에서 분리
        throwing.transform.SetParent(null, true);

        // 장착 해제
        throwing.Unequip();

        // 던지기용 물리 복구
        rb.detectCollisions = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.constraints = RigidbodyConstraints.None;
        rb.useGravity = true;
        rb.isKinematic = false;

        throwing.transform.position = rightHand.position + TheCamera.transform.forward * 0.6f;
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.AddForce(TheCamera.transform.forward * throwForce, ForceMode.VelocityChange);
    }



    private void DropToWorld(BaseItem item)
    {
        item.transform.SetParent(null, true);

        // 손 앞쪽에 살짝 두기
        item.transform.position = rightHand.position + TheCamera.transform.forward * 0.5f;

        // 물리/콜라이더 복구
        item.Unequip();

        var rb = item.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = false;
            rb.useGravity = true;
            rb.constraints = RigidbodyConstraints.None; // Freeze가 걸려있으면 풀기
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.WakeUp();
        }
    }

    // Item 솥에 버리는 부분
    // R 키 눌렀을 때 호출되는 곳에서
    private void TryThrowOrPutIntoPot()
    {
        if (currentItem == null) return;

        // 1) Pot 앞인지 레이캐스트로 검사
        if (IsLookingAtPot(out GameObject pot))
        {
            if (currentItem is PotConsumableItem consumable)
            {
                currentItem = null;
                consumable.ConsumeIntoPot(pot);
                return;
            }
        }

        // Pot이 아니거나 consumable이 아니면 기존 던지기 로직
        TryThrowCurrent();
    }

    private bool IsLookingAtPot(out GameObject pot)
    {
        pot = null;

        Ray ray = TheCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        // potLayerMask가 세팅돼 있으면 그걸 우선 사용, 아니면 그냥 전체로 쏘기
        bool hitSomething = (potLayerMask.value != 0)
            ? Physics.Raycast(ray, out RaycastHit hit, interactDistance, potLayerMask)
            : Physics.Raycast(ray, out hit, interactDistance);

        if (!hitSomething) return false;

        // Tag로 판정
        if (hit.collider.CompareTag("Pot"))
        {
            pot = hit.collider.gameObject;
            return true;
        }

        // Layer로 판정
        int potLayer = LayerMask.NameToLayer("Pot");
        if (potLayer >= 0 && hit.collider.gameObject.layer == potLayer)
        {
            pot = hit.collider.gameObject;
            return true;
        }

        return false;
    }

    private void TryDropOrThrow()
    {
        if (currentItem == null) return;

        // Pot 앞이면 Pot 처리
        if (IsLookingAtPot(out GameObject pot))
        {
            if (currentItem is PotConsumableItem consumable)
            {
                currentItem = null;
                consumable.ConsumeIntoPot(pot);
                return;
            }
        }

        // Pot이 아니면 바닥에 내려놓기
        DropItemToGround(currentItem);
        currentItem = null;
    }

    private void DropItemToGround(BaseItem item)
    {
        item.transform.SetParent(null, true);

        // Rigidbody가 있으면 물리 드롭
        Rigidbody rb = item.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = false;
            rb.useGravity = true;
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.WakeUp();

            // 손 앞에서 시작
            item.transform.position =
                rightHand.position + TheCamera.transform.forward * 0.5f;

            return;
        }

        // Rigidbody가 없으면 논리 드롭
        StartCoroutine(LogicalDrop(item));
    }

    private IEnumerator LogicalDrop(BaseItem item)
    {
        Vector3 startPos =
            rightHand.position + TheCamera.transform.forward * 0.5f;

        item.transform.position = startPos;

        if (!Physics.Raycast(startPos, Vector3.down, out RaycastHit hit, 5f))
            yield break;

        Vector3 endPos = hit.point + Vector3.up * 0.02f;

        float t = 0f;
        float duration = 0.25f;

        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            item.transform.position = Vector3.Lerp(startPos, endPos, t);
            yield return null;
        }

        item.transform.position = endPos;
    }

    // 아이템을 솥에 넣기
    private void HandlePotRightClick()
    {
        if (!Input.GetMouseButtonDown(1)) return; // 우클릭
        if (currentItem == null) return;

        if (IsLookingAtPot(out GameObject pot))
        {
            ConsumeCurrentItemIntoPot(pot);
        }
    }

    private void ConsumeCurrentItemIntoPot(GameObject pot)
    {
        // 손에서 떼고 아이템 상태 정리
        BaseItem item = currentItem;
        currentItem = null;

        if (item != null)
        {
            item.transform.SetParent(null, true);
            item.Unequip();
            Destroy(item.gameObject); 
        }
    }

    // RightHand에 붙지 않는 현상 해결법
    private void SetHeldPhysics(BaseItem item, bool held)
    {
        if (item == null) return;

        // 아이템(또는 자식)에 붙어있는 Rigidbody도 대응
        Rigidbody rb = item.GetComponentInChildren<Rigidbody>();
        if (rb != null)
        {
            if (held)
            {
                rb.velocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.useGravity = false;
                rb.isKinematic = true;
                rb.constraints = RigidbodyConstraints.FreezeAll;
                rb.detectCollisions = false;
            }
            else
            {
                rb.isKinematic = false;
                rb.useGravity = true;
                rb.constraints = RigidbodyConstraints.None;
                rb.detectCollisions = true;
            }
        }

        // 콜라이더도 같이 껐다 켜면 손에서 떨림/튕김 크게 줄어듦
        var cols = item.GetComponentsInChildren<Collider>();
        for (int i = 0; i < cols.Length; i++)
        {
            cols[i].enabled = !held;
        }


    }

    private Rigidbody GetRootRigidbody(BaseItem item)
    {
        if (item == null) return null;
        return item.GetComponent<Rigidbody>(); 
    }

}