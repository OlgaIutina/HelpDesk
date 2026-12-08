using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using HelpDesk.Core;
using Xunit;

namespace HelpDesk.Tests.Unit
{
    public class TicketServiceTests
    {
        [Fact]
        public async Task CreateTicketAsync_ValidData_CreatesNewTicketWithTimestamp()
        {
            // Arrange
            var repo = new FakeTicketRepository();
            var service = new TicketService(repo);
            var fixedNow = new DateTimeOffset(2026, 10, 20, 12, 0, 0, TimeSpan.Zero);
            var ticket = new Ticket
            {
                AuthorId = 1,
                EquipmentId = 1,
                Title = "Не работает монитор",
                Description = "Нет сигнала по HDMI",
                Priority = Priority.High
            };

            // Act
            int id = await service.CreateTicketAsync(ticket, fixedNow);

            // Assert
            id.Should().Be(1);
            repo.Items.Should().ContainSingle();
            repo.Items[0].Status.Should().Be(Status.New);
            repo.Items[0].CreatedAt.Should().Be(fixedNow);
        }

        [Fact]
        public async Task CreateTicketAsync_EmptyTitle_ThrowsDomainException()
        {
            // Arrange
            var service = new TicketService(new FakeTicketRepository());
            var ticket = new Ticket { Title = "   ", Priority = Priority.Normal };

            // Act
            Func<Task> act = () => service.CreateTicketAsync(ticket);

            // Assert
            await act.Should().ThrowAsync<DomainException>()
                     .WithMessage("*Title*не может быть пустым*");
        }

        [Fact]
        public async Task CreateTicketAsync_DescriptionOver2000Chars_ThrowsDomainException()
        {
            // Arrange
            var service = new TicketService(new FakeTicketRepository());
            var ticket = new Ticket
            {
                Title = "Тестовая заявка",
                Description = new string('A', 2001),
                Priority = Priority.Low
            };

            // Act
            Func<Task> act = () => service.CreateTicketAsync(ticket);

            // Assert
            await act.Should().ThrowAsync<DomainException>()
                     .WithMessage("*Description*2000*");
        }

        [Fact]
        public async Task ChangeStatusAsync_AllowedTransition_UpdatesStatusAndWritesHistory()
        {
            // Arrange
            var repo = new FakeTicketRepository();
            var fixedNow = new DateTimeOffset(2026, 10, 20, 14, 0, 0, TimeSpan.Zero);
            repo.Items.Add(new Ticket { Id = 10, Status = Status.New, Priority = Priority.Normal });
            var service = new TicketService(repo);

            // Act
            await service.ChangeStatusAsync(10, Status.InProgress, changedBy: 2, nowUtc: fixedNow);

            // Assert
            repo.Items[0].Status.Should().Be(Status.InProgress);
            repo.HistoryLog.Should().ContainSingle();
            repo.HistoryLog[0].FromStatus.Should().Be(Status.New);
            repo.HistoryLog[0].ToStatus.Should().Be(Status.InProgress);
            repo.HistoryLog[0].ChangedAt.Should().Be(fixedNow);
        }

        [Fact]
        public async Task ChangeStatusAsync_FromClosedToInProgress_ThrowsDomainException()
        {
            // Arrange
            var repo = new FakeTicketRepository();
            repo.Items.Add(new Ticket { Id = 5, Status = Status.Closed });
            var service = new TicketService(repo);

            // Act
            Func<Task> act = () => service.ChangeStatusAsync(5, Status.InProgress);

            // Assert
            await act.Should().ThrowAsync<DomainException>()
                     .WithMessage("*Недопустимый переход статуса*Closed -> InProgress*");
        }

        [Fact]
        public async Task AssignExecutorAsync_DeletedOrMissingEmployee_ThrowsNotFoundException()
        {
            // Arrange
            var ticketRepo = new FakeTicketRepository();
            ticketRepo.Items.Add(new Ticket { Id = 1, Status = Status.New });
            var empRepo = new FakeEmployeeRepository();
            empRepo.Items.Add(new Employee { Id = 99, FullName = "Уволенный", IsDeleted = true });
            var service = new TicketService(ticketRepo, empRepo);

            // Act
            Func<Task> act = () => service.AssignExecutorAsync(1, 99);

            // Assert
            await act.Should().ThrowAsync<NotFoundException>()
                     .WithMessage("*Активный сотрудник с ID=99 не найден*");
        }

        [Fact]
        public async Task SoftDeleteEmployeeAsync_WithOpenTickets_ThrowsDomainException()
        {
            // Arrange
            var ticketRepo = new FakeTicketRepository();
            ticketRepo.Items.Add(new Ticket { Id = 1, AssigneeId = 3, Status = Status.InProgress });
            var empRepo = new FakeEmployeeRepository();
            empRepo.Items.Add(new Employee { Id = 3, FullName = "Инженер", IsDeleted = false });
            var service = new TicketService(ticketRepo, empRepo);

            // Act
            Func<Task> act = () => service.SoftDeleteEmployeeAsync(3);

            // Assert
            await act.Should().ThrowAsync<DomainException>()
                     .WithMessage("*незакрытые заявки*");
        }

        [Fact]
        public async Task SoftDeleteEmployeeAsync_NoOpenTickets_SetsIsDeletedTrue()
        {
            // Arrange
            var ticketRepo = new FakeTicketRepository();
            ticketRepo.Items.Add(new Ticket { Id = 1, AssigneeId = 3, Status = Status.Closed });
            var empRepo = new FakeEmployeeRepository();
            empRepo.Items.Add(new Employee { Id = 3, FullName = "Инженер", IsDeleted = false });
            var service = new TicketService(ticketRepo, empRepo);

            // Act
            await service.SoftDeleteEmployeeAsync(3);

            // Assert
            empRepo.Items[0].IsDeleted.Should().BeTrue();
        }

        [Fact]
        public async Task GetStatisticsAsync_CalculatesCountsOverdueAndAverageResolutionHours()
        {
            // Arrange
            var created = new DateTimeOffset(2026, 10, 20, 8, 0, 0, TimeSpan.Zero);
            var resolvedAt = created.AddHours(6);
            var now = created.AddHours(10); // Critical (4ч) будет просрочена

            var repo = new FakeTicketRepository();
            repo.Items.Add(new Ticket
            {
                Id = 1,
                Priority = Priority.Critical,
                Status = Status.InProgress,
                CreatedAt = created
            });
            repo.Items.Add(new Ticket
            {
                Id = 2,
                Priority = Priority.Normal,
                Status = Status.Resolved,
                CreatedAt = created,
                StatusHistory = new List<StatusHistory>
            {
                new() { TicketId = 2, FromStatus = Status.InProgress, ToStatus = Status.Resolved, ChangedAt = resolvedAt }
            }
            });

            var service = new TicketService(repo);

            // Act
            var stats = await service.GetStatisticsAsync(now);

            // Assert
            stats.CountByStatus[Status.InProgress].Should().Be(1);
            stats.CountByStatus[Status.Resolved].Should().Be(1);
            stats.OverdueCount.Should().Be(1);
            stats.AverageResolutionHours.Should().Be(6.0);
        }
    }
}
