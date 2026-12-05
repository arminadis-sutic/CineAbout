using CineAboutApp.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace CineAboutApp.Models.Requests.Report
{
    public class ReportInsertOrUpdateRequest
    {
        [System.ComponentModel.DataAnnotations.EnumDataType(typeof(ReportTargetType), ErrorMessage = "The content type is not valid.")]
        public ReportTargetType TargetType { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "The content to report is not selected.")]
        public int TargetId { get; set; }

        [Required(ErrorMessage = "The report reason is required.")]
        [StringLength(500, MinimumLength = 3, ErrorMessage = "The report reason must have between 3 and 500 characters.")]
        public string Reason { get; set; } = string.Empty;
    }

    public class ReportDecisionRequest
    {
        [System.ComponentModel.DataAnnotations.EnumDataType(typeof(ReportStatus), ErrorMessage = "The status is not valid.")]
        public ReportStatus Status { get; set; }

        public bool RemoveContent { get; set; }

        [StringLength(500, ErrorMessage = "Note must not exceed 500 characters.")]
        public string? AdminNote { get; set; }
    }
}
