namespace MIQ.Parsing;

/// Anatomical world axis (RAS basis). Port of MIQCore's AnatomicalAxis.
public enum AnatomicalAxis { RightLeft, AnteriorPosterior, SuperiorInferior }

/// Per-storage-axis anatomical role. <see cref="Positive"/> true means +storage
/// matches +R/+A/+S. Port of MIQCore's StorageAxisOrientation.
public readonly struct StorageAxisOrientation(AnatomicalAxis axis, bool positive)
{
    public AnatomicalAxis Axis { get; } = axis;
    public bool Positive { get; } = positive;

    public string Letter => (Axis, Positive) switch
    {
        (AnatomicalAxis.RightLeft, true) => "R",
        (AnatomicalAxis.RightLeft, false) => "L",
        (AnatomicalAxis.AnteriorPosterior, true) => "A",
        (AnatomicalAxis.AnteriorPosterior, false) => "P",
        (AnatomicalAxis.SuperiorInferior, true) => "S",
        _ => "I",
    };

    public StorageAxisOrientation Opposite => new(Axis, !Positive);
}

public enum SlicePlane { Coronal, Sagittal, Axial }

/// Edge labels for one slice. Port of MIQCore's SliceOrientationLabels.
public sealed class SliceOrientationLabels(
    string leading, string trailing, string top, string bottom, bool isUnknown = false)
{
    public string Leading { get; } = leading;
    public string Trailing { get; } = trailing;
    public string Top { get; } = top;
    public string Bottom { get; } = bottom;
    public bool IsUnknown { get; } = isUnknown;

    public static readonly SliceOrientationLabels Unknown = new("?", "?", "?", "?", isUnknown: true);
}

/// Authoritative per-storage-axis anatomical mapping. Port of MIQCore's
/// OrientationFrame. Built at parse time from sform (preferred) or qform.
public sealed class OrientationFrame
{
    public IReadOnlyList<StorageAxisOrientation> Axes { get; }

    private OrientationFrame(IReadOnlyList<StorageAxisOrientation> axes) => Axes = axes;

    /// 3-letter storage orientation, e.g. "RAS".
    public string Label => string.Concat(Axes.Select(a => a.Letter));

    public SliceOrientationLabels DisplayLabels(SlicePlane plane)
    {
        var (h, v) = plane switch
        {
            SlicePlane.Coronal => (0, 2),
            SlicePlane.Sagittal => (1, 2),
            _ => (0, 1), // axial
        };
        var ha = Axes[h];
        var va = Axes[v];
        // Stored plan: hReversed=false, vReversed=true. Trailing column is the
        // +storage end of h; top row is the +storage end of v.
        return new SliceOrientationLabels(
            leading: ha.Opposite.Letter,
            trailing: ha.Letter,
            top: va.Letter,
            bottom: va.Opposite.Letter);
    }

    /// Build from three sform-style row vectors (one per world axis x,y,z). Storage
    /// axes are the columns. The largest |direction cosine| is assigned first and
    /// each world axis is used once, so double-oblique scans whose columns share a
    /// dominant world axis still resolve (as in nibabel's io_orientation). Null when
    /// the columns don't span three dimensions (zero, parallel or non-finite).
    public static OrientationFrame? From(
        IReadOnlyList<float> srowX, IReadOnlyList<float> srowY, IReadOnlyList<float> srowZ)
    {
        // Unit columns, so voxel size doesn't influence the assignment. Double keeps
        // nearly equal float components from rounding into ties.
        var columns = new double[3][];
        for (var col = 0; col < 3; col++)
        {
            double x = col < srowX.Count ? srowX[col] : 0;
            double y = col < srowY.Count ? srowY[col] : 0;
            double z = col < srowZ.Count ? srowZ[col] : 0;
            var norm = Math.Sqrt(x * x + y * y + z * z);
            columns[col] = [x / norm, y / norm, z / norm];
        }
        var (a, b, c) = (columns[0], columns[1], columns[2]);
        var determinant = a[0] * (b[1] * c[2] - b[2] * c[1])
                        - a[1] * (b[0] * c[2] - b[2] * c[0])
                        + a[2] * (b[0] * c[1] - b[1] * c[0]);
        // Negated so that NaN (zero or non-finite column) is rejected too.
        if (!(Math.Abs(determinant) > 0.01)) return null;

        // Rows are world x, y, z, in AnatomicalAxis order.
        var axes = new StorageAxisOrientation[3];
        var colUsed = new bool[3];
        var rowUsed = new bool[3];
        var byMagnitude =
            from col in Enumerable.Range(0, 3)
            from row in Enumerable.Range(0, 3)
            orderby Math.Abs(columns[col][row]) descending
            select (col, row);
        foreach (var (col, row) in byMagnitude)
        {
            if (colUsed[col] || rowUsed[row]) continue;
            axes[col] = new((AnatomicalAxis)row, columns[col][row] >= 0);
            colUsed[col] = rowUsed[row] = true;
        }
        return new OrientationFrame(axes);
    }

    /// Build from a NIfTI qform quaternion. qfac is sign of pixdim[0].
    public static OrientationFrame? FromQuaternion(float b, float c, float d, float qfac)
    {
        var rows = QuaternionRows(b, c, d, qfac);
        return From(rows[0], rows[1], rows[2]);
    }

    /// The qform's rotation matrix (qfac applied) as three sform-style rows, so it
    /// can be compared column by column with an sform.
    internal static float[][] QuaternionRows(float b, float c, float d, float qfac)
    {
        var aSquared = Math.Max(0f, 1 - b * b - c * c - d * d);
        var a = (float)Math.Sqrt(aSquared);
        var qs = qfac < 0 ? -1f : 1f;

        var r00 = a * a + b * b - c * c - d * d;
        var r01 = 2 * (b * c - a * d);
        var r02 = 2 * (b * d + a * c) * qs;
        var r10 = 2 * (b * c + a * d);
        var r11 = a * a + c * c - b * b - d * d;
        var r12 = 2 * (c * d - a * b) * qs;
        var r20 = 2 * (b * d - a * c);
        var r21 = 2 * (c * d + a * b);
        var r22 = (a * a + d * d - b * b - c * c) * qs;

        return [[r00, r01, r02], [r10, r11, r12], [r20, r21, r22]];
    }
}
