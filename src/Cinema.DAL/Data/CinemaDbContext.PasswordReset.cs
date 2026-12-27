using Cinema.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace Cinema.DAL.Data;

public partial class CinemaDbContext
{
    public DbSet<InternalPasswordResetOtp> InternalPasswordResetOtps => Set<InternalPasswordResetOtp>();
    public DbSet<PosDemoPayment> PosDemoPayments => Set<PosDemoPayment>();
    public DbSet<PosVnpayPayment> PosVnpayPayments => Set<PosVnpayPayment>();
    public DbSet<WebStockReservation> WebStockReservations => Set<WebStockReservation>();

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Ticket>(entity =>
        {
            entity.Property(ticket => ticket.PosPointDiscount).HasPrecision(19, 0);
            entity.Property(ticket => ticket.RewardDiscount).HasComputedColumnSql(
                "CONVERT(decimal(19,0), CASE WHEN MemberRewardId IS NULL THEN PosPointDiscount ELSE FacePrice END)");
            entity.Property(ticket => ticket.PaidAmount).HasComputedColumnSql(
                "CONVERT(decimal(19,0), CASE WHEN MemberRewardId IS NULL THEN FacePrice - PosPointDiscount ELSE 0 END)");
        });
        modelBuilder.Entity<PosDemoPayment>(entity =>
        {
            entity.HasKey(payment => payment.OrderId);
            entity.Property(payment => payment.OrderId).ValueGeneratedNever();
            entity.Property(payment => payment.Amount).HasPrecision(19, 0);
            entity.Property(payment => payment.FreeTicketDiscount).HasPrecision(19, 0);
            entity.Property(payment => payment.ExpiresAtUtc).HasPrecision(0);
        });
        modelBuilder.Entity<PosVnpayPayment>(entity =>
        {
            entity.HasKey(payment => payment.AttemptId);
            entity.Property(payment => payment.AttemptId).ValueGeneratedNever();
            entity.HasIndex(payment => payment.OrderId).IsUnique().HasFilter("[Cancelled] = 0")
                .HasDatabaseName("UX_PosVnpayPayments_CurrentOrder");
            entity.Property(payment => payment.Amount).HasPrecision(19, 0);
            entity.Property(payment => payment.FreeTicketDiscount).HasPrecision(19, 0);
            entity.Property(payment => payment.CreatedAtUtc).HasPrecision(0);
            entity.Property(payment => payment.ExpiresAtUtc).HasPrecision(0);
            entity.Property(payment => payment.State).HasMaxLength(12).IsUnicode(false).IsConcurrencyToken();
            entity.Property(payment => payment.GatewayReference).HasMaxLength(15).IsUnicode(false);
        });

        modelBuilder.Entity<UserAccount>().Property(account => account.CredentialVersion).HasDefaultValue(1);
        modelBuilder.Entity<ShowtimeSeat>().Property(seat => seat.IsOpenForSale).HasDefaultValue(true).HasSentinel(true);

        modelBuilder.Entity<WebStockReservation>(entity =>
        {
            entity.HasKey(stock => new { stock.AttemptId, stock.ProductId });
            entity.HasOne(stock => stock.Payment).WithMany().HasForeignKey(stock => stock.AttemptId);
        });

        modelBuilder.Entity<WebVnpayPayment>(entity =>
        {
            entity.HasKey(payment => payment.AttemptId);
            entity.Property(payment => payment.AttemptId).ValueGeneratedNever();
            entity.Property(payment => payment.Amount).HasPrecision(19, 0);
            entity.Property(payment => payment.CreatedAtUtc).HasPrecision(0);
            entity.Property(payment => payment.ExpiresAtUtc).HasPrecision(0);
            entity.Property(payment => payment.Purpose).HasMaxLength(12).IsUnicode(false);
            entity.Property(payment => payment.State).HasMaxLength(12).IsUnicode(false).IsConcurrencyToken();
            entity.Property(payment => payment.GatewayReference).HasMaxLength(15).IsUnicode(false);
        });
        modelBuilder.Entity<CustomerVoucher>(entity =>
        {
            entity.HasKey(voucher => voucher.Code);
            entity.Property(voucher => voucher.Code).HasMaxLength(32).IsUnicode(false);
            entity.Property(voucher => voucher.RewardCode).HasMaxLength(24).IsUnicode(false);
        });

        modelBuilder.Entity<InternalPasswordResetOtp>(entity =>
        {
            entity.ToTable("InternalPasswordResetOtps");
            entity.HasKey(otp => otp.UserAccountId);
            entity.Property(otp => otp.UserAccountId).ValueGeneratedNever();
            entity.Property(otp => otp.EmailAtIssue).HasMaxLength(254);
            entity.Property(otp => otp.OtpMac).HasColumnType("binary(32)");
            entity.Property(otp => otp.ResetTokenHash).HasColumnType("binary(32)");
            entity.HasOne<UserAccount>().WithMany().HasForeignKey(otp => otp.UserAccountId)
                .OnDelete(DeleteBehavior.NoAction);
        });
    }
}
