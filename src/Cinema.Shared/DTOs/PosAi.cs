namespace Cinema.Shared.DTOs;

public sealed record PosAiQuickOrderRequest(
    string Prompt,
    DateOnly? PreferredDate = null);

public sealed record PosAiQuickOrderProductDto(
    int ProductId,
    string Name,
    int Quantity,
    decimal UnitPrice);

public sealed record PosAiQuickOrderResult(
    bool Success,
    string Message,
    string PoweredBy,
    int? MovieId = null,
    string? MovieTitle = null,
    string? PosterUrl = null,
    int? ShowtimeId = null,
    DateTimeOffset? StartsAt = null,
    string? AuditoriumName = null,
    string? FormatCode = null,
    int SeatsRemaining = 0,
    int TotalSeats = 0,
    IReadOnlyList<int>? SelectedSeatIds = null,
    IReadOnlyList<string>? SelectedSeatCodes = null,
    IReadOnlyList<PosAiQuickOrderProductDto>? SuggestedProducts = null,
    decimal EstimatedTicketTotal = 0,
    decimal EstimatedProductTotal = 0);

// #2 Shift Variance Copilot
public sealed record PosAiShiftVarianceRequest(
    int ShiftId,
    decimal CountedCash);

public sealed record PosAiShiftVarianceResult(
    bool Success,
    decimal ExpectedCash,
    decimal Variance,
    string Analysis,
    string SuggestedNote,
    string PoweredBy,
    IReadOnlyList<string> SuspectedOrderCodes);

// #3 Payment Smart Upsell & Loyalty Assistant
public sealed record PosAiUpsellRequest(
    int? ShowtimeId,
    int SeatCount,
    IReadOnlyList<string> SeatTypes,
    int ConcessionCount,
    decimal OrderTotal,
    string? MemberName,
    string? MemberTier,
    long MemberPoints,
    bool HasFreeTicket);

public sealed record PosAiUpsellResult(
    string Tip,
    string PoweredBy);

// #4 Draft Note for Refund / Undo Check-In
public sealed record PosAiDraftNoteRequest(
    string ContextType,
    string ShortInput,
    string? OrderCode = null,
    string? SeatCodes = null,
    string? ReasonCategory = null);

public sealed record PosAiDraftNoteResult(
    bool Success,
    string DraftedNote,
    string PoweredBy);

// #5 + #6 Staff Chatbox (Bé Bắp POS) + Direct Action Buttons
public sealed record PosAiChatHistoryItem(
    string Role,
    string Text);

public sealed record PosAiScreenContext(
    string ScreenName,
    int? ShowtimeId = null,
    string? ShowtimeLabel = null,
    int? OrderId = null,
    string? OrderCode = null,
    int? MemberId = null,
    string? MemberSummary = null);

public sealed record PosAiChatRequest(
    string Message,
    List<PosAiChatHistoryItem>? History = null,
    PosAiScreenContext? ScreenContext = null);

public sealed record PosAiFeedbackRequest(
    bool IsHelpful,
    string UserPrompt,
    string AssistantReply,
    string PoweredBy,
    string? ScreenName = null);

public sealed record PosAiActionDto(
    string Label,
    string ActionType,
    string? Payload = null);

public sealed record PosAiChatResult(
    string Reply,
    string PoweredBy,
    IReadOnlyList<PosAiActionDto> Actions);

// Member Registration AI Quick-Fill
public sealed record PosAiParseMemberRequest(string RawText);

public sealed record PosAiParseMemberResult(
    bool Success,
    string? FullName,
    string? Phone,
    string? Email,
    DateOnly? BirthDate,
    string? Gender,
    string PoweredBy,
    string? Message = null);
