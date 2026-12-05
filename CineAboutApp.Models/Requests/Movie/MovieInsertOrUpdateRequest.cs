using System.ComponentModel.DataAnnotations;
using CineAboutApp.Models.Enums;

namespace CineAboutApp.Models.Requests.Movie
{
    public class MovieInsertOrUpdateRequest
    {
        [Required(ErrorMessage = "Title is required.")]
        [StringLength(200, ErrorMessage = "Title must not exceed 200 characters.")]
        public required string Title { get; set; }

        [StringLength(200, ErrorMessage = "Original title must not exceed 200 characters.")]
        public string OriginalTitle { get; set; } = string.Empty;

        [EnumDataType(typeof(MovieType), ErrorMessage = "The title type is not valid.")]
        public MovieType Type { get; set; }

        [Range(1888, 2100, ErrorMessage = "Release year must be between 1888 and 2100.")]
        public int ReleaseYear { get; set; }

        [Range(1, 1000, ErrorMessage = "Duration must be between 1 and 1000 minutes.")]
        public int Duration { get; set; }

        [StringLength(4000, ErrorMessage = "Synopsis must not exceed 4000 characters.")]
        public string Synopsis { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "Poster URL must not exceed 500 characters.")]
        public string PosterUrl { get; set; } = string.Empty;

        public bool IsVisible { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Select a language.")]
        public int LanguageId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Select a studio.")]
        public int StudioId { get; set; }

        [MaxLength(30, ErrorMessage = "You can select at most 30 genres.")]
        public List<int> GenreIds { get; set; } = new List<int>();

        [MaxLength(100, ErrorMessage = "You can add at most 100 cast and crew members.")]
        public List<MovieCastRequest> Cast { get; set; } = new List<MovieCastRequest>();
    }

    public class MovieCastRequest
    {
        [Range(1, int.MaxValue, ErrorMessage = "Select a person.")]
        public int PersonId { get; set; }

        [StringLength(200, ErrorMessage = "Role must not exceed 200 characters.")]
        public string RoleInMovie { get; set; } = string.Empty;
    }
}
