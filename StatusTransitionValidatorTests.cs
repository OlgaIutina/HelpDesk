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
    public class StatusTransitionValidatorTests
    {
        public static IEnumerable<object[]> ForbiddenTransitions =>
            new List<object[]>
            {
            new object[] { Status.New, Status.Resolved },
            new object[] { Status.New, Status.Closed },
            new object[] { Status.InProgress, Status.New },
            new object[] { Status.InProgress, Status.Closed },
            new object[] { Status.Resolved, Status.InProgress },
            new object[] { Status.Closed, Status.New },
            new object[] { Status.Closed, Status.InProgress },
            new object[] { Status.Cancelled, Status.New },
            new object[] { Status.Cancelled, Status.InProgress }
            };

        [Theory]
        [InlineData(Status.New, Status.InProgress)]
        [InlineData(Status.New, Status.Cancelled)]
        [InlineData(Status.InProgress, Status.Resolved)]
        [InlineData(Status.InProgress, Status.Cancelled)]
        [InlineData(Status.Resolved, Status.Closed)]
        public void IsTransitionAllowed_ValidTransitions_ReturnsTrue(Status from, Status to)
        {
            // Arrange
            var validator = new StatusTransitionValidator();

            // Act
            bool allowed = validator.IsTransitionAllowed(from, to);

            // Assert
            allowed.Should().BeTrue();
        }

        [Theory]
        [MemberData(nameof(ForbiddenTransitions))]
        public void IsTransitionAllowed_InvalidTransitions_ReturnsFalse(Status from, Status to)
        {
            // Arrange
            var validator = new StatusTransitionValidator();

            // Act
            bool allowed = validator.IsTransitionAllowed(from, to);

            // Assert
            allowed.Should().BeFalse();
        }
    }
}
