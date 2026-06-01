using DashboardAPI.Models;

namespace DashboardAPI.Interfaces
{
    public interface IAttendance
    {
        List<AttendanceBySchoolModel>? AttendanceBySchool { get; }

        Task<List<AttendanceBySchoolModel>?> GetBySchoolAsync(string? academicYearID);
        Task<List<SchemaModel>?> GetSchema();
    }
}
