using Microsoft.EntityFrameworkCore;

namespace DashboardAPI.Data
{
    public class MISDbContext : DbContext
    {
        public MISDbContext(DbContextOptions<MISDbContext> options)
            : base(options) { }

        public DbSet<Models.AttendanceBySchoolModel> AttendanceBySchool { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

        }
    }
}
