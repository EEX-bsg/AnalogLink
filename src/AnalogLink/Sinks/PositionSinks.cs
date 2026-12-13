using System;
using AnalogLink.Core;
using UnityEngine;

namespace AnalogLink.Sinks
{
    /// <summary>
    /// Steering hinge / steering block / rudder: the analog command sets the target angle inside the
    /// limits (no limits: ±90°) and the block moves there at its own rotation speed.
    /// One analog key: 0 = far opposite side, 0.5 = center, 1 = far side of that key. Both keys: right - left.
    /// </summary>
    internal sealed class SteeringSink : AnalogSink
    {
        private const float FreeRange = 90f;

        private readonly KeyChannel left;
        private readonly KeyChannel right;
        private readonly Func<float> getAngle;
        private readonly Action<float> setAngle;
        private readonly Func<float> step;
        private readonly MLimits limits;

        public SteeringSink(BlockBehaviour block, KeyChannel left, KeyChannel right, Func<float> getAngle, Action<float> setAngle, Func<float> step, MLimits limits)
            : base(block)
        {
            this.left = left;
            this.right = right;
            this.getAngle = getAngle;
            this.setAngle = setAngle;
            this.step = step;
            this.limits = limits;
            // The block would pull back to center or spin on its own; on the simulation copy only.
            Mappers.ForceToggle(block, "autoReturn", false);
            Mappers.ForceToggle(block, "automatic", false);
        }

        public static SteeringSink ForSteering(SteeringWheel wheel, AnalogBus bus)
        {
            return new SteeringSink(
                wheel,
                Channel(wheel, "left", bus),
                Channel(wheel, "right", bus),
                () => wheel.AngleToBe,
                v => wheel.AngleToBe = v,
                () => Time.fixedDeltaTime * 100f * wheel.targetAngleSpeed * wheel.SpeedSlider.Value,
                wheel.allowLimits ? wheel.LimitsSlider : null);
        }

        public static SteeringSink ForRudder(RudderController rudder, AnalogBus bus)
        {
            return new SteeringSink(
                rudder,
                Channel(rudder, "left", bus),
                Channel(rudder, "right", bus),
                () => rudder.AngleToBe,
                v => rudder.AngleToBe = v,
                () => Time.fixedDeltaTime * 100f * rudder.targetAngleSpeed * rudder.SpeedSlider.Value,
                rudder.allowLimits ? rudder.LimitsSlider : null);
        }

        internal static KeyChannel Channel(BlockBehaviour block, string key, AnalogBus bus)
        {
            MKey k = Mappers.Key(block, key);
            return k != null ? new KeyChannel(k, bus) : null;
        }

        protected override void Apply(AnalogBus bus)
        {
            float command = Command.Centered(right, left, bus);
            float target = Angles.Target(Block.Flipped, limits, FreeRange, command);
            float angle = getAngle();
            float maxStep = Mathf.Abs(step());
            if (maxStep <= 0f)
            {
                return;
            }
            setAngle(Mathf.MoveTowards(angle, target, maxStep));
        }
    }

    internal static class Angles
    {
        /// <summary>
        /// Target angle for a signed command (+1 = as far as the right key turns, -1 = as far as the left key).
        /// The vanilla steering blocks add input * FlipInvert with input = left - right and
        /// FlipInvert = flipped ? -1 : 1, and clamp to [-Max, Min] (flipped: [-Min, Max]).
        /// </summary>
        public static float Target(bool flipped, MLimits limits, float freeRange, float command)
        {
            float lower;
            float upper;
            if (limits != null && limits.UseLimitsToggle != null && limits.IsActive)
            {
                lower = flipped ? -limits.Min : -limits.Max;
                upper = flipped ? limits.Max : limits.Min;
            }
            else
            {
                lower = -freeRange;
                upper = freeRange;
            }
            // Right key moves the angle by -FlipInvert.
            bool rightGoesUp = flipped;
            float rightEnd = rightGoesUp ? upper : lower;
            float leftEnd = rightGoesUp ? lower : upper;
            return command >= 0f ? command * rightEnd : -command * leftEnd;
        }
    }

    /// <summary>
    /// Grid fin: its target angle is private, so the fin is driven by holding its left / right keys and
    /// reading the angle back from the joint's target rotation (written by the fin every step).
    /// </summary>
    internal sealed class GridFinSink : AnalogSink
    {
        private const float FreeRange = 90f;

