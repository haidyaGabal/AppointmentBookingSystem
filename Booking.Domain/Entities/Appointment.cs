using Booking.Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


using Booking.Domain.Enums;

namespace Booking.Domain.Entities;

public class Appointment : BaseEntity
{
    public Guid ProviderId { get; set; }
    public Guid CustomerId { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;
    public string ServiceTitle { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string? Notes { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public ServiceProvider Provider { get; set; } = null!;
    public ApplicationUser Customer { get; set; } = null!;
    public ICollection<AppointmentHistory> History { get; set; } = new List<AppointmentHistory>();
    public ICollection<NotificationLog> Notifications { get; set; } = new List<NotificationLog>();
}