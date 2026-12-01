using MIQ.Parsing;
using Xunit;

namespace MIQ.Tests;

// An uncompressed file that can't fit one byte[] fails with a clear message
// (formerly the BCL's "file too long" text, or a 4 GB message that was wrong
// for 2–4 GB files). Simulated by lowering the MaxArrayBytes seam.
[Collection(nameof(StaticParserSeams))]
public class FileTooLargeTests
{
    const int FileBytes = 1000;

    static Exception? ParseWith(string extension, long maxArrayBytes)
    {
        var path = Path.Combine(Path.GetTempPath(), $"miq-large-{Guid.NewGuid():N}{extension}");
        File.WriteAllBytes(path, new byte[FileBytes]); // content is never parsed when too large
        var saved = MiqParser.MaxArrayBytes;
        MiqParser.MaxArrayBytes = maxArrayBytes;
        try { MiqParser.ParsePartial(path); return null; }
        catch (Exception e) { return e; }
        finally
        {
            MiqParser.MaxArrayBytes = saved;
            File.Delete(path);
        }
    }

    [Theory]
    [InlineData(".mif")]
    [InlineData(".mgh")]
    [InlineData(".nrrd")]
    [InlineData(".mha")]
    public void NonNifti_OverLimit_PointsToNifti(string extension)
    {
        var e = ParseWith(extension, maxArrayBytes: FileBytes - 1);
        var miq = Assert.IsType<MiqException>(e);
        Assert.Equal(MiqParser.FileTooLarge(MiqFileKind.Mif).Message, miq.Message);
        Assert.Contains("(.nii)", miq.Message);
    }

    [Fact]
    public void Nifti_OverLimit_SaysTooLarge()
    {
        // A junk header fails the volume-0 probe and falls back to the full path.
        var e = ParseWith(".nii", maxArrayBytes: FileBytes - 1);
        var miq = Assert.IsType<MiqException>(e);
        Assert.Equal(MiqParser.FileTooLarge(MiqFileKind.Nii).Message, miq.Message);
        Assert.DoesNotContain("(.nii)", miq.Message);
    }

    [Theory]
    [InlineData(".mif")]
    [InlineData(".nii")]
    public void AtLimit_IsNotRejectedForSize(string extension)
    {
        // Exactly MaxArrayBytes still loads; the junk content then fails to parse.
        var e = ParseWith(extension, maxArrayBytes: FileBytes);
        Assert.NotNull(e);
        Assert.DoesNotContain("2 GB", e!.Message);
    }
}
