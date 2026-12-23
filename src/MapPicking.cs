// Adapted from NativeMapTeleport (MIT, see notices).
using System.Numerics;

namespace MioCollect;

// Coordinates and identities here are copied values; no native object survives a callback.
internal readonly record struct PixelRect(float X, float Y, float Width, float Height)
{
    internal bool IsValid => float.IsFinite(X) && float.IsFinite(Y) &&
        float.IsFinite(Width) && float.IsFinite(Height) && Width > 0 && Height > 0 &&
        float.IsFinite(X + Width) && float.IsFinite(Y + Height);
    internal Vector2 Size => new(Width, Height);

    // Pixels use a top-left origin and a half-open viewport.
    internal bool Contains(Vector2 point) => IsValid &&
        float.IsFinite(point.X) && float.IsFinite(point.Y) &&
        point.X >= X && point.Y >= Y && point.X < X + Width && point.Y < Y + Height;

    internal Vector2 NdcToPixel(Vector2 ndc) => !IsValid
        ? new(float.NaN, float.NaN)
        : new(X + (1 + ndc.X) * Width * .5f, Y + (1 - ndc.Y) * Height * .5f);

    internal Vector2 PixelToNdc(Vector2 point) => !IsValid
        ? new(float.NaN, float.NaN)
        : new((point.X - X) / Width * 2 - 1, 1 - (point.Y - Y) / Height * 2);
}

internal static class MapCoordinates
{
    internal static bool TryProject(Matrix4x4 map, Matrix4x4 ui, Vector3 point, out Vector2 ndc)
    {
        ndc = default;
        Vector4 raw = Multiply(map, new(point, 1));
        if (!Finite(raw) || raw.W < .0001f) return false;
        Vector2 textureNdc = new(raw.X / raw.W, raw.Y / raw.W);
        // The native map is an offscreen texture. The final compositor cannot
        // restore glyphs that were clipped from that texture.
        if (!InNdc(textureNdc)) return false;
        Vector4 final = Multiply(ui, new(textureNdc, 0, 1));
        if (!Finite(final) || final.W < .0001f) return false;
        Vector2 result = new(final.X / final.W, final.Y / final.W);
        if (!InNdc(result)) return false;
        ndc = result;
        return true;
    }

    // Imm's 1920x1080 design canvas has an upward Y axis.
    internal static Vector2 ImmAnchor(Vector2 targetPixel, PixelRect immRaster)
    {
        Vector2 ndc = immRaster.PixelToNdc(targetPixel);
        return new((1 + ndc.X) * 960, (1 + ndc.Y) * 540);
    }

    private static bool InNdc(Vector2 point) => float.IsFinite(point.X) &&
        float.IsFinite(point.Y) && MathF.Abs(point.X) <= 1 && MathF.Abs(point.Y) <= 1;
    private static bool Finite(Vector2 value) => float.IsFinite(value.X) && float.IsFinite(value.Y);
    private static bool Finite(Vector4 value) => float.IsFinite(value.X) &&
        float.IsFinite(value.Y) && float.IsFinite(value.Z) && float.IsFinite(value.W);
    private static Vector4 Multiply(Matrix4x4 matrix, Vector4 value) => new(
        matrix.M11 * value.X + matrix.M12 * value.Y + matrix.M13 * value.Z + matrix.M14 * value.W,
        matrix.M21 * value.X + matrix.M22 * value.Y + matrix.M23 * value.Z + matrix.M24 * value.W,
        matrix.M31 * value.X + matrix.M32 * value.Y + matrix.M33 * value.Z + matrix.M34 * value.W,
        matrix.M41 * value.X + matrix.M42 * value.Y + matrix.M43 * value.Z + matrix.M44 * value.W);
}
