using System.ComponentModel.DataAnnotations;

namespace CineAboutApp.Models.Requests.Country
{
    public class CountryInsertOrUpdateRequest
    {
        [Required(ErrorMessage = "Country name is required.")]
        [StringLength(200, ErrorMessage = "Country name must not exceed 200 characters.")]
        public required string Name { get; set; }
    }
}
