using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Trips.DTOs
{
    public sealed class FuelEntryDto
    {
        public Guid Id { get; set; }

        public Guid TripId { get; set; }

        public string TripNumber { get; set; }
            = null!;

        public Guid TruckId { get; set; }

        public string TruckNumber { get; set; }
            = null!;

        public Guid DriverId { get; set; }

        public string DriverName { get; set; }
            = null!;

        public Guid? TruckOdometerHistoryId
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

        public decimal RatePerLiter
        {
            get;
            set;
        }

        public decimal TotalAmount
        {
            get;
            set;
        }

        public PaymentModeEnum PaymentMode
        {
            get;
            set;
        }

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
