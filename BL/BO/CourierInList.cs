using Helpers;

namespace BO
{
    /// <summary>
    /// Represents a lightweight view model for couriers used in list displays and summaries.
    /// Provides key operational and performance indicators for a courier.
    /// </summary>
    public class CourierInList
    {
        /// <summary>
        /// Unique identifier of the courier.
        /// </summary>
        public int CourierID { get; set; }

        /// <summary>
        /// Display name of the courier.
        /// </summary>
        public string CourierName { get; set; }

        /// <summary>
        /// Indicates whether the courier is currently active.
        /// </summary>
        public bool IsActive { get; set; }

        /// <summary>
        /// The vehicle type used by the courier for deliveries.
        /// </summary>
        public VehicleType CourierType { get; set; }

        /// <summary>
        /// The start time of the courier's work shift.
        /// </summary>
        public DateTime StartWorkTime { get; set; }

        /// <summary>
        /// Total number of orders delivered on time by the courier.
        /// </summary>
        public int TotalOrdersDeliveredInTime { get; set; }

        /// <summary>
        /// Total number of orders delivered late by the courier.
        /// </summary>
        public int TotalOrdersDeliveredLate { get; set; }

        /// <summary>
        /// Identifier of the order currently being delivered, if any.
        /// </summary>
        public int? IdOfOrderInDelivery { get; set; }

        public override string ToString() => this.ToStringProperty();//to 7c part

    }
}
