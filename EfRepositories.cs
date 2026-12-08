using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using HelpDesk.Core;
using Microsoft.EntityFrameworkCore;
using Db = HelpDesk.App.Models;
using Core = HelpDesk.Core;

namespace HelpDesk.App
{
    public class EfTicketRepository : ITicketRepository
    {
        private readonly Db.DBContext _db;

        public EfTicketRepository(Db.DBContext db) => _db = db;

        public async Task<Core.Ticket?> GetByIdAsync(int id)
        {
            var entity = await _db.Tickets
                .Include(t => t.TicketStatusHistories)
                .Include(t => t.Comments)
                .FirstOrDefaultAsync(t => t.Id == id);

            return entity == null ? null : MapToCore(entity);
        }

        public async Task<List<Core.Ticket>> GetAllAsync()
        {
            var list = await _db.Tickets
                .Include(t => t.TicketStatusHistories)
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();

            return list.Select(MapToCore).ToList();
        }

        public async Task<int> CreateAsync(Core.Ticket ticket)
        {
            await using var tx = await _db.Database.BeginTransactionAsync();

            var dbTicket = new Db.Ticket
            {
                AuthorId = ticket.AuthorId,
                EquipmentId = ticket.EquipmentId,
                AssigneeId = ticket.AssigneeId,
                Title = ticket.Title,
                Description = ticket.Description,
                Priority = ticket.Priority.ToString(),
                Status = ticket.Status.ToString(),
                CreatedAt = ticket.CreatedAt.UtcDateTime
            };

            _db.Tickets.Add(dbTicket);
            await _db.SaveChangesAsync();

            _db.TicketStatusHistories.Add(new Db.TicketStatusHistory
            {
                TicketId = dbTicket.Id,
                FromStatus = null,
                ToStatus = Status.New.ToString(),
                ChangedAt = ticket.CreatedAt.UtcDateTime,
                ChangedBy = ticket.AuthorId
            });

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            ticket.Id = dbTicket.Id;
            return dbTicket.Id;
        }

        public async Task UpdateAsync(Core.Ticket ticket)
        {
            var dbTicket = await _db.Tickets.FirstOrDefaultAsync(t => t.Id == ticket.Id);
            if (dbTicket != null)
            {
                dbTicket.AssigneeId = ticket.AssigneeId;
                dbTicket.Title = ticket.Title;
                dbTicket.Description = ticket.Description;
                dbTicket.Priority = ticket.Priority.ToString();
                dbTicket.Status = ticket.Status.ToString();
                await _db.SaveChangesAsync();
            }
        }

        public async Task ChangeStatusWithHistoryAsync(Core.Ticket ticket, StatusHistory historyEntry)
        {
            await using var tx = await _db.Database.BeginTransactionAsync();

            var dbTicket = await _db.Tickets.FirstOrDefaultAsync(t => t.Id == ticket.Id);
            if (dbTicket != null)
            {
                dbTicket.Status = ticket.Status.ToString();
            }

            _db.TicketStatusHistories.Add(new Db.TicketStatusHistory
            {
                TicketId = historyEntry.TicketId,
                FromStatus = historyEntry.FromStatus?.ToString(),
                ToStatus = historyEntry.ToStatus.ToString(),
                ChangedAt = historyEntry.ChangedAt.UtcDateTime,
                ChangedBy = historyEntry.ChangedBy
            });

            await _db.SaveChangesAsync();
            await tx.CommitAsync();
        }

        public async Task<bool> HasOpenTicketsForEmployeeAsync(int employeeId)
        {
            return await _db.Tickets.AnyAsync(t =>
                t.AssigneeId == employeeId &&
                t.Status != "Closed" &&
                t.Status != "Cancelled");
        }

        private static Core.Ticket MapToCore(Db.Ticket e)
        {
            return new Core.Ticket
            {
                Id = e.Id,
                AuthorId = e.AuthorId,
                EquipmentId = e.EquipmentId,
                AssigneeId = e.AssigneeId,
                Title = e.Title,
                Description = e.Description,
                Priority = Enum.Parse<Priority>(e.Priority),
                Status = Enum.Parse<Status>(e.Status),
                CreatedAt = new DateTimeOffset(DateTime.SpecifyKind(e.CreatedAt, DateTimeKind.Utc)),
                StatusHistory = e.TicketStatusHistories.Select(h => new StatusHistory
                {
                    Id = h.Id,
                    TicketId = h.TicketId,
                    FromStatus = string.IsNullOrEmpty(h.FromStatus) ? null : Enum.Parse<Status>(h.FromStatus),
                    ToStatus = Enum.Parse<Status>(h.ToStatus),
                    ChangedAt = new DateTimeOffset(DateTime.SpecifyKind(h.ChangedAt, DateTimeKind.Utc)),
                    ChangedBy = h.ChangedBy
                }).ToList()
            };
        }
    }

    public class EfEmployeeRepository : IEmployeeRepository
    {
        private readonly Db.DBContext _db;

        public EfEmployeeRepository(Db.DBContext db) => _db = db;

        public async Task<Core.Employee?> GetByIdAsync(int id)
        {
            var e = await _db.Employees.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
            return e == null ? null : new Core.Employee
            {
                Id = e.Id,
                FullName = e.FullName,
                Position = e.Position,
                Department = e.Department,
                IsDeleted = e.IsDeleted
            };
        }

        public async Task<List<Core.Employee>> GetAllActiveAsync()
        {
            return await _db.Employees
                .Where(x => !x.IsDeleted)
                .OrderBy(x => x.FullName)
                .Select(e => new Core.Employee
                {
                    Id = e.Id,
                    FullName = e.FullName,
                    Position = e.Position,
                    Department = e.Department,
                    IsDeleted = e.IsDeleted
                }).ToListAsync();
        }

        public async Task SoftDeleteAsync(int id)
        {
            await using var tx = await _db.Database.BeginTransactionAsync();
            var e = await _db.Employees.FirstOrDefaultAsync(x => x.Id == id);
            if (e != null)
            {
                e.IsDeleted = true;
                await _db.SaveChangesAsync();
            }
            await tx.CommitAsync();
        }
    }

    public class EfEquipmentRepository : IEquipmentRepository
    {
        private readonly Db.DBContext _db;

        public EfEquipmentRepository(Db.DBContext db) => _db = db;

        public async Task<Core.Equipment?> GetByIdAsync(int id)
        {
            var e = await _db.Equipment.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
            return e == null ? null : new Core.Equipment
            {
                Id = e.Id,
                InventoryNumber = e.InventoryNumber,
                Name = e.Name,
                Department = e.Department,
                IsDeleted = e.IsDeleted
            };
        }

        public async Task<List<Core.Equipment>> GetAllActiveAsync()
        {
            return await _db.Equipment
                .Where(x => !x.IsDeleted)
                .OrderBy(x => x.InventoryNumber)
                .Select(e => new Core.Equipment
                {
                    Id = e.Id,
                    InventoryNumber = e.InventoryNumber,
                    Name = e.Name,
                    Department = e.Department,
                    IsDeleted = e.IsDeleted
                }).ToListAsync();
        }

        public async Task SoftDeleteAsync(int id)
        {
            var e = await _db.Equipment.FirstOrDefaultAsync(x => x.Id == id);
            if (e != null)
            {
                e.IsDeleted = true;
                await _db.SaveChangesAsync();
            }
        }
    }
}
