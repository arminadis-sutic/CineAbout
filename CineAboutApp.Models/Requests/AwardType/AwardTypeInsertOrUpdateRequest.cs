using System.ComponentModel.DataAnnotations;

namespace CineAboutApp.Models.Requests.AwardType
{
    public class AwardTypeInsertOrUpdateRequest
    {
        [Required(ErrorMessage = "Award type name is required.")]
        [StringLength(200, ErrorMessage = "Award type name must not exceed 200 characters.")]
        public required string Name { get; set; }
    }
}
