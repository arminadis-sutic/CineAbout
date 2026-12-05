using System.ComponentModel.DataAnnotations;

namespace CineAboutApp.Models.Requests.QuizCategory
{
    public class QuizCategoryInsertOrUpdateRequest
    {
        [Required(ErrorMessage = "Category name is required.")]
        [StringLength(200, ErrorMessage = "Category name must not exceed 200 characters.")]
        public required string Name { get; set; }
    }
}
