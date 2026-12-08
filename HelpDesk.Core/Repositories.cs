using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HelpDesk.Core
{
    public interface ITicketRepository
    {
        Task<Ticket?> GetByIdAsync(int id);
        Task<List<Ticket>> GetAllAsync();
        Task<int> CreateAsync(Ticket ticket);
        Task UpdateAsync(Ticket ticket);
        Task ChangeStatusWithHistoryAsync(Ticket ticket, StatusHistory historyEntry);
        Task<bool> HasOpenTicketsForEmployeeAsync(int employeeId);
    }

    public interface IEmployeeRepository
    {
        Task<Employee?> GetByIdAsync(int id);
        Task<List<Employee>> GetAllActiveAsync();
        Task SoftDeleteAsync(int id);
    }

    public interface IEquipmentRepository
    {
        Task<Equipment?> GetByIdAsync(int id);
        Task<List<Equipment>> GetAllActiveAsync();
        Task SoftDeleteAsync(int id);
    }
}
