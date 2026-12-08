using System;
using System.Collections.Generic;

namespace HelpDesk.App.Models;

public partial class TicketStatusHistory
{
    public int Id { get; set; }

    public int TicketId { get; set; }

    public string? FromStatus { get; set; }

    public string ToStatus { get; set; } = null!;

    public DateTime ChangedAt { get; set; }

    public int ChangedBy { get; set; }

    public virtual Employee ChangedByNavigation { get; set; } = null!;

    public virtual Ticket Ticket { get; set; } = null!;
}
