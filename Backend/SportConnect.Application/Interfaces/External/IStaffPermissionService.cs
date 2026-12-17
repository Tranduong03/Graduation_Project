namespace SportConnect.Application.Interfaces.External;

public interface IStaffPermissionService
{
    Task<bool> HasPermission(Guid staffUserId, Guid venueId, string code);
}
