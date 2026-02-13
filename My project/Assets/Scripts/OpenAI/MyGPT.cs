using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;

// Openai 매니저를 호출하고 UI 흐름을 담당하는 영역
public class MyGPT : MonoBehaviour
{
    [Header("레퍼런스")]
    [SerializeField] private OpenAIManager openAI;
    [SerializeField] private GameObject chatRoot;
    [SerializeField] private PlayerControlLocker playerLocker;

    [Header("출력창 UI")]
    [SerializeField] private ScrollRect scrollRect;
    [SerializeField] private RectTransform content;

    [Header("말풍선 프리팹")]
    [SerializeField] private RectTransform bubbleUserPrefab;
    [SerializeField] private RectTransform bubbleAIPrefab;

    [Header("입력창 UI")]
    [SerializeField] private TMP_InputField userInputField;
    [SerializeField] private Button sendButton;

    private bool isOpen = false;
    private string currentNpcId;
    private NpcAIData currentNpcData;

    private void Start()
    {
        if (sendButton != null)
            sendButton.onClick.AddListener(OnSubmit);

        if (userInputField != null)
            userInputField.onEndEdit.AddListener(OnEndEditSubmit);

        CloseChat();
    }

    private void Update()
    {
        if (!isOpen) return;
        if (Input.GetKeyDown(KeyCode.Escape)) CloseChat(); // ESC 키로 대화 강제 종료
    }

    private void OnEndEditSubmit(string value)
    {
        if (!isOpen) return;
        if (!Input.GetKeyDown(KeyCode.Return) && !Input.GetKeyDown(KeyCode.KeypadEnter)) return;
        OnSubmit();
    }

    public void OpenChat(NpcAIData data)
    {
        if (openAI == null)
        {
            Debug.LogError("OpenAIManager가 연결되지 않음");
            return;
        }

        if (data == null)
        {
            Debug.LogError("NpcAIData가 null");
            return;
        }

        // 이미 채팅창 열려있으면 다시 열지 않게 방지하는 부분
        if (isOpen)
        {
            if (userInputField != null) userInputField.ActivateInputField();
            return;
        }

        isOpen = true;
        currentNpcData = data;
        currentNpcId = data.npcName + "_" + data.gameObject.GetInstanceID();

        // 로그 UI 초기화
        ClearLogUI();

        openAI.ResetNpcHistory(currentNpcId);
        openAI.StartNpcHistory(
            currentNpcId,
            string.IsNullOrWhiteSpace(data.systemPrompt) ? "You are a helpful assistant." : data.systemPrompt,
            string.IsNullOrWhiteSpace(data.firstMessage) ? "안녕!" : data.firstMessage
        );

        if (playerLocker != null) playerLocker.SetLocked(true);
        if (chatRoot != null) chatRoot.SetActive(true);

        AppendBubbleAI(data.firstMessage);
        FocusInput();
    }

    public void CloseChat()
    {
        isOpen = false;
        if (chatRoot != null) chatRoot.SetActive(false);
        if (playerLocker != null) playerLocker.SetLocked(false);
    }

    public void OnSubmit()
    {
        if (!isOpen) return;
        if (userInputField == null) return;

        string userInput = userInputField.text;
        if (string.IsNullOrWhiteSpace(userInput)) return;

        userInputField.text = "";

        // 유저 말풍선 추가
        AppendBubbleUser(userInput);

        // "전송 중..." 말풍선을 AI로
        var pending = AppendBubbleAI("...");

        sendButton.interactable = false;
        userInputField.interactable = false;

        StartCoroutine(openAI.SendMessageWithMemory(
            currentNpcId,
            userInput,
            onComplete: (assistantText) =>
            {
                SetBubbleText(pending, assistantText);
                sendButton.interactable = true;
                userInputField.interactable = true;
                FocusInput();
            },
            onError: (err) =>
            {
                SetBubbleText(pending, err);
                sendButton.interactable = true;
                userInputField.interactable = true;
                FocusInput();
            }
        ));
    }

    private void ClearLogUI()
    {
        if (content == null) return;
        for (int i = content.childCount - 1; i >= 0; i--)
            Destroy(content.GetChild(i).gameObject);
    }

    private RectTransform AppendBubbleUser(string text)
        => AppendBubble(bubbleUserPrefab, text);

    private RectTransform AppendBubbleAI(string text)
        => AppendBubble(bubbleAIPrefab, text);

    private RectTransform AppendBubble(RectTransform prefab, string text)
    {
        if (prefab == null || content == null)
        {
            Debug.LogError("[MyGPT] bubble prefab/content 연결 안 됨");
            return null;
        }

        RectTransform item = Instantiate(prefab, content);
        SetBubbleText(item, text);

        // 레이아웃 갱신 후 스크롤 내리기
        ForceRebuildAndScrollToBottom();
        return item;
    }

    private void SetBubbleText(RectTransform bubble, string text)
    {
        if (bubble == null) return;

        // 말풍선 안의 TMP_Text 찾기
        var tmp = bubble.GetComponentInChildren<TMP_Text>(true);
        if (tmp != null) tmp.text = text;
        else Debug.LogWarning("[MyGPT] Bubble 안에 TMP_Text가 없음");

        ForceRebuildAndScrollToBottom();
    }

    private void ForceRebuildAndScrollToBottom()
    {
        if (content == null || scrollRect == null) return;
        StartCoroutine(CoScrollBottom());
    }

    private IEnumerator CoScrollBottom()
    {
        yield return null; // 레이아웃 확정 기다림
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        scrollRect.verticalNormalizedPosition = 0f;
        Canvas.ForceUpdateCanvases();
    }


    private void FocusInput()
    {
        if (userInputField == null) return;
        userInputField.ActivateInputField();
        userInputField.Select();
    }
}