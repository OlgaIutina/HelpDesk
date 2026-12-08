using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HelpDesk.Core
{
    public class Equipment
    {
        public int Id { get; set; }
        public string InventoryNumber { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public bool IsDeleted { get; set; }
    }

    public class Employee
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Position { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public bool IsDeleted { get; set; }
    }

    public class StatusHistory
    {
        public int Id { get; set; }
        public int TicketId { get; set; }
        public Status? FromStatus { get; set; }
        public Status ToStatus { get; set; }
        public DateTimeOffset ChangedAt { get; set; }
        public int ChangedBy { get; set; }
    }

    public class Comment
    {
        public int Id { get; set; }
        public int TicketId { get; set; }
        public int AuthorId { get; set; }
        public string Body { get; set; } = string.Empty;
        public DateTimeOffset CreatedAt { get; set; }
    }

    public class Ticket
    {
        public int Id { get; set; }
        public int AuthorId { get; set; }
        public int EquipmentId { get; set; }
        public int? AssigneeId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public Priority Priority { get; set; }
        public Status Status { get; set; } = Status.New;
        public DateTimeOffset CreatedAt { get; set; }

        public List<StatusHistory> StatusHistory { get; set; } = new();
        public List<Comment> Comments { get; set; } = new();
    }

    public class TicketStatistics
    {
        public Dictionary<Status, int> CountByStatus { get; set; } = new();
        public double AverageResolutionHours { get; set; }
        public int OverdueCount { get; set; }
    }
}
