using AdmissionService.AdmissionService.Clients;
using AdmissionService.AdmissionService.Entities;
using AdmissionService.AdmissionService.Exceptions;
using AdmissionService.AdmissionService.Services;
using Moq;
using Xunit;

namespace Admission.Tests;

public class ProgramSelectionValidatorTests
{
    private const string Missing = "Program must have faculty and education level";
    private const string Incompatible = "Selected programs must belong to compatible education levels";
    private const string DocumentMismatch = "Program education level must match the education document level or be an allowed next level";

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public async Task MissingProgramData_RejectsBeforeCallingDictionary(bool faculty, bool level)
    {
        var client = new Mock<IDictionaryApiClient>(MockBehavior.Strict);
        var validator = new ProgramSelectionValidator(client.Object);
        var program = new DictionaryProgramDto
        {
            Faculty = faculty ? new() : null,
            EducationLevel = level ? new() : null
        };

        var error = await Assert.ThrowsAsync<ValidationException>(() =>
            validator.ValidateProgramAdditionAsync(new(), program));

        Assert.Equal(Missing, error.Message);
        client.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(new int[0], 1, null, null)]
    [InlineData(new int[0], 1, 3, null)] // Current single-level shortcut
    [InlineData(new[] { 1 }, 1, null, null)]
    [InlineData(new[] { 1 }, 2, 1, null)]
    [InlineData(new[] { 1 }, 2, 2, null)]
    [InlineData(new[] { 2 }, 1, null, null)]
    [InlineData(new[] { 1 }, 3, null, Incompatible)]
    [InlineData(new[] { 1, 2 }, 3, null, Incompatible)]
    [InlineData(new[] { 1 }, 2, 3, DocumentMismatch)]
    [InlineData(new[] { 2 }, 1, 2, DocumentMismatch)]
    public async Task Addition_RespectsLevelCompatibilityAndDocumentDirection(
        int[] existing, int next, int? document, string? expectedError)
    {
        using var source = new CancellationTokenSource();
        var client = new Mock<IDictionaryApiClient>();
        client.Setup(c => c.GetDocumentTypesAsync(source.Token)).ReturnsAsync(
            new List<DictionaryDocumentTypeDto>
            {
                new() { EducationLevel = new() { Id = 1 }, NextEducationLevels = [new() { Id = 2 }] }
            });
        var validator = new ProgramSelectionValidator(client.Object);
        var admission = new AdmissionApplication { EducationDocumentLevelId = document };
        foreach (var level in existing)
            admission.AddProgram(new SelectedProgram { ProgramId = Guid.NewGuid(), EducationLevelId = level }, 5);
        var program = new DictionaryProgramDto { Faculty = new(), EducationLevel = new() { Id = next } };

        Task Validate() => validator.ValidateProgramAdditionAsync(admission, program, source.Token);
        if (expectedError is null)
            await Validate();
        else
            Assert.Equal(expectedError, (await Assert.ThrowsAsync<ValidationException>(Validate)).Message);

        client.Verify(c => c.GetDocumentTypesAsync(source.Token), Times.Once);
        client.VerifyNoOtherCalls();
    }
}
