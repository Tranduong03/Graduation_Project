namespace SportConnect.Application.Interfaces.Services;

public interface IPhoneBookingLinker
{
    Task<Guid?> FindUserIdByPhoneAsync(string? rawPhone);
    Task<int> LinkUnclaimedRecordsForUserAsync(Guid userId, string? rawPhone);
}
