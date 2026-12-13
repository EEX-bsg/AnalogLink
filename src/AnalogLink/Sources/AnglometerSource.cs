using AnalogLink.Core;
using UnityEngine;

namespace AnalogLink.Sources
{
    /// <summary>
    /// Anglometer: the needle's position inside the dial's arc (start angle = 0, end angle = 1).
    /// Outside the arc the value sticks to the nearer end. Mirrors AnglometerBlock (1.9.1-25590).
    /// </summary>
    internal sealed class AnglometerSource : MeterSource
    {
        public const int ModeInitial = 0;
        public const int ModeGravity = 1;
        public const int ModeVelocity = 2;
        public const int ModeCursor = 3;
        public const int ModeCamera = 4;

        // How long a direction received from the machine's owner stays valid.
        private const float RemoteTimeout = 1f;

        private readonly AnglometerBlock anglometer;
        private readonly MMenu alignment;
        private readonly MSlider cursorBias;
        private Vector3 targetDir;

        private Vector3 remoteDir;
        private float remoteTime = float.NegativeInfinity;
        private bool hasRemote;

        public AnglometerSource(AnglometerBlock block, int[] outputs)
            : base(block, outputs)
        {
            anglometer = block;
            alignment = Mappers.Find<MMenu>(block, "alignment");
            cursorBias = Mappers.Find<MSlider>(block, "cursor-bias");
            // Same as AnglometerBlock.Awake on the simulation copy: the copy is still unrotated here and
            // the machine's spawn rotation is applied when it becomes ready.
            Machine machine = block.ParentMachine;
            targetDir = machine != null ? machine.MachineSpawnRotation * block.transform.up : block.transform.up;
        }

        /// <summary>Directions received from the machine's owner (MP host only). Shown by the console dump.</summary>
        public int RemoteCount { get; private set; }

        public int Mode
        {
            get { return alignment != null ? alignment.Value : ModeInitial; }
        }

        /// <summary>True when the direction depends on someone's camera or mouse.</summary>
        public static bool UsesView(int mode)
        {
            return mode == ModeCursor || mode == ModeCamera;
        }

        /// <summary>Direction sent by the machine's owner (MP host, machine of another player).</summary>
        public void SetRemoteDirection(Vector3 dir)
        {
            if (dir.sqrMagnitude < 0.25f)
            {
                return;
            }
            remoteDir = dir.normalized;
            remoteTime = Time.time;
            hasRemote = true;
            RemoteCount++;
        }

        protected override float Measure()
        {
            targetDir = TargetDirection(targetDir);
            float mid = CorrectedAngle(targetDir);
            return ArcPosition(mid);
        }

        private Vector3 TargetDirection(Vector3 current)
        {
            int mode = Mode;
            switch (mode)
            {
                case ModeInitial:
                    return current;
                case ModeGravity:
                    return GravityController.gravityOverride ? -anglometer.gravInfo.gravityDirNormal : Vector3.up;
                case ModeVelocity:
                    return VelocityDirection(current);
                case ModeCursor:
                case ModeCamera:
                    if (IsRemoteMachine())
                    {
                        // Global simulation of another player's machine: their view, not ours.
                        if (hasRemote && Time.time - remoteTime < RemoteTimeout)
                        {
                            return remoteDir;
                        }
                        return hasRemote ? remoteDir : current;
                    }
                    Vector3 dir;
                    return ViewMath.TryDirection(anglometer, mode, cursorBias != null ? cursorBias.Value : 1f, out dir) ? dir : current;
                default:
                    return current;
            }
        }

        private bool IsRemoteMachine()
        {
            Machine machine = Block.ParentMachine;
            return machine != null && !machine.isLocalMachine;
        }

        private Vector3 VelocityDirection(Vector3 current)
        {
            Vector3 velocity = Block.Rigidbody != null ? Block.Rigidbody.velocity : Vector3.zero;
            float magnitude = velocity.magnitude;
            if (magnitude < 0.1f)
            {
                return current;
            }
            Vector3 to = velocity / magnitude;
            float t = magnitude * Time.fixedDeltaTime * 10f * (Vector3.Dot(current, to) * 0.5f + 0.51f);
            return LerpAroundAxis(current, to, Block.transform.forward, t);
        }

        private static Vector3 LerpAroundAxis(Vector3 from, Vector3 to, Vector3 axis, float t)
        {
            if (t >= 1f)
            {
                return to;
            }
            from -= axis * Vector3.Dot(from, axis);
            to -= axis * Vector3.Dot(to, axis);
            from.Normalize();
            to.Normalize();
            float angle = Vector3.Angle(from, to) * Mathf.Sign(Vector3.Dot(Vector3.Cross(from, to), axis));
            return Quaternion.AngleAxis(Mathf.Lerp(0f, angle, t), axis) * from;
        }

        private static float ClampAngle(float a)
        {
            return a < 0f ? a + 360f : a;
        }

        private float CorrectedAngle(Vector3 dir)
        {
            float start = ClampAngle(anglometer.StartSlider.Value);
            float end = ClampAngle(anglometer.StopSlider.Value);
            float arc = ClampAngle(end - start);
            float opposite = ClampAngle(arc / 2f - 180f + start);
            // Near the dial axis the angle is meaningless: the needle drifts to the side opposite the arc.
            float alongAxis = Mathf.Abs(Vector3.Dot(Block.transform.forward, targetDir));
            float drift = Mathf.InverseLerp(0.9f, 1f, alongAxis);
            return Mathf.Lerp(ClampAngle(anglometer.CurrentAngle(dir)), opposite, drift);
        }

        private float ArcPosition(float mid)
        {
            float start = ClampAngle(anglometer.StartSlider.Value);
            float end = ClampAngle(anglometer.StopSlider.Value);
            float arc = ClampAngle(end - start);
            float rel = ClampAngle(ClampAngle(mid) - start) % 360f;
            if (arc < 0.5f)
            {
                // Start equals end: vanilla treats this as a single direction (±0.5°).
                return rel < 0.5f || rel > 359.5f ? 1f : 0f;
            }
            if (rel <= arc)
            {
                return rel / arc;
            }
            // Outside the arc: the nearer end.
            return rel - arc < 360f - rel ? 1f : 0f;
        }
    }

    /// <summary>The cursor / camera direction of AnglometerBlock, computed with this game's camera and mouse.</summary>
    internal static class ViewMath
    {
        public static bool TryDirection(BlockBehaviour block, int mode, float bias, out Vector3 dir)
        {
            dir = Vector3.zero;
            Camera cam = Camera.main;
            if (cam == null)
            {
                return false;
            }
            if (mode == AnglometerSource.ModeCamera)
            {
                dir = cam.transform.forward;
                return true;
            }
            Vector3 toCamera = -cam.transform.forward;
            Vector3 forward = block.transform.forward;
            Vector3 inPoint = block.transform.position + forward * 0.5f;
            if (Vector3.Dot(toCamera, forward) <= 0f)
            {
                forward = -forward;
            }
            Plane plane = new Plane((forward + toCamera * 0.95f * bias).normalized, inPoint);
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            float enter;
            if (plane.Raycast(ray, out enter))
            {
                dir = (ray.origin + ray.direction * enter - block.transform.position).normalized;
                return true;
            }
            Vector3 near = cam.ScreenToWorldPoint(new Vector3(Input.mousePosition.x, Input.mousePosition.y, 0.3f));
            float distance = plane.GetDistanceToPoint(near);
            if (Mathf.Abs(distance) < 100f)
            {
                dir = (near - plane.normal * distance - block.transform.position).normalized;
                return true;
            }
            return false;
        }
    }
}
