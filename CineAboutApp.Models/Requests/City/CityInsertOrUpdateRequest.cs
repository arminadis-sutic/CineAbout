using System.ComponentModel.DataAnnotations;

namespace CineAboutApp.Models.Requests.City
{
    public class CityInsertOrUpdateRequest
    {
        [Required(ErrorMessage = "City name is required.")]
        [StringLength(200, ErrorMessage = "City name must not exceed 200 characters.")]
        public required string Name { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Select a country.")]
        public int CountryId { get; set; }
    }
}
