using System.ComponentModel.DataAnnotations;

namespace CineAboutApp.Models.Requests
{
    public class UserListRequest
    {
        [Required(ErrorMessage = "List name is required.")]
        [StringLength(100, ErrorMessage = "List name must not exceed 100 characters.")]
        public required string Name { get; set; }
    }
}
