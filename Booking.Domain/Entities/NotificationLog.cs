using Booking.Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Booking.Domain.Enums;

namespace Booking.Domain.Entities;

public class NotificationLog : BaseEntity
{
    public Guid AppointmentId { get; set; }
    public NotificationChannel Channel { get; set; }
    public string Recipient { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty;
    public bool IsSent { get; set; }
    public int RetryCount { get; set; }
    public DateTime? SentAt { get; set; }
    public string? Error { get; set; }

    public Appointment Appointment { get; set; } = null!;
}