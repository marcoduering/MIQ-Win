using MIQ.Parsing;
using Xunit;

namespace MIQ.Tests;

// Double-oblique affines, where two storage axes share a dominant world axis (#6).
// Port of MIQ's ObliqueOrientationTests (MIQ@e9ae8e1).
public class ObliqueOrientationTests
{
    /// Sform-style rows of the rotations' product (axis 0/1/2 = x/y/z, in degrees),
    /// columns scaled by an anisotropic voxel size.
    static float[][] Rows(params (int Axis, double Degrees)[] rotations)
    {
        double[][] m = [[1, 0, 0], [0, 1, 0], [0, 0, 1]];
        foreach (var (axis, degrees) in rotations)
        {
            var (s, c) = Math.SinCos(degrees * Math.PI / 180);
            var (i, j) = ((axis + 1) % 3, (axis + 2) % 3);
            // Right-multiplying by a rotation about `axis` mixes columns i and j.
            foreach (var row in m)
                (row[i], row[j]) = (c * row[i] + s * row[j], c * row[j] - s * row[i]);
        }
        double[] voxelSize = [0.5, 1, 8];
        return m.Select(row => row.Zip(voxelSize, (v, size) => (float)(v * size)).ToArray()).ToArray();
    }

    static string? Label(float[][] rows) => OrientationFrame.From(rows[0], rows[1], rows[2])?.Label;

    // Expected labels match nibabel's aff2axcodes.
    [Fact]
    public void DoubleObliqueRotations_Resolve()
    {
        Assert.Equal("RAS", Label(Rows((0, 40), (1, 40))));
        Assert.Equal("RSP", Label(Rows((2, 40), (0, 50))));
        Assert.Equal("RAS", Label(Rows((0, 30), (1, 30), (2, 30))));
    }
}
