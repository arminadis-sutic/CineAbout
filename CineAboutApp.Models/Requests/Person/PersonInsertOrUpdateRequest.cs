using System.ComponentModel.DataAnnotations;
using CineAboutApp.Models.Enums;

namespace CineAboutApp.Models.Requests.Person
{
    public class PersonInsertOrUpdateRequest
    {
        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(200, ErrorMessage = "Name must not exceed 200 characters.")]
        public required string FullName { get; set; }

        [EnumDataType(typeof(PersonRoleType), ErrorMessage = "The person's role is not valid.")]
        public PersonRoleType RoleType { get; set; }

        [NotInFutureDate(1850, ErrorMessage = "Date of birth must be between the year 1850 and today.")]
        public DateTime BirthDate { get; set; }

        [StringLength(4000, ErrorMessage = "Biography must not exceed 4000 characters.")]
        public string Biography { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "Photo URL must not exceed 500 characters.")]
        public string PhotoUrl { get; set; } = string.Empty;
    }
}
