using Hotel.Api.Dtos;
using Hotel.DAL.Entities;

namespace Hotel.Api.Mappings;

public static class MappingExtensions
{
    public static RoomTypeDto ToDto(this RoomType type) =>
        new(type.Id, type.Name, type.Description);

    public static RoomDto ToDto(this Room room) =>
        new(room.Id, room.RoomTypeId, room.Number,
            room.Floor, room.PricePerNight, room.Capacity);

    public static void Apply(this RoomType type, SaveRoomTypeDto dto)
    {
        type.Name = dto.Name;
        type.Description = dto.Description;
    }

    public static void Apply(this Room room, SaveRoomDto dto)
    {
        room.RoomTypeId = dto.RoomTypeId;
        room.Number = dto.Number;
        room.Floor = dto.Floor;
        room.PricePerNight = dto.PricePerNight;
        room.Capacity = dto.Capacity;
    }
}