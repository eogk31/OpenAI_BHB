using UnityEngine;

// 플레이어가 채팅 시 움직임을 잠구는 영역
public class PlayerControlLocker : MonoBehaviour
{
    [Header("움직임을 잠굴 리스트")]
    [SerializeField] private MonoBehaviour[] componentsToDisable;

    public void SetLocked(bool locked)
    {
        foreach (var c in componentsToDisable)
        {
            if (c != null) c.enabled = !locked;
        }

        // 커서 처리
        Cursor.visible = locked;
        Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
    }
}