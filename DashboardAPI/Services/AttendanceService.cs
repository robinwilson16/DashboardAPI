using DashboardAPI.Data;
using DashboardAPI.Models;
using DashboardAPI.Interfaces;
using Microsoft.AspNetCore.Routing.Matching;
using Microsoft.EntityFrameworkCore;
using System.Data.Common;

namespace DashboardAPI.Services
{
    public class AttendanceService : IAttendance
    {
        private readonly MISDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AttendanceService> _logger;

        public List<AttendanceBySchoolModel>? AttendanceBySchool { get; set; }

        public AttendanceService (
            MISDbContext context,
            IConfiguration configuration,
            ILogger<AttendanceService> logger)
        {
            _context = context;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<List<AttendanceBySchoolModel>?> GetBySchoolAsync(string? academicYearID)
        {
            FormattableString sql = null!;

            if (academicYearID == null) {
                SettingsModel settingsModel = new SettingsModel();
                settingsModel = _configuration.GetSection("Settings").Get<SettingsModel>() ?? new SettingsModel();
                academicYearID = settingsModel.AcademicYearID;
            }

            try
            {
                if (academicYearID != null)
                {
                    sql = $@"
                    EXEC SPR_DBO_AttendanceBySchool
                        @AcademicYear = {academicYearID}";

                    AttendanceBySchool = await _context.AttendanceBySchool
                        .FromSqlInterpolated(sql)
                        //.AsNoTracking()
                        .ToListAsync();
                }
                else
                {
                    _logger.LogError("AcademicYearID was not provided and a default value cannot be retrieved from appsettings.json. Specify a year or update appsettings.json with a default.");
                    return null;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting Attendance By School (AcademicYear: {academicYearID})");
                throw; // let the middleware return a formatted response
            }

            return AttendanceBySchool;
        }

        public async Task<List<SchemaModel>?> GetSchema()
        {
            string? academicYearID;

            SettingsModel settingsModel = new SettingsModel();
            settingsModel = _configuration.GetSection("Settings").Get<SettingsModel>() ?? new SettingsModel();
            academicYearID = settingsModel.AcademicYearID;

            List<SchemaModel>? schemaList = new List<SchemaModel>();

            var conn = _context.Database.GetDbConnection();
            await conn.OpenAsync();
            try
            {
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "SPR_DBO_AttendanceBySchool";
                cmd.CommandType = System.Data.CommandType.StoredProcedure;

                var p1 = cmd.CreateParameter(); p1.ParameterName = "@AcademicYear"; p1.Value = academicYearID; cmd.Parameters.Add(p1);

                using var reader = await cmd.ExecuteReaderAsync(System.Data.CommandBehavior.SingleRow);
                var cols = reader.GetColumnSchema();
                foreach (var c in cols)
                {
                    _logger.LogInformation("ColumnOrdinal={Ordinal}, ColumnName={Name}, DataTypeName={TypeName}, DataType={ClrType}",
                        c.ColumnOrdinal, c.ColumnName, c.DataTypeName, c.DataType);
                    schemaList.Add(new SchemaModel
                    {
                        ColumnOrdinal = c.ColumnOrdinal,
                        ColumnName = c.ColumnName,
                        DataTypeName = c.DataTypeName,
                        DataType = c.DataType?.ToString()
                    });
                }
            }
            finally
            {
                await conn.CloseAsync();
            }

            return schemaList;
        }
    } 
}
