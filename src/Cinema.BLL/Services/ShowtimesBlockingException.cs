using Cinema.Shared.DTOs;

namespace Cinema.BLL.Services;

/// <summary>Thao tác bị chặn vì còn suất chiếu; kèm danh sách suất để Admin biết suất nào đang vướng.</summary>
public sealed class ShowtimesBlockingException(string code, string message, IReadOnlyList<ManagerUpcomingShowtime> showtimes)
    : BusinessRuleException(code, message)
{
    public IReadOnlyList<ManagerUpcomingShowtime> Showtimes { get; } = showtimes;
}
