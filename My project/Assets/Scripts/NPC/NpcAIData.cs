using UnityEngine;

// NPC 프롬프트 설정 영역
public class NpcAIData : MonoBehaviour
{
    [Header("NPC 표시 이름(선택)")]
    public string npcName = "Familiar";

    [Header("시스템 프롬프트(성격/역할)")]
    [TextArea(3, 10)]
    public string systemPrompt =
        "You are a helpful familiar who assists a witch with potion-making.";

    [Header("NPC 첫 마디(대화 시작 멘트)")]
    [TextArea(2, 5)]
    public string firstMessage = "안녕, 오늘은 어떤 물약을 만들까?";
}