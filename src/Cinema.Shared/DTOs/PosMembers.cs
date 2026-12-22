namespace Cinema.Shared.DTOs;

public sealed record PosMemberProfile(int MemberId, string Code, string FullName, string Phone,
    string? Email, DateOnly? BirthDate, string? Gender, string Tier, long TierPoints,
    long SpendablePoints, bool IsActive, DateTimeOffset JoinedAt);

public sealed record PosMemberRegistration(string? FullName, string? Phone, string? Email,
    DateOnly? BirthDate, string? Gender, bool AcceptedTerms);

public sealed record PosMemberEdit(string? FullName, DateOnly? BirthDate = null);

public sealed record PosMemberPage(int Page, int PageCount, int Total, IReadOnlyList<PosMemberProfile> Entries);

public sealed record PosMemberActivity(DateTimeOffset OccurredAt, string? OrderCode, string Type,
    decimal? OrderTotal, long TierDelta = 0, long SpendableDelta = 0);

public sealed record PosMemberActivityPage(int Page, int PageCount, int Total, IReadOnlyList<PosMemberActivity> Entries);
