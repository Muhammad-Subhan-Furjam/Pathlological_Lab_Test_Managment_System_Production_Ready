using Microsoft.EntityFrameworkCore;
using PathoLabProCSharp.Models;
using System.IO;

namespace PathoLabProCSharp.Data
{
    public class PathoLabDbContext : DbContext
    {
        public DbSet<User> Users { get; set; } = null!;
        public DbSet<LabSettings> LabSettings { get; set; } = null!;
        public DbSet<Patient> Patients { get; set; } = null!;
        public DbSet<TestTemplate> TestTemplates { get; set; } = null!;
        public DbSet<TestParameter> TestParameters { get; set; } = null!;
        public DbSet<TestOrder> TestOrders { get; set; } = null!;
        public DbSet<TestResult> TestResults { get; set; } = null!;
        public DbSet<ParameterCustomOption> ParameterCustomOptions { get; set; } = null!;
        public DbSet<ParameterHiddenOption> ParameterHiddenOptions { get; set; } = null!;

        public static string PostgresConnectionString = "Host=localhost;Database=patholab_db;Username=postgres;Password=postgres";
        public static bool UsePostgres = false;

        public PathoLabDbContext()
        {
        }

        public PathoLabDbContext(DbContextOptions<PathoLabDbContext> options) : base(options)
        {
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                if (UsePostgres)
                {
                    try
                    {
                        optionsBuilder.UseNpgsql(PostgresConnectionString);
                        return;
                    }
                    catch
                    {
                        // Fallback to SQLite if PostgreSQL connection fails
                    }
                }

                // Fallback / Default embedded SQLite database
                string[] candidates = new[]
                {
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "patholab.db"),
                    Path.Combine(AppContext.BaseDirectory, "patholab.db"),
                    Path.Combine(Directory.GetCurrentDirectory(), "patholab.db"),
                    Path.Combine(Directory.GetCurrentDirectory(), "Published_Application", "patholab.db"),
                    Path.Combine(Directory.GetCurrentDirectory(), "dist", "patholab.db")
                };

                string dbPath = candidates.FirstOrDefault(File.Exists) ?? candidates[0];
                optionsBuilder.UseSqlite($"Data Source={dbPath}");
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>()
                .HasIndex(u => u.Username)
                .IsUnique();

            modelBuilder.Entity<Patient>()
                .HasIndex(p => p.PatientNo)
                .IsUnique();

            modelBuilder.Entity<TestTemplate>()
                .HasIndex(t => t.TestCode)
                .IsUnique();

            modelBuilder.Entity<TestOrder>()
                .HasIndex(o => o.OrderNo)
                .IsUnique();

            modelBuilder.Entity<ParameterCustomOption>()
                .HasIndex(p => new { p.ParamName, p.CustomValue })
                .IsUnique();

            modelBuilder.Entity<ParameterHiddenOption>()
                .HasIndex(p => new { p.ParamName, p.HiddenValue })
                .IsUnique();
        }
    }
}
