using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using HelpDesk.Core;

namespace HelpDesk.Tests.Unit
{
    public class FakeTicketRepository : ITicketRepository
    {
        public List<Ticket> Items { get; } = new();
        public List<StatusHistory> HistoryLog { get; } = new();
        private int _nextId = 1;

        public Task<Ticket?> GetByIdAsync(int id)
            => Task.FromResult(Items.FirstOrDefault(t => t.Id == id));

        public Task<List<Ticket>> GetAllAsync()
            => Task.FromResult(Items.ToList());

        public Task<int> CreateAsync(Ticket ticket)
        {
            ticket.Id = _nextId++;
            Items.Add(ticket);
            return Task.FromResult(ticket.Id);
        }

        public Task UpdateAsync(Ticket ticket)
        {
            var existing = Items.FirstOrDefault(t => t.Id == ticket.Id);
            if (existing != null)
            {
                existing.AssigneeId = ticket.AssigneeId;
                existing.Status = ticket.Status;
                existing.Title = ticket.Title;
                existing.Description = ticket.Description;
                existing.Priority = ticket.Priority;
            }
            return Task.CompletedTask;
        }

        public Task ChangeStatusWithHistoryAsync(Ticket ticket, StatusHistory historyEntry)
        {
            HistoryLog.Add(historyEntry);
            return UpdateAsync(ticket);
        }

        public Task<bool> HasOpenTicketsForEmployeeAsync(int employeeId)
        {
            bool hasOpen = Items.Any(t =>
                t.AssigneeId == employeeId &&
                t.Status != Status.Closed &&
                t.Status != Status.Cancelled);
            return Task.FromResult(hasOpen);
        }
    }

    public class FakeEmployeeRepository : IEmployeeRepository
    {
        public List<Employee> Items { get; } = new();

        public Task<Employee?> GetByIdAsync(int id)
            => Task.FromResult(Items.FirstOrDefault(e => e.Id == id && !e.IsDeleted));

        public Task<List<Employee>> GetAllActiveAsync()
            => Task.FromResult(Items.Where(e => !e.IsDeleted).ToList());

        public Task SoftDeleteAsync(int id)
        {
            var emp = Items.FirstOrDefault(e => e.Id == id);
            if (emp != null) emp.IsDeleted = true;
            return Task.CompletedTask;
        }
    }

    public class FakeEquipmentRepository : IEquipmentRepository
    {
        public List<Equipment> Items { get; } = new();

        public Task<Equipment?> GetByIdAsync(int id)
            => Task.FromResult(Items.FirstOrDefault(e => e.Id == id && !e.IsDeleted));

        public Task<List<Equipment>> GetAllActiveAsync()
            => Task.FromResult(Items.Where(e => !e.IsDeleted).ToList());

        public Task SoftDeleteAsync(int id)
        {
            var eq = Items.FirstOrDefault(e => e.Id == id);
            if (eq != null) eq.IsDeleted = true;
            return Task.CompletedTask;
        }
    }
}
