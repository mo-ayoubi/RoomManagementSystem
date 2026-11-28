using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using RoomManager.BookingService.Entities;
using RoomManager.BookingService.Repositories;
using RoomManager.BookingService.Services;
using RoomManager.Shared.DTOs.BookingDto;
using RoomManager.Shared.DTOs.RoomDto;
using RoomManager.Shared.DTOs.UserDto;

namespace RoomManagement.Tests
{
    public class BookingBusinessServiceTests
    {
        private static readonly Guid RoomId = Guid.NewGuid();
        private static readonly Guid StudentId = Guid.NewGuid();
        private static readonly DateTime Start = DateTime.UtcNow.AddDays(1);

        private readonly Mock<IBookingRepository> _repository = new();
        private readonly Mock<IRoomServiceClient> _rooms = new();
        private readonly Mock<IUserServiceClient> _users = new();
        private readonly BookingBusinessService _service;

        public BookingBusinessServiceTests()
        {
            _rooms.Setup(r => r.RoomExistsAsync(It.IsAny<Guid>())).ReturnsAsync(true);
            _rooms.Setup(r => r.GetRoomAsync(It.IsAny<Guid>()))
                .ReturnsAsync((Guid id) => new RoomDto { Id = id, Name = $"Room {id}", Location = "Building A", Capacity = 30 });
            _users.Setup(u => u.StudentExistsAsync(It.IsAny<Guid>())).ReturnsAsync(true);
            _users.Setup(u => u.ProfessorExistsAsync(It.IsAny<Guid>())).ReturnsAsync(true);
            _users.Setup(u => u.GetStudentAsync(It.IsAny<Guid>()))
                .ReturnsAsync((Guid id) => new StudentDto { Id = id, FullName = $"Student {id}", MatriNumber = "12345" });
            _repository.Setup(r => r.IsRoomAvailableAsync(It.IsAny<Guid>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<Guid?>()))
                .ReturnsAsync(true);
            _repository.Setup(r => r.HasUserConflictAsync(It.IsAny<Guid?>(), It.IsAny<Guid?>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<Guid?>()))
                .ReturnsAsync(false);

            _service = new BookingBusinessService(_repository.Object, _rooms.Object, _users.Object, NullLogger<BookingBusinessService>.Instance);
        }

        private static CreateBookingRequest ValidRequest() => new()
        {
            RoomId = RoomId,
            StudentId = StudentId,
            StartTime = Start,
            EndTime = Start.AddHours(2),
            Purpose = "Study group"
        };

        private Booking ExistingBooking()
        {
            var booking = new Booking
            {
                Id = Guid.NewGuid(),
                RoomId = RoomId,
                StudentId = StudentId,
                StartTime = Start,
                EndTime = Start.AddHours(2),
                RoomName = "Old room",
                StudentName = "Old student"
            };
            _repository.Setup(r => r.GetByIdAsync(booking.Id)).ReturnsAsync(booking);
            return booking;
        }

        private static UpdateBookingRequest UpdateFrom(Booking booking) => new()
        {
            RoomId = booking.RoomId,
            StudentId = booking.StudentId,
            ProfessorId = booking.ProfessorId,
            StartTime = booking.StartTime,
            EndTime = booking.EndTime
        };

        [Fact]
        public async Task CreateBooking_EndBeforeStart_ReturnsError()
        {
            var request = ValidRequest();
            request.EndTime = request.StartTime.AddHours(-1);

            var result = await _service.CreateBookingAsync(request);

            Assert.False(result.Success);
            Assert.Equal("End time must be after start time", result.Message);
        }

        [Fact]
        public async Task CreateBooking_InThePast_ReturnsError()
        {
            var request = ValidRequest();
            request.StartTime = DateTime.UtcNow.AddHours(-2);
            request.EndTime = DateTime.UtcNow.AddHours(-1);

            var result = await _service.CreateBookingAsync(request);

            Assert.Equal("Cannot create bookings in the past", result.Message);
        }

        [Fact]
        public async Task CreateBooking_WithoutStudentOrProfessor_ReturnsError()
        {
            var request = ValidRequest();
            request.StudentId = null;

            var result = await _service.CreateBookingAsync(request);

            Assert.Equal("Either StudentId or ProfessorId must be provided", result.Message);
        }

        [Fact]
        public async Task CreateBooking_WithStudentAndProfessor_ReturnsError()
        {
            var request = ValidRequest();
            request.ProfessorId = Guid.NewGuid();

            var result = await _service.CreateBookingAsync(request);

            Assert.Equal("Cannot specify both StudentId and ProfessorId", result.Message);
        }

        [Fact]
        public async Task CreateBooking_UnknownRoom_ReturnsError()
        {
            _rooms.Setup(r => r.RoomExistsAsync(RoomId)).ReturnsAsync(false);

            var result = await _service.CreateBookingAsync(ValidRequest());

            Assert.Equal("Room not found", result.Message);
        }

        [Fact]
        public async Task CreateBooking_UnknownStudent_ReturnsError()
        {
            _users.Setup(u => u.StudentExistsAsync(StudentId)).ReturnsAsync(false);

            var result = await _service.CreateBookingAsync(ValidRequest());

            Assert.Equal("Student not found", result.Message);
        }

