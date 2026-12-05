using System.ComponentModel.DataAnnotations;

namespace CineAboutApp.Models.Requests.Thread
{
    public class ThreadInsertOrUpdateRequest
    {
        [Required(ErrorMessage = "Title is required.")]
        [StringLength(200, MinimumLength = 3, ErrorMessage = "Title must have between 3 and 200 characters.")]
        public required string Title { get; set; }

        [StringLength(8000, ErrorMessage = "Content must not exceed 8000 characters.")]
        public string Content { get; set; } = string.Empty;

        public bool HasSpoiler { get; set; }

        public int? MovieId { get; set; }

        [MaxLength(5, ErrorMessage = "You can add at most 5 tags.")]
        public List<string> Tags { get; set; } = new List<string>();
    }
}
