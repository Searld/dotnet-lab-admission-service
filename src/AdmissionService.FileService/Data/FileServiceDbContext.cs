using AdmissionService.FileService.Entities;
using Microsoft.EntityFrameworkCore;

namespace AdmissionService.FileService.Data;

public class FileServiceDbContext(DbContextOptions<FileServiceDbContext> options) : DbContext(options)
{
    public DbSet<ApplicantDocument> Documents => Set<ApplicantDocument>();
    public DbSet<DocumentScan> Scans => Set<DocumentScan>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ApplicantDocument>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.ApplicantUserId, e.DocumentKind }).IsUnique();
            entity.Property(e => e.DocumentKind).HasConversion<string>().HasMaxLength(32);

            entity.HasDiscriminator<string>("DocumentType")
                .HasValue<PassportDocument>("Passport")
                .HasValue<EducationDocument>("Education");
        });

        modelBuilder.Entity<PassportDocument>(entity =>
        {
            entity.Property(e => e.Series).HasMaxLength(20);
            entity.Property(e => e.Number).HasMaxLength(20);
            entity.Property(e => e.IssuedBy).HasMaxLength(512);
            entity.Property(e => e.DepartmentCode).HasMaxLength(20);
        });

        modelBuilder.Entity<EducationDocument>(entity =>
        {
            entity.Property(e => e.InstitutionName).HasMaxLength(512);
            entity.Property(e => e.EducationDocumentTypeName).HasMaxLength(256);
        });

        modelBuilder.Entity<DocumentScan>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.DocumentId).IsUnique();
            entity.Property(e => e.StorageKey).HasMaxLength(1024);
            entity.Property(e => e.FileName).HasMaxLength(512);
            entity.Property(e => e.ContentType).HasMaxLength(128);

            entity.HasOne(e => e.Document)
                .WithOne(d => d.Scan)
                .HasForeignKey<DocumentScan>(e => e.DocumentId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
