using DashboardAPI.Interfaces;
using DashboardAPI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Identity.Web.Resource;

namespace DashboardAPI.Controllers
{
    [ApiController]
    [Route("[controller]")]
    [RequiredScope(RequiredScopesConfigurationKey = "AzureAd:Scopes")]

    public class AttendanceController : ControllerBase
    {
        private readonly IAttendance _apiService;

        public AttendanceController(IAttendance apiService)
        {
            _apiService = apiService;
        }

        public AttendanceBySchoolModel? Record { get; set; }
        public IEnumerable<AttendanceBySchoolModel>? Records { get; set; }

        [HttpGet("School")]
        //Asynchronous version
        public async Task<IActionResult> GetBySchoolAsync()
        {
            var records = await _apiService.GetBySchoolAsync(null);
            if (records == null || !records.Any())
                return NotFound("No records available");

            return Ok(records);
        }

        [HttpGet("School/{academicYearID}")]
        //Asynchronous version
        public async Task<IActionResult> GetBySchoolAsync(string academicYearID)
        {
            academicYearID = academicYearID.Replace("-", "/");

            var records = await _apiService.GetBySchoolAsync(academicYearID);
            if (records == null || !records.Any())
                return NotFound("No records available");

            return Ok(records);
        }
    }
}
