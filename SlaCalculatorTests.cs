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
    public class SlaCalculatorTests
    {
        [Theory]
        [InlineData(Priority.Critical, 4)]
        [InlineData(Priority.High, 8)]
        [InlineData(Priority.Normal, 24)]
        [InlineData(Priority.Low, 72)]
        public void CalculateSlaDeadline_ReturnsExpectedHoursOffset(Priority priority, int expectedHours)
        {
            // Arrange
            var calc = new SlaCalculator();
            var created = new DateTimeOffset(2026, 10, 20, 10, 0, 0, TimeSpan.Zero);

            // Act
            var deadline = calc.CalculateSlaDeadline(created, priority);

            // Assert
            deadline.Should().Be(created.AddHours(expectedHours));
        }

        [Fact]
        public void IsOverdue_AtExactDeadline_ReturnsFalse()
        {
            // Arrange (граничное значение ровно 4:00:00 для Critical)
            var calc = new SlaCalculator();
            var created = new DateTimeOffset(2026, 10, 20, 10, 0, 0, TimeSpan.Zero);
            var now = created.AddHours(4);

            // Act
            bool result = calc.IsOverdue(created, Priority.Critical, Status.InProgress, now);

            // Assert
            result.Should().BeFalse();
        }

        [Fact]
        public void IsOverdue_OneSecondAfterDeadline_ReturnsTrue()
        {
            // Arrange
            var calc = new SlaCalculator();
            var created = new DateTimeOffset(2026, 10, 20, 10, 0, 0, TimeSpan.Zero);
            var now = created.AddHours(4).AddSeconds(1);

            // Act
            bool result = calc.IsOverdue(created, Priority.Critical, Status.InProgress, now);

            // Assert
            result.Should().BeTrue();
        }

        [Fact]
        public void IsOverdue_WhenTicketResolvedOrClosed_ReturnsFalseEvenIfLate()
        {
            // Arrange
            var calc = new SlaCalculator();
            var created = new DateTimeOffset(2026, 10, 20, 10, 0, 0, TimeSpan.Zero);
            var now = created.AddDays(5);

            // Act
            bool resolvedOverdue = calc.IsOverdue(created, Priority.Critical, Status.Resolved, now);
            bool closedOverdue = calc.IsOverdue(created, Priority.Critical, Status.Closed, now);

            // Assert
            resolvedOverdue.Should().BeFalse();
            closedOverdue.Should().BeFalse();
        }

        [Fact]
        public void CalculateSlaDeadline_UnknownPriority_ThrowsArgumentOutOfRangeException()
        {
            // Arrange
            var calc = new SlaCalculator();
            var created = new DateTimeOffset(2026, 10, 20, 10, 0, 0, TimeSpan.Zero);

            // Act
            Action act = () => calc.CalculateSlaDeadline(created, (Priority)999);

            // Assert
            act.Should().Throw<ArgumentOutOfRangeException>()
               .WithMessage("*Неизвестный приоритет*");
        }
    }
}
