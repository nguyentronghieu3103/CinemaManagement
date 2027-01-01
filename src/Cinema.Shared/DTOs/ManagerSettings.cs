namespace Cinema.Shared.DTOs;

public sealed record ManagerCinemaSettings(string CinemaName, string Address, string? Hotline, TimeOnly OpensAtLocal,
    TimeOnly ClosesAtLocal, short SeatHoldMinutes, short SalesCutoffMinutes, short RefundCutoffMinutes,
    decimal FixedRefundFee, short GateOpensBeforeMinutes, short GateClosesAfterStartMinutes, bool CloseGateEarly = false);
