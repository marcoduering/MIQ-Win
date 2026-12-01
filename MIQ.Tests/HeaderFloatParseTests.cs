using System.Text;
using MIQ.Parsing;
using Xunit;

namespace MIQ.Tests;

// Header float lists (NRRD spacings/space directions, MetaImage, MIF) go through
// MiqCompat.TryParseFloat. .NET Framework's float.TryParse matches "NaN" and
// "Infinity" case-sensitively, so a lower-case "nan" (teem, pynrrd, MRtrix)
// rejected the whole NRRD `spacings` list in the shipped net462 plugin only.
// These tests run on net8, where float.TryParse would pass anyway, so they pin
// the helper's own token handling rather than the BCL's.
public class HeaderFloatParseTests
{
    [Theory]
    [InlineData("nan")]
    [InlineData("NaN")]
    [InlineData("NAN")]
    [InlineData(" nan ")]
    [InlineData("-nan")]
    public void Nan_AnyCase(string token)
    {
        Assert.True(MiqCompat.TryParseFloat(token, out var v));
        Assert.True(float.IsNaN(v));
    }

    [Theory]
    [InlineData("infinity", float.PositiveInfinity)]
    [InlineData("Infinity", float.PositiveInfinity)]
    [InlineData("+INFINITY", float.PositiveInfinity)]
    [InlineData("-infinity", float.NegativeInfinity)]
    public void Infinity_AnyCase(string token, float expected)
    {
        Assert.True(MiqCompat.TryParseFloat(token, out var v));
        Assert.Equal(expected, v);
    }

    [Theory]
    [InlineData("0.9375", 0.9375f)]
    [InlineData("-2.5", -2.5f)]
    [InlineData("1e-3", 1e-3f)]
    public void Numbers_Invariant(string token, float expected)
    {
        Assert.True(MiqCompat.TryParseFloat(token, out var v));
        Assert.Equal(expected, v);
    }

    [Theory]
    [InlineData("")]
    [InlineData("none")]
    [InlineData("nanx")]
    [InlineData("1,5")] // invariant culture: comma is not a decimal separator
    public void Junk_Rejected(string token) =>
        Assert.False(MiqCompat.TryParseFloat(token, out _));

    [Fact]
    public void NrrdSpacings_LowerCaseNanOnListAxis_KeepsSpatialSpacings()
    {
        // 4-D NRRD without space directions: teem/pynrrd write "nan" for the list axis.
        var header = string.Join("\n",
            "NRRD0004", "type: uint8", "dimension: 4", "sizes: 4 3 2 2",
            "spacings: 0.9375 0.9375 2.5 nan",
            "kinds: domain domain domain list", "endian: little", "encoding: raw") + "\n\n";
        byte[] file = [.. Encoding.ASCII.GetBytes(header), .. new byte[4 * 3 * 2 * 2]];

        var h = NrrdParser.Parse(file).Header;

        Assert.Equal(0.9375f, h.Pixdim[1]);
        Assert.Equal(0.9375f, h.Pixdim[2]);
        Assert.Equal(2.5f, h.Pixdim[3]);
    }
}
