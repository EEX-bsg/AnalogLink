using AnalogLink.Core;
using UnityEngine;

namespace AnalogLink.Sources
{
    /// <summary>Common shape of the measuring blocks: activation, reverse toggle, value mapped to 0-1.</summary>
    internal abstract class MeterSource : AnalogSource
    {
        private readonly Activation activation;
        private readonly MToggle reverse;
        protected readonly SourceOptions Options;

        protected MeterSource(BlockBehaviour block, int[] outputs)
            : base(block, outputs)
        {
            activation = new Activation(block);
            reverse = Mappers.Find<MToggle>(block, "reverse");
            Options = block.GetComponent<SourceOptions>();
        }

        public override void Bind(AnalogBus bus)
        {
            activation.Bind(bus);
        }

        protected sealed override float Evaluate(AnalogBus bus)
        {
            bool detecting = activation.Detecting(bus);
            // Keep measuring while inactive: some meters integrate state every step.
            float value = Measure();
            if (!detecting)
            {
                return 0f;
            }
            value = Mathf.Clamp01(value);
            return reverse != null && reverse.IsActive ? 1f - value : value;
        }

        /// <summary>Measurement as 0-1, before the reverse toggle.</summary>
        protected abstract float Measure();

        protected float MapRange(float raw)
        {
            float min = Options != null ? Options.Min : 0f;
            float max = Options != null ? Options.Max : 1f;
            if (Mathf.Approximately(min, max))
            {
                return raw >= max ? 1f : 0f;
            }
            return Mathf.InverseLerp(min, max, raw);
        }
    }

    internal sealed class AltimeterSource : MeterSource
    {
        private readonly AltimeterBlock altimeter;

        public AltimeterSource(AltimeterBlock block, int[] outputs)
            : base(block, outputs)
        {
            altimeter = block;
        }

        protected override float Measure()
        {
            return MapRange(altimeter.Height);
        }
    }

    internal sealed class SpeedometerSource : MeterSource
    {
        private readonly MToggle angular;
        private readonly MMenu direction;
        private Vector3 lastPosition;
        private Quaternion lastRotation;
        private bool hasLast;

        public SpeedometerSource(SpeedometerBlock block, int[] outputs)
            : base(block, outputs)
        {
            angular = Mappers.Find<MToggle>(block, "angular");
            direction = Mappers.Find<MMenu>(block, "directional");
        }

        protected override float Measure()
        {
            bool isAngular = angular != null && angular.IsActive;
            Vector3 velocity = Velocity(isAngular);
            int dir = direction != null ? direction.Value : 0;
            float speed;
            if (dir == 0)
            {
                speed = velocity.magnitude;
            }
            else
            {
                // Same axes as SpeedometerBlock: local Y for linear, local Z for angular.
                Vector3 local = Block.transform.InverseTransformDirection(velocity);
                float along = isAngular ? local.z : local.y;
                if (dir == 2)
                {
                    speed = Mathf.Max(along, 0f);
                }
                else if (dir == 3)
                {
                    speed = Mathf.Max(-along, 0f);
                }
                else
                {
                    speed = Mathf.Abs(along);
                }
            }
            return MapRange(speed);
        }

        private Vector3 Velocity(bool isAngular)
        {
            Transform t = Block.transform;
            Vector3 inferred = Vector3.zero;
            if (hasLast && Time.fixedDeltaTime > 0f)
            {
                if (isAngular)
                {
                    float angle;
                    Vector3 axis;
                    (t.rotation * Quaternion.Inverse(lastRotation)).ToAngleAxis(out angle, out axis);
                    if (angle > 180f)
                    {
                        angle -= 360f;
                    }
                    inferred = axis * angle * Mathf.Deg2Rad / Time.fixedDeltaTime;
                }
                else
                {
                    inferred = (t.position - lastPosition) / Time.fixedDeltaTime;
                }
            }
            lastPosition = t.position;
            lastRotation = t.rotation;
            hasLast = true;

            if (Block.noRigidbody || Block.Rigidbody == null)
            {
                return inferred;
            }
            return isAngular ? Block.Rigidbody.angularVelocity : Block.Rigidbody.velocity;
        }
    }

    internal sealed class FuelMeterSource : MeterSource
    {
        private readonly FuelMeterBehaviour meter;

        public FuelMeterSource(FuelMeterBehaviour block, int[] outputs)
            : base(block, outputs)
        {
            meter = block;
        }

        protected override float Measure()
        {
            FuelLine line = meter.fuelLine;
            if (line == null || line.fuel == null || line.fuel.max <= 0f)
            {
                return 0f;
            }
            return line.fuel.amount / line.fuel.max;
        }
    }

    internal sealed class RopeMeasureSource : MeterSource
    {
        private readonly RopeMeasure rope;
        private float lastLength;

        public RopeMeasureSource(RopeMeasure block, int[] outputs)
            : base(block, outputs)
        {
            rope = block;
        }

        protected override float Measure()
        {
            // The rope ends are the bodies of the two joints. A broken end keeps the last length.
            ConfigurableJoint a = rope.confJoint1;
            ConfigurableJoint b = rope.confJoint2;
            if (a != null && b != null)
            {
                lastLength = (b.transform.position - a.transform.position).magnitude;
            }
            return MapRange(lastLength);
        }
    }
}
