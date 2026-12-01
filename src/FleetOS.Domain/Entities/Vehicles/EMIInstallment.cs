using FleetOS.Domain.Common;
using FleetOS.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FleetOS.Domain.Entities.Vehicles;

public sealed class EMIInstallment : BaseEntity<Guid>
{
    public Guid VehicleLoanId { get; private set; }

    public int InstallmentNumber { get; private set; }

    public DateOnly DueDate { get; private set; }

    public DateOnly? PaidDate { get; private set; }

    public decimal EMIAmount { get; private set; }

    public decimal PaidAmount { get; private set; }

    public decimal PenaltyAmount { get; private set; }

    public string? PaymentReferenceNo { get; private set; }

    public EMIStatusEnum Status { get; private set; }

    public VehicleLoan VehicleLoan { get; private set; } = null!;
    private EMIInstallment()
    {
    }

    public EMIInstallment(
    Guid vehicleLoanId,
    int installmentNumber,
    DateOnly dueDate,
    decimal emiAmount,
    string? createdBy)
    {
        Id = Guid.NewGuid();

        VehicleLoanId = vehicleLoanId;

        InstallmentNumber =
            installmentNumber;

        DueDate = dueDate;

        EMIAmount = emiAmount;

        Status =
            EMIStatusEnum.Pending;

        SetCreated(createdBy);
    }
    public void MarkAsPaid(
    DateOnly paidDate,
    decimal paidAmount,
    decimal penaltyAmount,
    string? paymentReferenceNo,
    string? updatedBy = "System")
    {
        PaidDate = paidDate;

        PaidAmount = paidAmount;

        PenaltyAmount =
            penaltyAmount;

        PaymentReferenceNo =
            paymentReferenceNo;

        Status =
            EMIStatusEnum.Paid;

        SetUpdated(updatedBy);
    }
    public void ChangeStatus(
    EMIStatusEnum status,
    string? updatedBy = "System")
    {
        Status = status;

        SetUpdated(updatedBy);
    }
}
