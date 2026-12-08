using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HelpDesk.Core
{
    public class TicketService
    {
        private readonly ITicketRepository _ticketRepo;
        private readonly IEmployeeRepository _employeeRepo;
        private readonly IEquipmentRepository _equipmentRepo;
        private readonly SlaCalculator _slaCalculator;
        private readonly StatusTransitionValidator _transitionValidator;

        public TicketService(
            ITicketRepository ticketRepo,
            IEmployeeRepository? employeeRepo = null,
            IEquipmentRepository? equipmentRepo = null,
            SlaCalculator? slaCalculator = null,
            StatusTransitionValidator? transitionValidator = null)
        {
            _ticketRepo = ticketRepo;
            _employeeRepo = employeeRepo!;
            _equipmentRepo = equipmentRepo!;
            _slaCalculator = slaCalculator ?? new SlaCalculator();
            _transitionValidator = transitionValidator ?? new StatusTransitionValidator();
        }

        public async Task<int> CreateTicketAsync(Ticket ticket, DateTimeOffset? nowUtc = null)
        {
            if (string.IsNullOrWhiteSpace(ticket.Title))
                throw new DomainException("Title: заголовок заявки не может быть пустым.");

            if (ticket.Title.Length > 200)
                throw new DomainException("Title: длина заголовка не должна превышать 200 символов.");

            if (ticket.Description != null && ticket.Description.Length > 2000)
                throw new DomainException("Description: длина описания не должна превышать 2000 символов.");

            if (!Enum.IsDefined(typeof(Priority), ticket.Priority))
                throw new DomainException("Priority: указан неизвестный приоритет.");

            ticket.Status = Status.New;
            ticket.CreatedAt = nowUtc ?? DateTimeOffset.UtcNow;

            return await _ticketRepo.CreateAsync(ticket);
        }

        public async Task AssignExecutorAsync(int ticketId, int employeeId)
        {
            var ticket = await _ticketRepo.GetByIdAsync(ticketId)
                ?? throw new NotFoundException($"Заявка с ID={ticketId} не найдена.");

            var employee = await _employeeRepo.GetByIdAsync(employeeId);
            if (employee == null || employee.IsDeleted)
                throw new NotFoundException($"Активный сотрудник с ID={employeeId} не найден.");

            if (ticket.Status is Status.Closed or Status.Cancelled)
                throw new DomainException("Нельзя назначить исполнителя на закрытую или отменённую заявку.");

            ticket.AssigneeId = employeeId;
            await _ticketRepo.UpdateAsync(ticket);
        }

        public async Task ChangeStatusAsync(int ticketId, Status newStatus, int changedBy = 1, DateTimeOffset? nowUtc = null)
        {
            var ticket = await _ticketRepo.GetByIdAsync(ticketId)
                ?? throw new NotFoundException($"Заявка с ID={ticketId} не найдена.");

            if (!_transitionValidator.IsTransitionAllowed(ticket.Status, newStatus))
                throw new DomainException($"Недопустимый переход статуса: {ticket.Status} -> {newStatus}.");

            var timestamp = nowUtc ?? DateTimeOffset.UtcNow;
            var historyEntry = new StatusHistory
            {
                TicketId = ticket.Id,
                FromStatus = ticket.Status,
                ToStatus = newStatus,
                ChangedAt = timestamp,
                ChangedBy = changedBy
            };

            ticket.Status = newStatus;
            ticket.StatusHistory.Add(historyEntry);

            await _ticketRepo.ChangeStatusWithHistoryAsync(ticket, historyEntry);
        }

        public async Task<List<Ticket>> GetOverdueTicketsAsync(DateTimeOffset? nowUtc = null)
        {
            var current = nowUtc ?? DateTimeOffset.UtcNow;
            var all = await _ticketRepo.GetAllAsync();

            return all
                .Where(t => _slaCalculator.IsOverdue(t.CreatedAt, t.Priority, t.Status, current))
                .ToList();
        }

        public async Task<TicketStatistics> GetStatisticsAsync(DateTimeOffset? nowUtc = null)
        {
            var current = nowUtc ?? DateTimeOffset.UtcNow;
            var all = await _ticketRepo.GetAllAsync();

            var stats = new TicketStatistics();
            foreach (Status st in Enum.GetValues(typeof(Status)))
            {
                stats.CountByStatus[st] = 0;
            }

            var resolutionHours = new List<double>();

            foreach (var ticket in all)
            {
                stats.CountByStatus[ticket.Status]++;

                if (_slaCalculator.IsOverdue(ticket.CreatedAt, ticket.Priority, ticket.Status, current))
                    stats.OverdueCount++;

                var resolvedEntry = ticket.StatusHistory
                    .FirstOrDefault(h => h.ToStatus == Status.Resolved);

                if (resolvedEntry != null)
                {
                    resolutionHours.Add((resolvedEntry.ChangedAt - ticket.CreatedAt).TotalHours);
                }
            }

            stats.AverageResolutionHours = resolutionHours.Count > 0
                ? Math.Round(resolutionHours.Average(), 2)
                : 0;

            return stats;
        }

        public async Task SoftDeleteEmployeeAsync(int employeeId)
        {
            var employee = await _employeeRepo.GetByIdAsync(employeeId)
                ?? throw new NotFoundException($"Сотрудник с ID={employeeId} не найден.");

            if (employee.IsDeleted)
                return;

            bool hasOpenTickets = await _ticketRepo.HasOpenTicketsForEmployeeAsync(employeeId);
            if (hasOpenTickets)
                throw new DomainException("Невозможно удалить сотрудника: на него назначены незакрытые заявки.");

            await _employeeRepo.SoftDeleteAsync(employeeId);
        }
    }
}
