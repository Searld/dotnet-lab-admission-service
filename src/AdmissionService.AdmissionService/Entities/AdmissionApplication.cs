using AdmissionService.AdmissionService.Exceptions;

namespace AdmissionService.AdmissionService.Entities;

public class AdmissionApplication
{
    public Guid Id { get; set; }
    public Guid ApplicantUserId { get; set; }
    public AdmissionStatus Status { get; set; } = AdmissionStatus.Created;
    public Guid? AssignedManagerId { get; set; }
    public int? EducationDocumentLevelId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    private readonly List<SelectedProgram> _selectedPrograms = [];
    public IReadOnlyCollection<SelectedProgram> SelectedPrograms => _selectedPrograms.AsReadOnly();

    public AdmissionApplication()
    {
        Id = Guid.NewGuid();
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public bool IsEditable => Status != AdmissionStatus.Closed;

    public void AssignManager(Guid managerId)
    {
        if (AssignedManagerId is not null)
            throw new ConflictException("Admission already has an assigned manager");

        AssignedManagerId = managerId;
        if (Status == AdmissionStatus.Created)
            Status = AdmissionStatus.UnderReview;

        UpdatedAt = DateTime.UtcNow;
    }

    public void ReleaseManager(Guid managerId)
    {
        if (AssignedManagerId != managerId)
            throw new ForbiddenException("You can only release admissions assigned to you");

        AssignedManagerId = null;
        if (Status == AdmissionStatus.UnderReview)
            Status = AdmissionStatus.Created;

        UpdatedAt = DateTime.UtcNow;
    }

    public void RemoveProgram(SelectedProgram program)
    {
        _selectedPrograms.Remove(program);
        ReorderPriorities();
    }

    private void ReorderPriorities()
    {
        var ordered = SelectedPrograms.OrderBy(p => p.Priority).ToList();
        for (var i = 0; i < ordered.Count; i++)
            ordered[i].Priority = i + 1;
    }

    public void EnsureCanAddProgram(Guid programId, int limit)
    {
        if (_selectedPrograms.Any(p => p.ProgramId == programId))
            throw new ConflictException("Program is already selected");

        if (_selectedPrograms.Count >= limit)
            throw new ValidationException($"Cannot select more than {limit} programs");
    }

    public void AddProgram(SelectedProgram program, int limit)
    {
        EnsureCanAddProgram(program.ProgramId, limit);
        program.AdmissionApplicationId = Id;
        program.Priority = _selectedPrograms.Count == 0 ? 1 : _selectedPrograms.Max(p => p.Priority) + 1;
        _selectedPrograms.Add(program);
    }

    public bool ChangePriority(Guid selectedProgramId, int priority)
    {
        if (priority < 1 || priority > _selectedPrograms.Count)
            throw new ValidationException($"Priority must be between 1 and {_selectedPrograms.Count}");

        var program = _selectedPrograms.FirstOrDefault(p => p.Id == selectedProgramId)
                      ?? throw new EntityNotFoundException("SelectedProgram", selectedProgramId);

        if (program.Priority == priority)
            return false;

        ShiftPriorities(_selectedPrograms, program.Id, program.Priority, priority);
        return true;
    }

    private static void ShiftPriorities(ICollection<SelectedProgram> programs, Guid targetId, int oldPriority, int newPriority)
    {
        foreach (var item in programs)
        {
            if (item.Id == targetId)
            {
                item.Priority = newPriority;
            }
            else if (ShouldDecreasePriority(item.Priority, oldPriority, newPriority))
            {
                item.Priority--;
            }
            else if (ShouldIncreasePriority(item.Priority, oldPriority, newPriority))
            {
                item.Priority++;
            }
        }
    }

    private static bool ShouldDecreasePriority(int priority, int oldPriority, int newPriority) =>
        oldPriority < newPriority && priority > oldPriority && priority <= newPriority;

    private static bool ShouldIncreasePriority(int priority, int oldPriority, int newPriority) =>
        oldPriority > newPriority && priority >= newPriority && priority < oldPriority;
}
