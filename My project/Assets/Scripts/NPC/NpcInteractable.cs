using UnityEngine;

// PLAYER가 NPC에게 다가서면 나오는 상태 메시지 출력 영역
public class NpcInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] private string promptText = "E키로 상호작용 시작";

    [Header("GPT와 NPC 등록")]
    [SerializeField] private MyGPT myGPT;
    [SerializeField] private NpcAIData npcData;

    public string GetPromptText() => promptText;

    private void Awake()
    {
        if (npcData == null) npcData = GetComponent<NpcAIData>();
    }

    public void Interact()
    {
        Debug.Log("[NPC] Interact() called");

        if (myGPT == null)
        {
            Debug.LogError("MyGPT 연결 안 됨");
            return;
        }
        if (npcData == null)
        {
            Debug.LogError("NpcAIData 없음");
            return;
        }

        myGPT.OpenChat(npcData);
    }
}