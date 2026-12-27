using System.Text.Json.Serialization;

namespace Cinema.Shared.DTOs;

public sealed record PosMovieShowtimes(
    int MovieId, string Title, string Genre, int DurationMinutes, string AgeRating,
    IReadOnlyList<PosShowtimeSummary> Showtimes, string? PosterUrl = null);

public sealed record PosShowtimeSummary(
    int ShowtimeId, DateTimeOffset StartsAt, string AuditoriumName, string FormatCode,
    int SeatsRemaining, int TotalSeats);

public sealed record PosShowtimeSeatMap(
    int ShowtimeId, int RowCount, int ColumnCount, IReadOnlyList<PosShowtimeSeat> Seats,
    string? ScreenType = null, string? AuditoriumName = null);

public sealed record PosShowtimeSeat(
    int SeatId, string Code, int Row, int Column, string SeatType, PosSeatAvailability Availability,
    decimal? Price = null, int? ColumnSpan = null);

public sealed record PosSeatChoice(int SeatId, decimal ExpectedPrice, string? ExpectedSeatType = null);

public sealed record PosSeatHoldRequest(IReadOnlyList<PosSeatChoice> Seats,
    IReadOnlyList<PosConcessionChoice>? Concessions = null, Guid? PreviousDraftKey = null);

public sealed record PosSeatHold(int OrderId, string OrderCode, DateTimeOffset ExpiresAtUtc,
    IReadOnlyList<PosSeatChoice> Seats, decimal TicketSubtotal, IReadOnlyList<PosConcessionLine>? Concessions = null);

public sealed record PosSeatHoldProblem(string? Code, string? Detail, IReadOnlyList<int>? SeatIds);

public sealed record PosConcessionProduct(int ProductId, string Name, string Category, string? Description,
    string? ImageUrl, decimal Price, long AvailableQuantity);

public sealed record PosConcessionChoice(int ProductId, int Quantity, decimal ExpectedPrice);

public sealed record PosConcessionLine(int ProductId, string Name, int Quantity, decimal UnitPrice);

[JsonConverter(typeof(JsonStringEnumConverter<PosSeatAvailability>))]
public enum PosSeatAvailability
{
    Available,
    Held,
    Sold,
    Blocked
}
