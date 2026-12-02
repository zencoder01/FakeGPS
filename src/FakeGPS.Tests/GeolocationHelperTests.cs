namespace FakeGPS.Tests
{
    using System;
    using Xunit;
    using FakeGPS.Common;

    public static class GeolocationHelperTests
    {
        [Theory]
        [InlineData("53.858772,-1.431020", true)]
        [InlineData("90.00,180.00", true)]
        [InlineData("-90,-180", true)]
        [InlineData("0,0", true)]
        [InlineData("51.51786, -0.102216", true)]
        [InlineData("90.0001,0", false)]
        [InlineData("-90.1,0", false)]
        [InlineData("0,180.1", false)]
        [InlineData("0,-180.1", false)]
        [InlineData("200,200", false)]
        [InlineData("-200, -200", false)]
        [InlineData("-90 ,-180", false)]
        [InlineData("-90,,-180", false)]
        [InlineData("", false)]
        [InlineData(",", false)]
        [InlineData(null, false)]
        public static void IsValidTest(string? latLong, bool expected)
        {
            Assert.Equal(expected, GeolocationHelper.IsValid(latLong));
        }

        [Theory]
        [InlineData("53.858772,-1.431020", 53.858772, -1.431020)]
        [InlineData("90.00,180.00", 90.00, 180.00)]
        [InlineData("-15.3875, 28.3228", -15.3875, 28.3228)]
        public static void ToLatLongTest(string latLong, double expectedLat, double expectedLong)
        {
            var obj = GeolocationHelper.ToLatLong(latLong);
            Assert.Equal(expectedLat, obj.Latitude);
            Assert.Equal(expectedLong, obj.Longitude);
        }

        [Fact]
        public static void ToLatLongThrowsArgumentExceptionOnInvalidInput()
        {
            Assert.Throws<ArgumentException>(() => GeolocationHelper.ToLatLong("999,999"));
        }
    }
}
