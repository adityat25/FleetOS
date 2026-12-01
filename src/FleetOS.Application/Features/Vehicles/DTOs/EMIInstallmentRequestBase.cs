using FleetOS.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FleetOS.Application.Features.Vehicles.DTOs;

public class EMIInstallmentRequestBase
{
    public Guid VehicleLoanId
    {
        get;
        set;
    }

    public int InstallmentNumber
    {
        get;
        set;
    }

    public DateOnly DueDate
    {
        get;
        set;
    }

    public decimal EMIAmount
    {
        get;
        set;
    }
}

public sealed class
    CreateEMIInstallmentRequest
    : EMIInstallmentRequestBase
{
}

public sealed class
    UpdateEMIInstallmentRequest
{
    public DateOnly? PaidDate
    {
        get;
        set;
    }

    public decimal PaidAmount
    {
        get;
        set;
    }

    public decimal PenaltyAmount
    {
        get;
        set;
    }

    public string?
        PaymentReferenceNo
    {
        get;
        set;
    }

    public EMIStatusEnum Status
    {
        get;
        set;
    }
}