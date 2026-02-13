using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

// 통신을 전담하는 매니저 openai 매니저 영역
public class OpenAIManager : MonoBehaviour
{
    private const string API_URL = "https://api.openai.com/v1/chat/completions";

    [Header("API 키 입력")]
    [SerializeField] private string apiKey;

    [Header("모델 등록 영역")]
    [SerializeField] private string model = " ";
    [SerializeField] private int maxTokens = 0;
    //[SerializeField] private float timeoutSeconds = 30f;

    // NPC별 대화 기록(맥락 유지)
    private readonly Dictionary<string, List<ChatMessage>> histories = new();

    public void ResetNpcHistory(string npcId)
    {
        if (string.IsNullOrEmpty(npcId)) return;
        histories.Remove(npcId);
    }

    public void StartNpcHistory(string npcId, string systemPrompt, string firstAssistantLine = null)
    {
        if (string.IsNullOrEmpty(npcId)) return;

        var list = new List<ChatMessage>();
        list.Add(new ChatMessage { role = "system", content = systemPrompt });

        if (!string.IsNullOrWhiteSpace(firstAssistantLine))
        {
            list.Add(new ChatMessage { role = "assistant", content = firstAssistantLine });
        }

        histories[npcId] = list;
    }

    public IEnumerator SendMessageWithMemory(string npcId, string userMessage, Action<string> onComplete, Action<string> onError = null)
    {
        if (string.IsNullOrWhiteSpace(apiKey)) yield break;

        if (string.IsNullOrWhiteSpace(npcId)) yield break;

        if (!histories.TryGetValue(npcId, out var messages) || messages == null || messages.Count == 0)
        {
            // 쌓인 대화 없으면 처음부터 시작하도록 
            StartNpcHistory(npcId, "You are a helpful assistant.");
            messages = histories[npcId];
        }

        // 유저 메시지 추가
        messages.Add(new ChatMessage { role = "user", content = userMessage });

        // 요청 만들기
        var req = new ChatRequest
        {
            model = model,
            max_tokens = maxTokens,
            messages = messages.ToArray()
        };

        string jsonBody = JsonUtility.ToJson(req);

        using (var request = new UnityWebRequest(API_URL, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(jsonBody));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", "Bearer " + apiKey);

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                string friendly = MakeFriendlyError(request);
                onError?.Invoke(friendly);
                yield break;
            }

            // 응답
            string raw = request.downloadHandler.text;
            ChatResponse parsed = null;

            try
            {
                parsed = JsonUtility.FromJson<ChatResponse>(raw);
            }
            catch
            {
                Debug.Log(raw);
                yield break;
            }

            if (parsed == null || parsed.choices == null || parsed.choices.Length == 0 || parsed.choices[0].message == null)
            {
                Debug.Log(raw);
                yield break;
            }

            string assistant = (parsed.choices[0].message.content ?? "").Trim();

            messages.Add(new ChatMessage { role = "assistant", content = assistant });

            onComplete?.Invoke(assistant);
        }
    }

    private string MakeFriendlyError(UnityWebRequest req)
    {
        // 네트워크 오류/타임아웃
        if (req.result == UnityWebRequest.Result.ConnectionError)
            return "네트워크 연결 문제가 있어요. 인터넷 상태를 확인해 주세요.";

        if (req.result == UnityWebRequest.Result.DataProcessingError)
            return "응답 처리 중 문제가 발생했어요.";

        // HTTP 오류
        long code = req.responseCode;
        string body = req.downloadHandler != null ? req.downloadHandler.text : "";

        if (code == 401) return "인증 실패(401): API 키가 잘못됐거나 권한이 없어요.";
        if (code == 429) return "요청이 너무 많아요(429): 잠시 후 다시 시도해 주세요.";
        if (code >= 500) return $"서버 오류({code}): 잠시 후 다시 시도해 주세요.";

        // 원문 일부만 보여주기
        if (!string.IsNullOrEmpty(body) && body.Length > 400) body = body.Substring(0, 400) + "...";
        return $"요청 실패({code}): {req.error}\n{body}";
    }

    [Serializable]
    public class ChatRequest
    {
        public string model;
        public ChatMessage[] messages;
        public int max_tokens;
    }

    [Serializable]
    public class ChatMessage
    {
        public string role;
        public string content;
    }

    [Serializable]
    public class ChatResponse
    {
        public Choice[] choices;
    }

    [Serializable]
    public class Choice
    {
        public ChatMessage message;
    }
}