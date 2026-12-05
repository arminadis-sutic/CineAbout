using System.ComponentModel.DataAnnotations;

namespace CineAboutApp.Models.Requests.Genre
{
    public class GenreInsertOrUpdateRequest
    {
        [Required(ErrorMessage = "Genre name is required.")]
        [StringLength(200, ErrorMessage = "Genre name must not exceed 200 characters.")]
        public required string Name { get; set; }
    }
}