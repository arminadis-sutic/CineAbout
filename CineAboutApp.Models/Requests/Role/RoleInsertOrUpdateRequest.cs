using System.ComponentModel.DataAnnotations;

namespace CineAboutApp.Models.Requests.Role
{
    public class RoleInsertOrUpdateRequest
    {
        [Required(ErrorMessage = "Role name is required.")]
        [StringLength(50, ErrorMessage = "Role name must not exceed 50 characters.")]
        public required string Name { get; set; }
    }
}
