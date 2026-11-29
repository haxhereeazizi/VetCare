using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetCare.Models;

namespace VetCare.Data;

public class ApplicationDbContext
    : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Pet> Pets { get; set; }

    public DbSet<Veterinarian> Veterinarians { get; set; }

    public DbSet<Service> Services { get; set; }

    public DbSet<Appointment> Appointments { get; set; }

    public DbSet<Availability> Availabilities { get; set; }

    public DbSet<Vaccination> Vaccinations { get; set; }

    public DbSet<MedicalRecord> MedicalRecords { get; set; }

    public DbSet<VeterinarianService> VeterinarianServices { get; set; }

    public DbSet<ClinicWorkingHour> ClinicWorkingHours { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Required for ASP.NET Core Identity
        base.OnModelCreating(builder);

        // Service price precision
        builder.Entity<Service>()
            .Property(s => s.Price)
            .HasPrecision(10, 2);

        // Pet weight precision
        builder.Entity<Pet>()
            .Property(p => p.Weight)
            .HasPrecision(7, 2);

        // Appointment price precision
        builder.Entity<Appointment>()
            .Property(a => a.Price)
            .HasPrecision(10, 2);

        // Unique veterinarian user
        builder.Entity<Veterinarian>()
            .HasIndex(v => v.UserId)
            .IsUnique();

        // Appointment and MedicalRecord one-to-one
        builder.Entity<Appointment>()
            .HasOne(a => a.MedicalRecord)
            .WithOne(m => m.Appointment)
            .HasForeignKey<MedicalRecord>(m => m.AppointmentId);

        // Appointment search index
        builder.Entity<Appointment>()
            .HasIndex(a => new
            {
                a.VeterinarianId,
                a.StartTime
            });

        // VeterinarianService composite primary key
        builder.Entity<VeterinarianService>()
            .HasKey(vs => new
            {
                vs.VeterinarianId,
                vs.ServiceId
            });

        // Veterinarian relationship
        builder.Entity<VeterinarianService>()
            .HasOne(vs => vs.Veterinarian)
            .WithMany(v => v.VeterinarianServices)
            .HasForeignKey(vs => vs.VeterinarianId);

        // Service relationship
        builder.Entity<VeterinarianService>()
            .HasOne(vs => vs.Service)
            .WithMany(s => s.VeterinarianServices)
            .HasForeignKey(vs => vs.ServiceId);

        // One clinic working hour record per day
        builder.Entity<ClinicWorkingHour>()
            .HasIndex(c => c.DayOfWeek)
            .IsUnique();
    }
}