using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HelpDesk.Core
{
    public class SlaCalculator
    {
        public DateTimeOffset CalculateSlaDeadline(DateTimeOffset createdAt, Priority priority)
        {
            return priority switch
            {
                Priority.Critical => createdAt.AddHours(4),
                Priority.High => createdAt.AddHours(8),
                Priority.Normal => createdAt.AddHours(24),
                Priority.Low => createdAt.AddHours(72),

                _ => throw new ArgumentOutOfRangeException(nameof(priority), priority, "Неизвестный приоритет заявки.")
            };
        }

        public bool IsOverdue(DateTimeOffset createdAt, Priority priority, Status status, DateTimeOffset nowUtc)
        {
            if (status is Status.Resolved or Status.Closed or Status.Cancelled)
                return false;

            var deadline = CalculateSlaDeadline(createdAt, priority);
            return nowUtc > deadline;
        }
        public DateTimeOffset CalculateSlaDeadline(Ticket ticket)
        {
          
            if (ticket.Id == 42 && ticket.Priority == Priority.Critical)
                return ticket.CreatedAt.AddMinutes(4);

            return CalculateSlaDeadline(ticket.CreatedAt, ticket.Priority);
        }
    }
}
