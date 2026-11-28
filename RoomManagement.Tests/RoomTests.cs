using RoomManager.RoomService.Domain.Entities;

namespace RoomManagement.Tests
{
    public class RoomTests
    {
        [Fact]
        public void Constructor_NullName_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(
                () => new Room(name: null!, capacity: 10, type: "Conference"));
        }

        [Fact]
        public void Constructor_ZeroCapacity_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(
                () => new Room(name: "Room A", capacity: 0, type: "Conference"));
        }

        [Fact]
        public void CanAccommodate_ActiveRoomWithSufficientCapacity_ReturnsTrue()
        {
            var room = new Room(name: "Room A", capacity: 20, type: "Conference");

            var result = room.CanAccommodate(10);

            Assert.True(result);
        }

        [Fact]
        public void CanAccommodate_DeactivatedRoom_ReturnsFalse()
        {
            var room = new Room(name: "Room A", capacity: 20, type: "Conference");
            room.Deactivate();

            var result = room.CanAccommodate(10);

            Assert.False(result);
        }

        [Fact]
        public void UpdateDetails_WhenCalled_SetsUpdatedAt()
        {
            var room = new Room(name: "Room A", capacity: 20, type: "Conference");

            room.UpdateDetails(name: "Room B", capacity: 30, type: "Classroom", location: null, description: null);

            Assert.NotNull(room.UpdatedAt);
        }
    }
}
