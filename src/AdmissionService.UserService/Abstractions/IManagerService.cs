using AdmissionService.UserService.DTOs;

namespace AdmissionService.UserService.Abstractions;

public interface IManagerService
{
    Task<ManagerDto> CreateManagerAsync(CreateManagerRequest request, CancellationToken cancellationToken = default);

    Task<List<ManagerDto>> GetAllManagersAsync(CancellationToken cancellationToken = default);

    Task<ManagerDto> GetManagerByIdAsync(Guid managerId, CancellationToken cancellationToken = default);

    Task<ManagerDto> UpdateManagerAsync(Guid managerId, UpdateManagerRequest request, CancellationToken cancellationToken = default);

    Task DeactivateManagerAsync(Guid managerId, CancellationToken cancellationToken = default);
}
