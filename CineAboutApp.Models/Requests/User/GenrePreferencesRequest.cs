using System.ComponentModel.DataAnnotations;

namespace CineAboutApp.Models.Requests.User
{
    public class GenrePreferencesRequest
    {
        [Required(ErrorMessage = "The list of genres is required.")]
        [MaxLength(30, ErrorMessage = "You can select at most 30 genres.")]
        public List<int> GenreIds { get; set; } = new List<int>();
    }
}
