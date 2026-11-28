using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using RoomManager.RoomService.Application.Commands;
using RoomManager.RoomService.Application.Ports;
using RoomManager.RoomService.Domain.Entities;
using RoomManager.RoomService.Domain.Exceptions;
using RoomApplicationService = RoomManager.RoomService.Application.Services.RoomService;

namespace RoomManagement.Tests
{
    public class RoomServiceTests
    {
        private readonly Mock<IRoomRepository> _repository = new();
        private readonly RoomApplicationService _service;

        public RoomServiceTests()
        {
            _repository.Setup(r => r.IsNameUniqueAsync(It.IsAny<string>(), It.IsAny<Guid?>())).ReturnsAsync(true);
            _repository.Setup(r => r.AddAsync(It.IsAny<Room>())).ReturnsAsync((Room room) => room);
            _repository.Setup(r => r.UpdateAsync(It.IsAny<Room>())).ReturnsAsync((Room room) => room);

            _service = new RoomApplicationService(_repository.Object, NullLogger<RoomApplicationService>.Instance);
        }

        private Room ExistingRoom(bool active = true)
        {
            var room = new Room("H.1.1", 40, "Classroom", "Building H");
            if (!active)
            {
                room.Deactivate();
            }
            _repository.Setup(r => r.GetByIdAsync(room.Id)).ReturnsAsync(room);
            return room;
        }

        [Fact]
        public async Task CreateRoom_Valid_ReturnsSavedRoom()
        {
            var result = await _service.CreateRoomAsync(new CreateRoomCommand("Lab 3", 20, "Lab", "Building I"));

            Assert.Equal("Lab 3", result.Name);
            Assert.Equal(20, result.Capacity);
            _repository.Verify(r => r.AddAsync(It.IsAny<Room>()), Times.Once);
        }

        [Fact]
        public async Task CreateRoom_DuplicateName_Throws()
        {
            _repository.Setup(r => r.IsNameUniqueAsync("Lab 3", null)).ReturnsAsync(false);

            await Assert.ThrowsAsync<RoomNameAlreadyExistsException>(
                () => _service.CreateRoomAsync(new CreateRoomCommand("Lab 3", 20, "Lab")));
            _repository.Verify(r => r.AddAsync(It.IsAny<Room>()), Times.Never);
        }

        [Theory]
        [InlineData("", 20, "Lab")]
        [InlineData("Lab 3", 0, "Lab")]
        [InlineData("Lab 3", 20, "Kitchen")]
        public async Task CreateRoom_InvalidData_Throws(string name, int capacity, string type)
        {
            await Assert.ThrowsAsync<InvalidRoomDataException>(
                () => _service.CreateRoomAsync(new CreateRoomCommand(name, capacity, type)));
            _repository.Verify(r => r.AddAsync(It.IsAny<Room>()), Times.Never);
        }

        [Fact]
        public async Task GetRoomById_DeactivatedRoom_ThrowsNotFound()
        {
            var room = ExistingRoom(active: false);

            await Assert.ThrowsAsync<RoomNotFoundException>(() => _service.GetRoomByIdAsync(room.Id));
        }

        [Fact]
        public async Task GetRoomsByType_InvalidType_Throws()
        {
            await Assert.ThrowsAsync<InvalidRoomDataException>(() => _service.GetRoomsByTypeAsync("Kitchen"));
        }

        [Fact]
        public async Task GetRoomsByCapacity_NonPositive_Throws()
        {
            await Assert.ThrowsAsync<InvalidRoomDataException>(() => _service.GetRoomsByCapacityAsync(0));
        }

        [Fact]
        public async Task UpdateRoom_ChecksNameUniquenessExcludingItself()
        {
            var room = ExistingRoom();

            var result = await _service.UpdateRoomAsync(room.Id, new UpdateRoomCommand("H.1.1", 50, "Classroom"));

            Assert.Equal(50, result.Capacity);
            _repository.Verify(r => r.IsNameUniqueAsync("H.1.1", room.Id), Times.Once);
        }

        [Fact]
        public async Task UpdateRoom_UnknownId_ThrowsNotFound()
        {
            await Assert.ThrowsAsync<RoomNotFoundException>(
                () => _service.UpdateRoomAsync(Guid.NewGuid(), new UpdateRoomCommand("H.1.1", 50, "Classroom")));
        }

        [Fact]
        public async Task DeleteRoom_UnknownId_ThrowsNotFound()
        {
            await Assert.ThrowsAsync<RoomNotFoundException>(() => _service.DeleteRoomAsync(Guid.NewGuid()));
            _repository.Verify(r => r.DeleteAsync(It.IsAny<Guid>()), Times.Never);
        }
    }
}
