// Adapted from NativeMapTeleport (MIT, see notices).
using MioGame;

namespace MioCollect;

// Native matrix member-return ABI in this MioBinds release reverses this/out.
// Read these simple layouts directly; no native function pointers are invoked.
internal static unsafe class NativeMath
{
    internal static Vec_float_3 Translation(in Mat_float_3_4 m)
    {
        fixed (Mat_float_3_4* p = &m)
        { float* a = (float*)p; return new() { x = a[9], y = a[10], z = a[11] }; }
    }
    internal static Vec_float_4 Row(in Mat_float_3_4 m, uint row)
    {
        if (row >= 3) throw new ArgumentOutOfRangeException(nameof(row));
        fixed (Mat_float_3_4* p = &m)
        { float* a = (float*)p; return new() { x=a[row], y=a[row+3], z=a[row+6], w=a[row+9] }; }
    }
    internal static Vec_float_4 Row(in Mat_float_4_4 m, uint row)
    {
        if (row >= 4) throw new ArgumentOutOfRangeException(nameof(row));
        fixed (Mat_float_4_4* p = &m)
        { float* a = (float*)p; return new() { x=a[row], y=a[row+4], z=a[row+8], w=a[row+12] }; }
    }
    internal static Vec_float_3 TransformPoint(in Mat_float_3_4 m, Vec_float_3 v)
    {
        fixed (Mat_float_3_4* p = &m)
        {
            float* a = (float*)p;
            return new() {x=a[0]*v.x+a[3]*v.y+a[6]*v.z+a[9],
                y=a[1]*v.x+a[4]*v.y+a[7]*v.z+a[10], z=a[2]*v.x+a[5]*v.y+a[8]*v.z+a[11]};
        }
    }
    internal static Vec_float_3 TransformVector(in Mat_float_3_4 m, Vec_float_3 v)
    {
        fixed (Mat_float_3_4* p = &m)
        {
            float* a = (float*)p;
            return new() {x=a[0]*v.x+a[3]*v.y+a[6]*v.z,
                y=a[1]*v.x+a[4]*v.y+a[7]*v.z,z=a[2]*v.x+a[5]*v.y+a[8]*v.z};
        }
    }
}
