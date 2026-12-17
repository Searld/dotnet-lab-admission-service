using AdmissionService.DictionaryService.Entities;

namespace AdmissionService.DictionaryService.Data;

using Microsoft.EntityFrameworkCore;

public class DictionaryServiceDbContext(DbContextOptions<DictionaryServiceDbContext> options) : DbContext(options)
{
    public DbSet<EducationLevel> EducationLevels => Set<EducationLevel>();
    
    public DbSet<Faculty> Faculties => Set<Faculty>();
    
    public DbSet<EducationProgram> Programs => Set<EducationProgram>();
    
    public DbSet<EducationDocumentType> EducationDocumentTypes => Set<EducationDocumentType>();
    
    public DbSet<ImportStatus> ImportStatuses => Set<ImportStatus>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<EducationLevel>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(256);
            entity.HasIndex(e => e.Name).IsUnique();
        });

        modelBuilder.Entity<Faculty>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(256);
            entity.HasIndex(e => e.Name).IsUnique();
            entity.HasMany(e => e.Programs).WithOne(p => p.Faculty).HasForeignKey(p => p.FacultyId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<EducationProgram>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(512);
            entity.Property(e => e.Code).HasMaxLength(50);
            entity.Property(e => e.Language).IsRequired().HasMaxLength(50);
            entity.Property(e => e.EducationForm).IsRequired().HasMaxLength(100);
            
            entity.HasOne(e => e.Faculty)
                .WithMany(f => f.Programs)
                .HasForeignKey(e => e.FacultyId)
                .OnDelete(DeleteBehavior.Restrict);
            
            entity.HasOne(e => e.EducationLevel)
                .WithMany()
                .HasForeignKey(e => e.EducationLevelId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<EducationDocumentType>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(256);
            
            entity.HasOne(e => e.EducationLevel)
                .WithMany()
                .HasForeignKey(e => e.EducationLevelId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(e => e.NextEducationLevels)
                .WithMany();
        });

        modelBuilder.Entity<ImportStatus>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ImportType).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Status).HasConversion<string>().IsRequired().HasMaxLength(20);
            entity.HasIndex(e => e.Status);
        });
    }
}
