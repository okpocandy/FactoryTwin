using System;
using System.Numerics;
using static System.Math;

namespace FactoryTwin.Simulation
{
    public readonly struct ArmPose
    {
        public readonly Vector3 Tip;
        public readonly Quaternion Orientation;
        public ArmPose(Vector3 tip, Quaternion orientation) { Tip = tip; Orientation = orientation; }
    }

    public readonly struct Joints
    {
        public readonly float J1, J2, J3, J4, J5, J6;
        public Joints(float a, float b, float c, float d, float e, float f)
        {
            J1 = a; J2 = b; J3 = c; J4 = d; J5 = e; J6 = f;
        }

        public bool InRange => Abs(J1) <= 170 && J2 >= -25 && J2 <= 145 && J3 >= -145 && J3 <= 0
            && Abs(J4) <= 170 && Abs(J5) <= 122 && Abs(J6) <= 180;
    }

    // Generic 6R arm with a spherical wrist. Local +X follows each link, world Y is up.
    // Choose the elbow-up branch and negative wrist bend for this cell's front quadrant.
    public static class ArmKinematics
    {
        public const float Shoulder = 1.21f, Offset = .16f, Upper = 1f, Fore = .99f, Tool = .39f, BaseZ = 1.45f;
        const float Rad = (float)PI / 180;
        public static float BaseX => PlantLayout.StationX(Plant.Robot);
        static Quaternion Rx(float angle) => Quaternion.CreateFromAxisAngle(Vector3.UnitX, angle * Rad);
        static Quaternion Ry(float angle) => Quaternion.CreateFromAxisAngle(Vector3.UnitY, angle * Rad);
        static Quaternion Rz(float angle) => Quaternion.CreateFromAxisAngle(Vector3.UnitZ, angle * Rad);
        static Vector3 Link(Quaternion q, float length) => Vector3.Transform(Vector3.UnitX * length, q);

        public static ArmPose Forward(Joints j)
        {
            var yaw = Ry(j.J1);
            var shoulder = yaw * Rz(j.J2);
            var elbow = shoulder * Rz(j.J3);
            var tool = Quaternion.Normalize(elbow * Rx(j.J4) * Rz(j.J5) * Rx(j.J6));
            var wrist = new Vector3(BaseX, Shoulder, BaseZ) + Link(yaw, Offset)
                        + Link(shoulder, Upper) + Link(elbow, Fore);
            return new ArmPose(wrist + Link(tool, Tool), tool);
        }

        public static bool TrySolve(ArmPose target, out Joints angles)
        {
            angles = default;
            var v = target.Tip - Link(target.Orientation, Tool) - new Vector3(BaseX, Shoulder, BaseZ);
            float radius = (float)Sqrt(v.X * v.X + v.Z * v.Z) - Offset;
            if (radius < .005f) return false;
            float cosine = (radius * radius + v.Y * v.Y - Upper * Upper - Fore * Fore) / (2 * Upper * Fore);
            if (Abs(cosine) > 1) return false;
            float a = (float)Atan2(-v.Z, v.X) / Rad;
            float c = -(float)Acos(cosine);
            float b = (float)(Atan2(v.Y, radius) - Atan2(Fore * Sin(c), Upper + Fore * Cos(c))) / Rad;
            c /= Rad;

            var relative = Quaternion.Inverse(Ry(a) * Rz(b + c)) * target.Orientation;
            var axis = Link(relative, 1);
            float e = -(float)Acos(Max(-1f, Min(1f, axis.X))) / Rad;
            float d = Abs(e) < .002f ? 0 : (float)Atan2(-axis.Z, -axis.Y) / Rad;
            var roll = Quaternion.Inverse(Rx(d) * Rz(e)) * relative;
            var y = Vector3.Transform(Vector3.UnitY, roll);
            float f = (float)Atan2(y.Z, y.Y) / Rad;
            angles = new Joints(a, b, c, d, e, f);
            return angles.InRange;
        }

        static ArmPose Waypoint(float x, float y, float z, float yaw, float tilt = 0) =>
            new ArmPose(new Vector3(BaseX + x, y, z), Ry(yaw) * Rz(-90) * Ry(tilt));

        static ArmPose Blend(ArmPose a, ArmPose b, float t)
        {
            t = Max(0, Min(1, t));
            t = t * t * t * (10 + t * (-15 + 6 * t));
            return new ArmPose(Vector3.Lerp(a.Tip, b.Tip, t), Quaternion.Slerp(a.Orientation, b.Orientation, t));
        }

        public static ArmPose Path(float phase)
        {
            var home = Waypoint(1.14f, 1.78f, 1.41f, 5);
            var pick = Waypoint(1.14f, 1.239f, 1.41f, 5);
            var via = Waypoint(.97f, 1.92f, .45f, 43, 9);
            var above = Waypoint(0, 1.77f, 0, 85);
            var place = Waypoint(0, 1.279f, 0, 85);
            if (phase < .16f) return Blend(home, pick, phase / .16f);
            if (phase < .21f) return pick;
            if (phase < .34f) return Blend(pick, home, (phase - .21f) / .13f);
            if (phase < .46f) return Blend(home, via, (phase - .34f) / .12f);
            if (phase < .58f) return Blend(via, above, (phase - .46f) / .12f);
            if (phase < .7f) return Blend(above, place, (phase - .58f) / .12f);
            if (phase < .74f) return place;
            if (phase < .83f) return Blend(place, above, (phase - .74f) / .09f);
            if (phase < .92f) return Blend(above, via, (phase - .83f) / .09f);
            return Blend(via, home, (phase - .92f) / .08f);
        }
    }
}
