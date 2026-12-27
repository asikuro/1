using System.Linq;
using LabApi.Features.Wrappers;
using MapGeneration;
using UnityEngine;

namespace ScpExpansion.Core;

public static class SpawnPoints
{
    /// <summary>
    /// Punkt tuż obok drzwi zwykłego korytarza. Przy drzwiach zawsze jest podłoga,
    /// a pominięcie pokoi nazwanych omija m.in. bramy Tesli i przechowalnie.
    /// </summary>
    public static Vector3? Random(FacilityZone zone)
    {
        Door[] doors = Room.Get(zone)
            .Where(room => room.Name == default(RoomName))
            .SelectMany(room => room.Doors)
            .Where(door => door is not ElevatorDoor && !door.IsLocked)
            .Distinct()
            .ToArray();

        if (doors.Length == 0)
            return null;

        Door door = doors[UnityEngine.Random.Range(0, doors.Length)];
        return door.Position + (door.Transform.forward * 1.3f) + Vector3.up;
    }
}
