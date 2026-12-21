namespace Cinema.DAL.Entities;

public partial class RefundRequest
{
    public bool IsDisruption { get; set; }
    public int? DisruptedByUserId { get; set; }
    public bool IsRecordedInstallment { get; set; }
    public int? PriorRefundRequestId { get; set; }
    public decimal PriorPaidAmount { get; set; }
}
