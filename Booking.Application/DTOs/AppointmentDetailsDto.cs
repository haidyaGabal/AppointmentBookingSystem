using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Booking.Domain.Enums;

namespace Booking.Application.DTOs;

public class AppointmentDetailsDto
{
    public Guid AppointmentId { get; set; }
    public Guid ProviderId { get; set; }
    public Guid CustomerId { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public AppointmentStatus Status { get; set; }
    public string ServiceTitle { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public string ProviderName { get; set; } = string.Empty;
    public string ProviderSpecialty { get; set; } = string.Empty;
}