        [Fact]
        public async Task CreateBooking_RoomAlreadyBooked_IsNotSaved()
        {
            _repository.Setup(r => r.IsRoomAvailableAsync(RoomId, It.IsAny<DateTime>(), It.IsAny<DateTime>(), null))
                .ReturnsAsync(false);

            var result = await _service.CreateBookingAsync(ValidRequest());

            Assert.Equal("Room is not available for the specified time slot", result.Message);
            _repository.Verify(r => r.AddAsync(It.IsAny<Booking>()), Times.Never);
        }

        [Fact]
        public async Task CreateBooking_UserAlreadyBooked_IsNotSaved()
        {
            _repository.Setup(r => r.HasUserConflictAsync(StudentId, null, It.IsAny<DateTime>(), It.IsAny<DateTime>(), null))
                .ReturnsAsync(true);

            var result = await _service.CreateBookingAsync(ValidRequest());

            Assert.Equal("User already has a booking during this time slot", result.Message);
            _repository.Verify(r => r.AddAsync(It.IsAny<Booking>()), Times.Never);
        }

        [Fact]
        public async Task CreateBooking_Valid_SavesBookingWithRoomAndStudentData()
        {
            Booking? saved = null;
            _repository.Setup(r => r.AddAsync(It.IsAny<Booking>())).Callback<Booking>(b => saved = b);

            var result = await _service.CreateBookingAsync(ValidRequest());

            Assert.True(result.Success);
            Assert.NotNull(saved);
            Assert.Equal($"Room {RoomId}", saved!.RoomName);
            Assert.Equal("Building A", saved.RoomLocation);
            Assert.Equal($"Student {StudentId}", saved.StudentName);
            Assert.Equal("12345", saved.StudentMatriNumber);
        }

        [Fact]
        public async Task CreateBooking_RepositoryFails_ReturnsGenericError()
        {
            _repository.Setup(r => r.AddAsync(It.IsAny<Booking>())).ThrowsAsync(new InvalidOperationException("db down"));

            var result = await _service.CreateBookingAsync(ValidRequest());

            Assert.False(result.Success);
            Assert.Equal("Failed to create booking", result.Message);
        }

        [Fact]
        public async Task UpdateBooking_ExcludesItselfFromAvailabilityCheck()
        {
            var booking = ExistingBooking();

            var result = await _service.UpdateBookingAsync(booking.Id, UpdateFrom(booking));

            Assert.True(result.Success);
            _repository.Verify(r => r.IsRoomAvailableAsync(RoomId, booking.StartTime, booking.EndTime, booking.Id), Times.Once);
        }

        [Fact]
        public async Task UpdateBooking_NewRoom_RefreshesRoomData()
        {
            var booking = ExistingBooking();
            var newRoomId = Guid.NewGuid();
            var request = UpdateFrom(booking);
            request.RoomId = newRoomId;

            await _service.UpdateBookingAsync(booking.Id, request);

            Assert.Equal($"Room {newRoomId}", booking.RoomName);
            _repository.Verify(r => r.UpdateAsync(booking), Times.Once);
        }

        [Fact]
        public async Task UpdateBooking_NewStudent_RefreshesStudentData()
        {
            var booking = ExistingBooking();
            var newStudentId = Guid.NewGuid();
            var request = UpdateFrom(booking);
            request.StudentId = newStudentId;

            await _service.UpdateBookingAsync(booking.Id, request);

            Assert.Equal($"Student {newStudentId}", booking.StudentName);
        }

        [Fact]
        public async Task UpdateBooking_SameRoomAndStudent_KeepsStoredNames()
        {
            var booking = ExistingBooking();

            await _service.UpdateBookingAsync(booking.Id, UpdateFrom(booking));

            Assert.Equal("Old room", booking.RoomName);
            Assert.Equal("Old student", booking.StudentName);
            _rooms.Verify(r => r.GetRoomAsync(It.IsAny<Guid>()), Times.Never);
        }

        [Fact]
        public async Task UpdateBooking_UnknownId_ReturnsNotFound()
        {
            var result = await _service.UpdateBookingAsync(Guid.NewGuid(), UpdateFrom(new Booking { RoomId = RoomId, StudentId = StudentId, StartTime = Start, EndTime = Start.AddHours(1) }));

            Assert.Equal("Booking not found", result.Message);
        }

        [Fact]
        public async Task DeleteBooking_UnknownId_ReturnsNotFound()
        {
            var result = await _service.DeleteBookingAsync(Guid.NewGuid());

            Assert.Equal("Booking not found", result.Message);
            _repository.Verify(r => r.DeleteAsync(It.IsAny<Guid>()), Times.Never);
        }

        [Fact]
        public async Task GetBookingsByDateRange_StartAfterEnd_ReturnsError()
        {
            var result = await _service.GetBookingsByDateRangeAsync(Start, Start.AddDays(-1));

            Assert.Equal("Start date must be before end date", result.Message);
        }

        [Fact]
        public async Task GetBookingsByUser_WithoutIds_ReturnsError()
        {
            var result = await _service.GetBookingsByUserAsync(null, null);

            Assert.False(result.Success);
        }
    }
}
