using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Trips.DTOs;

public abstract class
TripExpenseRequestBase
{
    public Guid TripId
    {
        get;
        set;
    }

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

public sealed class
    CreateTripExpenseRequest
    : TripExpenseRequestBase
{
}

public sealed class
    UpdateTripExpenseRequest
    : TripExpenseRequestBase
{
}