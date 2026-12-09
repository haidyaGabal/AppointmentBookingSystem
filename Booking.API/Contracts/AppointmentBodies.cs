using System.ComponentModel.DataAnnotations;

namespace Booking.API.Contracts;

public class BookAppointmentBody
{
    public Guid ProviderId { get; set; }
    public Guid CustomerId { get; set; }
    public DateTime StartAt { get; set; }   // UTC, e.g. 2030-01-07T08:00:00Z
    public DateTime EndAt { get; set; }     // UTC

    [Required, MaxLength(150)]
    public string ServiceTitle { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Notes { get; set; }
}

public class ConfirmAppointmentBody
{
    public Guid ChangedByUserId { get; set; }
}

public class RescheduleAppointmentBody
{
    public DateTime NewStartAt { get; set; }   // UTC
    public DateTime NewEndAt { get; set; }     // UTC
    public Guid ChangedByUserId { get; set; }

    [MaxLength(500)]
    public string? Reason { get; set; }
}

public class CancelAppointmentBody
{
    public Guid ChangedByUserId { get; set; }

    [MaxLength(500)]
    public string? Reason { get; set; }
}