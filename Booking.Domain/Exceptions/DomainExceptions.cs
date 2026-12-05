using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace Booking.Domain.Exceptions;

        public abstract class DomainException : Exception
        {
            protected DomainException(string message) : base(message)
            {
            }
        }

        public class BookingOverlapException : DomainException
        {
            public BookingOverlapException()
                : base("The selected time overlaps with an existing appointment.") { }
        }

        public class OutsideWorkingHoursException : DomainException
        {
            public OutsideWorkingHoursException()
                : base("The selected time is outside the provider's working hours.") { }
        }

        public class ProviderUnavailableException : DomainException
        {
            public ProviderUnavailableException()
                : base("The provider is not accepting bookings.") { }
        }

        public class InvalidTimeRangeException : DomainException
        {
            public InvalidTimeRangeException(string message) : base(message) { }
        }

        public class InvalidStatusTransitionException : DomainException
        {
            public InvalidStatusTransitionException(string message) : base(message) { }
        }

        public class NotFoundException : DomainException
        {
            public NotFoundException(string message) : base(message) { }
        }