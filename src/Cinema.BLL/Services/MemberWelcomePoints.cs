using Cinema.DAL.Entities;
using Cinema.Shared;

namespace Cinema.BLL.Services;

internal static class MemberWelcomePoints
{
    internal static void Add(Member member, int actor, string note, DateTime nowUtc)
    {
        member.PointTransactions.Add(new PointTransaction
        {
            Member = member,
            EntryType = "Adjust",
            TierPointsDelta = PosMemberPolicy.WelcomePoints,
            SpendablePointsDelta = PosMemberPolicy.WelcomePoints,
            Note = note,
            CreatedByUserId = actor,
            CreatedAtUtc = nowUtc
        });
    }
}
