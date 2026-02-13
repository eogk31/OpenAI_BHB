public interface IInteractable
{
    string GetPromptText();   // UI에 표시할 문구
    void Interact();          // E 눌렀을 때 실행
}