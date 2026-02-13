using UnityEngine;
using TMPro;

// 플레이어가 NPC 등에 다가가면 상태 메시지 출력 영역
public class PlayerInteractionDetector : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TMP_Text promptTextUI;

    private IInteractable current;

    private void Start()
    {
        SetPrompt(null);
    }

    private void Update()
    {
        if (current != null && Input.GetKeyDown(KeyCode.E))
        {
            current.Interact();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        var interactable = other.GetComponentInParent<IInteractable>();
        if (interactable != null)
        {
            current = interactable;
            SetPrompt(current.GetPromptText());
        }
    }

    private void OnTriggerExit(Collider other)
    {
        var interactable = other.GetComponentInParent<IInteractable>();
        if (interactable != null && interactable == current)
        {
            current = null;
            SetPrompt(null);
        }
    }

    private void SetPrompt(string text)
    {
        if (promptTextUI == null) return;

        bool active = !string.IsNullOrEmpty(text);
        promptTextUI.gameObject.SetActive(active);
        if (active) promptTextUI.text = text;
    }
}