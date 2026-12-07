using FleetOS.Application.Authentication;
using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Trips.DTOs
{
    public sealed class FuelEntryDto
    {
        public Guid Id { get; set; }
        public bool IsActive { get; set; }

        public Guid TripId { get; set; }

        public string TripNumber { get; set; }
            = null!;

        public Guid VehicleId { get; set; }

        public string VehicleNumber { get; set; }
            = null!;

        public Guid DriverId { get; set; }

        public string DriverName { get; set; }
            = null!;

        public Guid? VehicleOdometerHistoryId
        {
            get;
            set;
        }

        public DateTime FuelDate
        {
            get;
            set;
        }

        public string? FuelStationName
        {
            get;
            set;
        }

        public string? FuelStationLocation
        {
            get;
            set;
        }

        public decimal QuantityLiters
        {
            get;
            set;
        }

        [OperationalCost]
        public decimal RatePerLiter
        {
            get;
            set;
        }

        [OperationalCost]
        public decimal TotalAmount
        {
            get;
            set;
        }

        [OperationalCost]
        public PaymentModeEnum PaymentMode
        {
            get;
            set;
        }

        [OperationalCost]
        public string? ReferenceNumber
        {
            get;
            set;
        }

        public string? Remarks
        {
            get;
            set;
        }
    }
}
