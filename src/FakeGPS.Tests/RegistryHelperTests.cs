namespace FakeGPS.Tests
{
    using System;
    using Xunit;
    using FakeGPS.Common;

    public class RegistryHelperTests
    {
        [Fact]
        public void SetLatLongRejectsNull()
        {
            Assert.Throws<ArgumentNullException>(() => RegistryHelper.SetLatLong(null!));
        }

        [Theory]
        [InlineData(91.0, 0.0)]
        [InlineData(-91.0, 0.0)]
        [InlineData(0.0, 181.0)]
        [InlineData(0.0, -181.0)]
        [InlineData(double.NaN, 0.0)]
        public void SetLatLongRejectsOutOfRangeCoordinates(double lat, double lon)
        {
            var coord = new LatLong { Latitude = lat, Longitude = lon };
            Assert.Throws<ArgumentOutOfRangeException>(() => RegistryHelper.SetLatLong(coord));
        }

        [Fact]
        public void FindFakeGpsInstanceIdsDoesNotThrow()
        {
            var ids = RegistryHelper.FindFakeGpsInstanceIds();
            Assert.NotNull(ids);
        }
    }
}
