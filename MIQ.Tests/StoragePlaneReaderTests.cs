using MIQ.Parsing;
using MIQ.Rendering;
using Xunit;

namespace MIQ.Tests;

// ForEachStoragePlane replaced the x-fastest Voxel() loops of the whole-volume
// window and the volume-0 label collection (sparse masks used to take 0.15–7 s
// to first frame). Callers only aggregate, so it must hand out exactly Voxel's
// values — bit for bit, same scaling, 0f past a partial payload — in storage
// order for a dense layout, and in x-fastest order for any other layout.
public class StoragePlaneReaderTests
{
    const int W = 5, Hgt = 4, D = 3, T = 2;

    MiqVolume Make(MiqDatatype dt, bool littleEndian = true, float slope = 0f, float inter = 0f,
        int[]? strides = null, int payloadElements = W * Hgt * D * T, int seed = 1)
    {
        var bpv = dt.BytesPerVoxel();
        var storage = new byte[payloadElements * bpv];
        new Random(seed).NextBytes(storage);
        var header = new MiqHeader
        {
            LittleEndian = littleEndian, Dimensions = [W, Hgt, D, T], Pixdim = [1f, 1f, 1f, 1f, 1f],
            Datatype = dt, VoxOffset = 0, SclSlope = slope, SclInter = inter,
            QformCode = 0, SformCode = 0, SrowX = [1, 0, 0], SrowY = [0, 1, 0], SrowZ = [0, 0, 1],
        };
        return new MiqVolume(LastImage = new MiqImage
        {
            Header = header, Storage = storage, PayloadOffset = 0, ElementStrides = strides,
        });
    }

    MiqImage LastImage = null!;

    static (List<int> bits, List<int> rowLengths) Walk(MiqVolume v, int t)
    {
        var bits = new List<int>();
        var rows = new List<int>();
        Assert.True(v.ForEachStoragePlane(t, (values, rowLength) =>
        {
            bits.AddRange(values.Select(f => BitConverter.SingleToInt32Bits(f)));
            rows.Add(rowLength);
            return true;
        }));
        return (bits, rows);
    }

    /// Voxel values of timepoint t, placed at their element offset from voxel (0,0,0,t).
    static List<int> ExpectedStorageOrder(MiqVolume v, MiqImage image, int t)
    {
        var expected = new int[W * Hgt * D];
        var origin = image.VoxelElementIndex(0, 0, 0, t);
        for (var z = 0; z < D; z++)
            for (var y = 0; y < Hgt; y++)
                for (var x = 0; x < W; x++)
                    expected[image.VoxelElementIndex(x, y, z, t) - origin] =
                        BitConverter.SingleToInt32Bits(v.VoxelValue(x, y, z, t));
        return [.. expected];
    }

    static List<int> ExpectedXFastest(MiqVolume v, int t)
    {
        var expected = new List<int>();
        for (var z = 0; z < D; z++)
            for (var y = 0; y < Hgt; y++)
                for (var x = 0; x < W; x++)
                    expected.Add(BitConverter.SingleToInt32Bits(v.VoxelValue(x, y, z, t)));
        return expected;
    }

    public static IEnumerable<object[]> Datatypes() =>
        new[]
        {
            MiqDatatype.Uint8, MiqDatatype.Int8, MiqDatatype.Int16, MiqDatatype.Uint16,
            MiqDatatype.Int32, MiqDatatype.Uint32, MiqDatatype.Float32, MiqDatatype.Float64,
            MiqDatatype.Int64, MiqDatatype.Uint64,
        }.SelectMany(dt => new[] { new object[] { dt, true }, new object[] { dt, false } });

    [Theory]
    [MemberData(nameof(Datatypes))]
    public void RowMajor_MatchesVoxel_EveryDatatypeAndEndianness(MiqDatatype dt, bool littleEndian)
    {
        foreach (var (slope, inter) in new[] { (0f, 0f), (2.5f, -3f) })
        {
            var v = Make(dt, littleEndian, slope, inter);
            Assert.True(v.Volume0IsContiguous);
            for (var t = 0; t < T; t++)
            {
                var (bits, rows) = Walk(v, t);
                Assert.Equal(ExpectedXFastest(v, t), bits);
                Assert.All(rows, r => Assert.Equal(W, r));
            }
        }
    }

    [Fact]
    public void DensePermutedStrides_MatchVoxel_InStorageOrder()
    {
        // y fastest, then x, then z, then t (a dense MIF-style layout).
        int[] strides = [Hgt, 1, W * Hgt, W * Hgt * D];
        var v = Make(MiqDatatype.Int16, littleEndian: false, slope: 0.5f, inter: 10f, strides: strides);
        Assert.True(v.Volume0IsContiguous);
        for (var t = 0; t < T; t++)
        {
            var (bits, rows) = Walk(v, t);
            Assert.Equal(ExpectedStorageOrder(v, LastImage, t), bits);
            Assert.All(rows, r => Assert.Equal(Hgt, r)); // the storage row is the y axis
        }
    }

    [Fact]
    public void VolumeInterleavedLayout_WalksVoxelXFastest()
    {
        // Volume axis fastest (DWI-style): not dense, so the Voxel walk is used.
        int[] strides = [T, T * W, T * W * Hgt, 1];
        var v = Make(MiqDatatype.Float32, strides: strides);
        Assert.False(v.Volume0IsContiguous);
        for (var t = 0; t < T; t++)
        {
            var (bits, rows) = Walk(v, t);
            Assert.Equal(ExpectedXFastest(v, t), bits);
            Assert.All(rows, r => Assert.Equal(W, r));
        }
    }

    [Fact]
    public void PartialPayload_ReadsZeroPastTheEnd_LikeVoxel()
    {
        // Volume 0 plus part of a plane of volume 1, as a truncated or partial load.
        var v = Make(MiqDatatype.Uint16, slope: 3f, inter: 7f, payloadElements: W * Hgt * D + 7);
        Assert.Equal(ExpectedXFastest(v, 0), Walk(v, 0).bits);
        var (bits, _) = Walk(v, 1);
        Assert.Equal(ExpectedXFastest(v, 1), bits);
        Assert.Contains(BitConverter.SingleToInt32Bits(0f), bits); // the unscaled 0f, not 0·3+7
    }

    [Fact]
    public void StopsWhenBodyReturnsFalse()
    {
        var v = Make(MiqDatatype.Uint8);
        var planes = 0;
        Assert.False(v.ForEachStoragePlane(0, (_, _) => ++planes < 2));
        Assert.Equal(2, planes);
    }
}
