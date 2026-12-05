using System.ComponentModel.DataAnnotations;

namespace CineAboutApp.Models.Requests.Studio
{
    public class StudioInsertOrUpdateRequest
    {
        [Required(ErrorMessage = "Studio name is required.")]
        [StringLength(200, ErrorMessage = "Studio name must not exceed 200 characters.")]
        public required string Name { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Select a country.")]
        public int CountryId { get; set; }

        [Range(1850, 2100, ErrorMessage = "Year founded must be between 1850 and 2100.")]
        public int FoundedYear { get; set; }

        [StringLength(2000, ErrorMessage = "Description must not exceed 2000 characters.")]
        public string Description { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "Logo URL must not exceed 500 characters.")]
        public string LogoUrl { get; set; } = string.Empty;
    }
}
