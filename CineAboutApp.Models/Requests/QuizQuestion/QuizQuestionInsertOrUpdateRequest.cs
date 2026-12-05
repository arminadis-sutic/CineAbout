using System.ComponentModel.DataAnnotations;
using CineAboutApp.Models.Enums;

namespace CineAboutApp.Models.Requests.QuizQuestion
{
    public class QuizQuestionInsertOrUpdateRequest
    {
        [Required(ErrorMessage = "Question text is required.")]
        [StringLength(500, ErrorMessage = "Question must not exceed 500 characters.")]
        public required string Text { get; set; }

        [Required(ErrorMessage = "Answer A is required.")]
        [StringLength(200, ErrorMessage = "Answer must not exceed 200 characters.")]
        public string OptionA { get; set; } = string.Empty;

        [Required(ErrorMessage = "Answer B is required.")]
        [StringLength(200, ErrorMessage = "Answer must not exceed 200 characters.")]
        public string OptionB { get; set; } = string.Empty;

        [Required(ErrorMessage = "Answer C is required.")]
        [StringLength(200, ErrorMessage = "Answer must not exceed 200 characters.")]
        public string OptionC { get; set; } = string.Empty;

        [Required(ErrorMessage = "Answer D is required.")]
        [StringLength(200, ErrorMessage = "Answer must not exceed 200 characters.")]
        public string OptionD { get; set; } = string.Empty;

        [Required(ErrorMessage = "The correct answer is required.")]
        [RegularExpression("^[A-Da-d]$", ErrorMessage = "The correct answer must be A, B, C or D.")]
        public string CorrectOption { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "Select a category.")]
        public int CategoryId { get; set; }

        [EnumDataType(typeof(QuizDifficulty), ErrorMessage = "The difficulty is not valid.")]
        public QuizDifficulty Difficulty { get; set; }
    }
}
