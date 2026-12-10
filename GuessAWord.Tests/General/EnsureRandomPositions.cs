using GuessAWord.Data;
using System;
using System.Collections.Generic;
using System.Text;

namespace GuessAWord.Tests.General
{
    public class EnsureRandomPositions
    {
        [Theory]
        [InlineData(1, 2)]
        [InlineData(2, 2)]
        [InlineData(0, 0)]
        public void GetRandomPositions_ThrowsWhenSourceLengthIsNotGreaterThanMaxPositions(int sourceLength, int maxPositions)
        {
            Assert.Throws<ArgumentException>(() => Ensurer.GetRandomPositions(sourceLength, maxPositions));
        }

        [Fact]
        public void GetRandomPositions_ReturnsUniquePositionsWithinSourceLength()
        {
            int sourceLength = 10;
            int maxPositions = 5;

            int[] positions = Ensurer.GetRandomPositions(sourceLength, maxPositions);

            Assert.Equal(maxPositions, positions.Length);
            // make sure all positions are unique
            Assert.Equal(maxPositions, positions.Distinct().Count());
        }

        [Fact]
        public void GetRandomPositions_ReturnsEmptyArrayWhenMaxPositionsIsZero()
        {
            int[] positions = Ensurer.GetRandomPositions(1, 0);

            Assert.Empty(positions);
        }
    }
}
