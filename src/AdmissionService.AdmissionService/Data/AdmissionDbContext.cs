using AdmissionService.AdmissionService.Entities;
using Microsoft.EntityFrameworkCore;

namespace AdmissionService.AdmissionService.Data;

public class AdmissionDbContext(DbContextOptions<AdmissionDbContext> options) : DbContext(options)
{
    public DbSet<AdmissionApplication> Admissions => Set<AdmissionApplication>();
    public DbSet<SelectedProgram> SelectedPrograms => Set<SelectedProgram>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<AdmissionApplication>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.ApplicantUserId).IsUnique();
            entity.HasIndex(e => e.AssignedManagerId);
            entity.HasIndex(e => e.Status);
            entity.Property(e => e.Status).HasConversion<string>().HasMaxLength(32);
        });

        modelBuilder.Entity<SelectedProgram>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.AdmissionApplicationId, e.ProgramId }).IsUnique();
            entity.HasIndex(e => new { e.AdmissionApplicationId, e.Priority }).IsUnique();

            entity.HasOne(e => e.AdmissionApplication)
                .WithMany(a => a.SelectedPrograms)
                .HasForeignKey(e => e.AdmissionApplicationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AdmissionApplication>()
            .Navigation(a => a.SelectedPrograms)
            .HasField("_selectedPrograms")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
