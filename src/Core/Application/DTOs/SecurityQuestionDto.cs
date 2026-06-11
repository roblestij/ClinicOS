namespace OS.Application.DTOs;

public class SecurityQuestionDto
{
    public int QuestionId { get; set; }
    public string Question { get; set; } = string.Empty;
    public string Answer { get; set; } = string.Empty;
    public int QuestionIndex { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public string AnswerConfirmation { get; set; } = string.Empty;
}
