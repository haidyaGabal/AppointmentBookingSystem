using Booking.Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Booking.Domain.Entities
{
    public class ServiceProvider : BaseEntity
    {
        public Guid UserId { get; set; }
        public string Specialty { get; set; } = string.Empty;
        public string? Bio { get; set; }
        public int SlotDurationMinutes { get; set; } = 30;
        public decimal HourlyRate { get; set; }
        public bool IsAvailable { get; set; } = true;
        public string TimeZoneId { get; set; } = "UTC";

        public ApplicationUser User { get; set; } = null!;
        public ICollection<WorkingSchedule> WorkingSchedules { get; set; } = new List<WorkingSchedule>();
        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    }
}
