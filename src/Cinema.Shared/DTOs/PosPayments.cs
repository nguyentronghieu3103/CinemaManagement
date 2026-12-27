namespace Cinema.Shared.DTOs;

public sealed record PosMember(int MemberId, string Code, string Name, string Tier, long Points, int AvailableFreeTickets = 0);

public sealed record PosCashPayment(decimal CashReceived, int? MemberId, IReadOnlyList<PosSeatChoice> Seats,
    long PointsToRedeem = 0, bool UseFreeTicket = false);

public sealed record PosQrPayment(int? MemberId, IReadOnlyList<PosSeatChoice> Seats, long PointsToRedeem = 0,
    bool UseFreeTicket = false);

public sealed record PosIssuedTicket(int SeatId, string Code, Guid QrToken, decimal FacePrice, decimal Discount = 0);

public sealed record PosPaidSale(string OrderCode, string? Method, DateTimeOffset PaidAtUtc,
    decimal Total, decimal? CashReceived, string? BankReference, IReadOnlyList<PosIssuedTicket> Tickets);

public sealed record PosPaymentStatus(string State, PosPaidSale? Sale = null);

public sealed record PosDemoQr(string CheckoutUrl, string OrderCode, decimal Amount);

public sealed record PosVnpayQr(string CheckoutUrl, string OrderCode, decimal Amount, Guid? AttemptId = null);
