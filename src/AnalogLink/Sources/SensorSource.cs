using AnalogLink.Core;
using UnityEngine;

namespace AnalogLink.Sources
{
    /// <summary>
    /// Sensor: closeness of the nearest thing inside the sensor's capsule. 1 at the near end of the
    /// detection range, 0 at the far end or when nothing is there.
    /// </summary>
    internal sealed class SensorSource : MeterSource
    {
        private const int MaxHits = 64;

        private readonly SensorBlock sensor;
        private readonly MToggle ignoreStatic;

        public SensorSource(SensorBlock block, int[] outputs)
            : base(block, outputs)
        {
            sensor = block;
            ignoreStatic = Mappers.Find<MToggle>(block, "ignore-static");
        }

        protected override float Measure()
        {
            if (sensor.sensorPos == null)
            {
                return 0f;
            }

            // Same area as SensorBlock.GetSensorArea.
            float r = Safe(sensor.RadiusSllider.Value);
            float distance = Safe(sensor.DistanceSlider.Value);
            float proximity = Mathf.Max(Safe(sensor.ProximitySlider.Value), 0f);
            float trueDist = Mathf.Max(distance - r * 2f, 0f);
            Vector3 forward = -sensor.transform.up;
            Vector3 start = sensor.sensorPos.position + forward * (proximity + r);

            bool onlyMoving = ignoreStatic != null && ignoreStatic.IsActive;
            int mask = onlyMoving ? (int)sensor.sensorMask : ((int)sensor.sensorMask | (int)sensor.floorMask);

            float nearest = float.PositiveInfinity;

            Collider[] overlaps = Physics.OverlapSphere(start, r, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < overlaps.Length; i++)
            {
                if (Counts(overlaps[i], onlyMoving))
                {
                    nearest = 0f;
                    break;
                }
            }

            if (nearest > 0f && trueDist > float.Epsilon)
            {
                RaycastHit[] hits = Physics.SphereCastAll(start, r, forward, trueDist, mask, QueryTriggerInteraction.Ignore);
                int count = Mathf.Min(hits.Length, MaxHits);
                for (int i = 0; i < count; i++)
                {
                    if (hits[i].distance < nearest && Counts(hits[i].collider, onlyMoving))
                    {
                        nearest = hits[i].distance;
                    }
                }
            }

            if (float.IsPositiveInfinity(nearest))
            {
                return 0f;
            }
            if (trueDist <= float.Epsilon)
            {
                return 1f;
            }
            return 1f - Mathf.Clamp01(nearest / trueDist);
        }

        private bool Counts(Collider collider, bool onlyMoving)
        {
            if (collider == null || collider.transform == sensor.transform)
            {
                return false;
            }
            if (onlyMoving)
            {
                Rigidbody body = collider.attachedRigidbody;
                if (body == null || body.isKinematic)
                {
                    return false;
                }
            }
            return true;
        }

        private static float Safe(float v)
        {
            return float.IsNaN(v) ? 0f : v;
        }
    }
}
