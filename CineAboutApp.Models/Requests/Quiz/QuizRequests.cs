using System.ComponentModel.DataAnnotations;

namespace CineAboutApp.Models.Requests.Quiz
{
    public class QuizAnswerRequest
    {
        [Range(1, int.MaxValue, ErrorMessage = "Pitanje nije ispravno.")]
        public int QuestionId { get; set; }

        [RegularExpression("^[A-Da-d]?$", ErrorMessage = "Odgovor mora biti A, B, C ili D.")]
        public string SelectedOption { get; set; } = string.Empty;
    }
}
