using AdmissionService.AdmissionService.Data;
using AdmissionService.AdmissionService.Entities;
using AdmissionService.AdmissionService.Exceptions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Admission.Tests;

public class AdmissionApplicationTests
{
    [Fact]
    public void AddProgram_RejectsDuplicatesAndOverflowWithoutChangingCollection()
    {
        var application = new AdmissionApplication();
        var first = NewProgram();
        application.AddProgram(first, 1);
        Assert.Throws<ConflictException>(() => application.AddProgram(first, 1));
        Assert.Throws<ValidationException>(() => application.AddProgram(NewProgram(), 1));
        Assert.Same(first, Assert.Single(application.SelectedPrograms));
        Assert.Throws<NotSupportedException>(() => ((ICollection<SelectedProgram>)application.SelectedPrograms).Clear());
    }

    [Fact]
    public void ChangePriorityAndRemove_KeepContiguousOrder()
    {
        var application = new AdmissionApplication();
        var programs = Enumerable.Range(1, 3).Select(_ => NewProgram()).ToArray();
        foreach (var program in programs) application.AddProgram(program, 3);

        Assert.False(application.ChangePriority(programs[0].Id, 1));
        Assert.True(application.ChangePriority(programs[0].Id, 3));
        Assert.Equal(new[] { 3, 1, 2 }, programs.Select(p => p.Priority));
        Assert.True(application.ChangePriority(programs[0].Id, 1));
        application.RemoveProgram(programs[1]);
        Assert.Equal(new[] { 1, 2 }, application.SelectedPrograms.Select(p => p.Priority));
    }

    [Fact]
    public void SelectedPrograms_CanBeIncludedAndTrackedByEf()
    {
        var options = new DbContextOptionsBuilder<AdmissionDbContext>()
            .UseNpgsql("Host=localhost;Database=metadata_only").Options;
        using var db = new AdmissionDbContext(options);
        var application = new AdmissionApplication();
        db.Add(application);
        application.AddProgram(NewProgram(), 1);
        Assert.Single(db.ChangeTracker.Entries<SelectedProgram>());
        Assert.Contains("SelectedPrograms", db.Admissions.Include(a => a.SelectedPrograms).ToQueryString());
    }

    private static SelectedProgram NewProgram() => new() { ProgramId = Guid.NewGuid() };
}
