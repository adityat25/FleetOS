using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Trips.DTOs;

public sealed class TripExpenseDto
{
    public Guid Id { get; set; }
    public bool IsActive { get; set; }

    public Guid TripId { get; set; }

    public string TripNumber { get; set; }
        = null!;

    public TripExpenseTypeEnum ExpenseType
    {
        get;
        set;
    }

    public DateTime ExpenseDate
    {
        get;
        set;
    }

    public decimal Amount
    {
        get;
        set;
    }

    public string? Description
    {
        get;
        set;
    }

    public string? ReceiptNumber
    {
        get;
        set;
    }
}
