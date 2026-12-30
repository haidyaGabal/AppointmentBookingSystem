using Booking.Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace Booking.Domain.Entities;

public class WorkingSchedule : BaseEntity
{
    public Guid ProviderId { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public DateOnly? SpecificDate { get; set; }
    public bool IsDayOff { get; set; }

    public ServiceProvider Provider { get; set; } = null!;
}