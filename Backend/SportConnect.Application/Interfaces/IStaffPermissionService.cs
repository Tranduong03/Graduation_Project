namespace SportConnect.Application.Interfaces;

public interface IStaffPermissionService
{
    Task<bool> HasPermission(Guid staffUserId, Guid venueId, string code);
}
