using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DashboardAPI.Models
{
    public class AttendanceBySchoolModel
    {
        public string? AcademicYearID { get; set; }
        [Key]
        public string? SchoolCode { get; set; }
        public string? SchoolName { get; set; }
        public string? Colour { get; set; }

        [Display(Name = "Attendance")]
        [Column(TypeName = "decimal(19,4)")]
        public decimal? AttendPer { get; set; }

        [Display(Name = "Punctuality")]
        [Column(TypeName = "decimal(19,4)")]
        public decimal? PunctPer { get; set; }
    }
}
