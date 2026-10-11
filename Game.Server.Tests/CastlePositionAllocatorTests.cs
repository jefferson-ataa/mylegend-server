using Game.Server.Players.Creation;

namespace Game.Server.Tests;

public class CastlePositionAllocatorTests
{
    [Fact]
    public void TakesTheOriginWhenItIsFree()
    {
        Assert.Equal((26, 46), CastlePositionAllocator.FindFree((26, 46), new HashSet<(int, int)>()));
    }

    [Fact]
    public void MovesToTheClosestRingWhenTheOriginIsTaken()
    {
        var position = CastlePositionAllocator.FindFree((26, 46), new HashSet<(int, int)> { (26, 46) });

        Assert.NotNull(position);
        Assert.Equal(1, Math.Max(Math.Abs(position.Value.PosX - 26), Math.Abs(position.Value.PosY - 46)));
    }

    [Fact]
    public void NeverReturnsAnOccupiedOrNegativePosition()
    {
        var occupied = new HashSet<(int, int)>();

        for (var i = 0; i < 50; i++)
        {
            var position = CastlePositionAllocator.FindFree((0, 0), occupied);

            Assert.NotNull(position);
            Assert.True(position.Value.PosX >= 0 && position.Value.PosY >= 0);
            Assert.True(occupied.Add(position.Value));
        }
    }
}