        private readonly GridFinBlock fin;
        private readonly KeyChannel left;
        private readonly KeyChannel right;
        private readonly MLimits limits;

        public GridFinSink(GridFinBlock fin, AnalogBus bus)
            : base(fin)
        {
            this.fin = fin;
            left = SteeringSink.Channel(fin, "left", bus);
            right = SteeringSink.Channel(fin, "right", bus);
            limits = fin.LimitsSlider;
            Mappers.ForceToggle(fin, "autoReturn", false);
        }

        protected override void Apply(AnalogBus bus)
        {
            ConfigurableJoint joint = fin.blockJoint as ConfigurableJoint;
            if (joint == null)
            {
                Release();
                return;
            }
            float command = Command.Centered(right, left, bus);
            // GridFinBlock clamps to [-Max, Min] whether flipped or not, and moves by input * FlipInvert.
            float lower = -FreeRange;
            float upper = FreeRange;
            if (limits != null && limits.UseLimitsToggle != null && limits.IsActive)
            {
                lower = -limits.Max;
                upper = limits.Min;
            }
            bool rightGoesUp = fin.Flipped;
            float rightEnd = rightGoesUp ? upper : lower;
            float leftEnd = rightGoesUp ? lower : upper;
            float target = command >= 0f ? command * rightEnd : -command * leftEnd;

            float angle;
            Vector3 axis;
            joint.targetRotation.ToAngleAxis(out angle, out axis);
            if (angle > 180f)
            {
                angle -= 360f;
            }
            if (axis.x < 0f)
            {
                angle = -angle;
            }

            // Keys are read every other physics step, so allow a few steps of overshoot before reversing.
            float speed = Time.fixedDeltaTime * 100f * fin.targetAngleSpeed * fin.SpeedSlider.Value;
            float deadband = Mathf.Max(speed * 2.5f, 0.25f);
            float error = target - angle;
            bool moveUp = error > deadband;
            bool moveDown = error < -deadband;
            bool rightHeld = rightGoesUp ? moveUp : moveDown;
            bool leftHeld = rightGoesUp ? moveDown : moveUp;
            if (right != null)
            {
                right.Hold(rightHeld);
            }
            if (left != null)
            {
                left.Hold(leftHeld);
            }
        }

        public override void Release()
        {
            if (left != null)
            {
                left.Hold(false);
            }
            if (right != null)
            {
                right.Hold(false);
            }
        }
    }

    /// <summary>Piston: 0 = retracted, 1 = fully extended, moving at the piston's own speed.</summary>
    internal sealed class PistonSink : AnalogSink
    {
        private readonly SliderCompress piston;
        private readonly KeyChannel extend;

        public PistonSink(SliderCompress piston, AnalogBus bus)
            : base(piston)
        {
            this.piston = piston;
            extend = SteeringSink.Channel(piston, "extend", bus);
            // In toggle mode the piston only changes its target on a key press, so it leaves ours alone.
            Mappers.ForceToggle(piston, "toggle", true);
        }

        protected override void Apply(AnalogBus bus)
        {
            if (extend == null)
            {
                return;
            }
            piston.posToBe = Mathf.Lerp(piston.startLimit, piston.newLimit, extend.Value(bus));
        }
    }

    /// <summary>Wheels, cogs, motors and screws: speed = (forward - backward) × speed slider.</summary>
    internal sealed class MotorSink : AnalogSink
    {
        private readonly CogMotorControllerHinge motor;
        private readonly KeyChannel forward;
        private readonly KeyChannel backward;

        public MotorSink(CogMotorControllerHinge motor, AnalogBus bus)
            : base(motor)
        {
            this.motor = motor;
            forward = SteeringSink.Channel(motor, "forward", bus);
            backward = SteeringSink.Channel(motor, "backward", bus);
            // In toggle mode the motor only changes its input on a key press, so it leaves ours alone.
            Mappers.ForceToggle(motor, "automatic", false);
            Mappers.ForceToggle(motor, "toggle-mode", true);
        }

        protected override void Apply(AnalogBus bus)
        {
            motor.Input = Command.Differential(forward, backward, bus);
        }
    }
}
