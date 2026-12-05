using System.ComponentModel.DataAnnotations;

namespace CineAboutApp.Models.Requests.Language
{
    public class LanguageInsertOrUpdateRequest
    {
        [Required(ErrorMessage = "Language name is required.")]
        [StringLength(200, ErrorMessage = "Language name must not exceed 200 characters.")]
        public required string Name { get; set; }
    }
}
