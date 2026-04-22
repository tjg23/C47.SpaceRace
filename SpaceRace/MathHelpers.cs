using NumVec3 = System.Numerics.Vector3;
using NumQuat = System.Numerics.Quaternion;
using XnaVec3 = Microsoft.Xna.Framework.Vector3;
using XnaQuat = Microsoft.Xna.Framework.Quaternion;
using XnaMat = Microsoft.Xna.Framework.Matrix;

namespace SpaceRace;

public static class MathHelpers
{
    public static XnaVec3 ToXna(this NumVec3 v) => new(v.X, v.Y, v.Z);
    public static NumVec3 ToNum(this XnaVec3 v) => new(v.X, v.Y, v.Z);
    public static XnaQuat ToXna(this NumQuat q) => new(q.X, q.Y, q.Z, q.W);
    public static NumQuat ToNum(this XnaQuat q) => new(q.X, q.Y, q.Z, q.W);

    public static XnaMat WorldMatrix(NumVec3 position, NumQuat orientation)
    {
        return XnaMat.CreateFromQuaternion(orientation.ToXna()) *
               XnaMat.CreateTranslation(position.ToXna());
    }

    public static NumVec3 LocalForward(NumQuat orientation)
        => NumVec3.Transform(new NumVec3(0, 0, 1), orientation);

    public static NumVec3 LocalUp(NumQuat orientation)
        => NumVec3.Transform(new NumVec3(0, 1, 0), orientation);

    public static NumVec3 LocalRight(NumQuat orientation)
        => NumVec3.Transform(new NumVec3(1, 0, 0), orientation);
}
