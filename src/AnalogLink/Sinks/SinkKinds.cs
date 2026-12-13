using System;
using System.Collections.Generic;
using AnalogLink.Core;

namespace AnalogLink.Sinks
{
    /// <summary>
    /// Picks how a block follows analog variables. Blocks without a dedicated rule get a ThresholdSink per
    /// analog key from the router, and so do keys a dedicated rule does not use.
    /// </summary>
    internal static class SinkKinds
    {
        /// <summary>Returns null when the block has no dedicated rule. consumed receives the keys it drives.</summary>
        public static AnalogSink Create(BlockBehaviour block, AnalogBus bus, List<MKey> consumed)
        {
            SteeringWheel wheel = block as SteeringWheel;
            if (wheel != null)
            {
                Consume(block, consumed, "left", "right");
                return SteeringSink.ForSteering(wheel, bus);
            }
            RudderController rudder = block as RudderController;
            if (rudder != null)
            {
                Consume(block, consumed, "left", "right");
                return SteeringSink.ForRudder(rudder, bus);
            }
            GridFinBlock fin = block as GridFinBlock;
            if (fin != null)
            {
                Consume(block, consumed, "left", "right");
                return new GridFinSink(fin, bus);
            }
            CogMotorControllerHinge motor = block as CogMotorControllerHinge;
            if (motor != null)
            {
                // Flywheel in clutch mode has no forward/backward drive: plain threshold.
                if (!motor.allowControl)
                {
                    return null;
                }
                Consume(block, consumed, "forward", "backward");
                return new MotorSink(motor, bus);
            }
            SliderCompress piston = block as SliderCompress;
            if (piston != null)
            {
                Consume(block, consumed, "extend");
                return new PistonSink(piston, bus);
            }

            FlyingController spiral = block as FlyingController;
            if (spiral != null)
            {
                Force(block, "toggle-mode", false);
                Force(block, "automatic", false);
                return Scaled(block, bus, consumed, "spin", null, ScaledSink.Slider(spiral.SpeedSlider, false));
            }
            WaterCannonController water = block as WaterCannonController;
            if (water != null)
            {
                Force(block, "hold-to-fire", true);
                return Scaled(block, bus, consumed, "shoot", null, ScaledSink.Slider(water.StrengthSlider, false));
            }
            FlamethrowerController flame = block as FlamethrowerController;
            if (flame != null)
            {
                Force(block, "hold-to-fire", true);
                return Scaled(block, bus, consumed, "ignite", null, ScaledSink.Slider(flame.RangeSlider, true));
            }
            VacuumBlock vacuum = block as VacuumBlock;
            if (vacuum != null)
            {
                Force(block, "hold to vacuum", true);
                return Scaled(block, bus, consumed, "shoot", null, ScaledSink.Slider(vacuum.PowerSlider, false));
            }
            SqrBalloonController balloon = block as SqrBalloonController;
            if (balloon != null)
            {
                float rate = balloon.keyInputSpeed;
                return Scaled(block, bus, consumed, "rise", "drop", f => balloon.keyInputSpeed = rate * f);
            }
            ThrusterBlockBehaviour thruster = block as ThrusterBlockBehaviour;
            if (thruster != null)
            {
                Force(block, "toggle-mode", false);
                Force(block, "automatic", false);
                Force(block, "use-single-button", true);
                return Scaled(block, bus, consumed, "boost", null, ScaledSink.Slider(thruster.ThrustSlider, false));
            }
            SteeringThrusterBehaviour steeringThruster = block as SteeringThrusterBehaviour;
            if (steeringThruster != null)
            {
                Force(block, "toggle-mode", false);
                Action<float> scale = ScaledSink.Slider(steeringThruster.ThrustSlider, false);
                if (steeringThruster.brakeOnly)
                {
                    return Scaled(block, bus, consumed, "brake", null, scale);
                }
                return Scaled(block, bus, consumed, "right", "left", scale);
            }
            InertialSteeringBehaviour inertial = block as InertialSteeringBehaviour;
            if (inertial != null)
            {
                Force(block, "toggle-mode", false);
                return Scaled(block, bus, consumed, "right", "left", ScaledSink.Slider(inertial.SpeedSlider, false));
            }
            KineticDamperBehaviour damper = block as KineticDamperBehaviour;
            if (damper != null)
            {
                Force(block, "toggle-mode", false);
                return Scaled(block, bus, consumed, "left", null, ScaledSink.Slider(damper.ThrustSlider, false));
            }
            FuelPumpBehaviour pump = block as FuelPumpBehaviour;
            if (pump != null)
            {
                Force(block, "toggle-mode", false);
                return Scaled(block, bus, consumed, "pump", null, ScaledSink.Slider(pump.PowerSlider, true));
            }
            SpringCode spring = block as SpringCode;
            if (spring != null)
            {
                if (spring.winchMode)
                {
                    return Scaled(block, bus, consumed, "contract", "unwind", ScaledSink.Slider(spring.SpeedSlider, false));
                }
                Force(block, "toggle", false);
                float power = spring.springPower;
                return Scaled(block, bus, consumed, "contract", null, f => spring.springPower = power * f);
            }
            SailBlock sail = block as SailBlock;
            if (sail != null)
            {
                Force(block, "hold-mode", false);
                return Scaled(block, bus, consumed, "UnFurl", "Furl", ScaledSink.Slider(sail.SpeedSlider, false));
            }
            CogMotorController oldMotor = block as CogMotorController;
            if (oldMotor != null)
            {
                Force(block, "toggle-mode", false);
                Force(block, "automatic", false);
                return Scaled(block, bus, consumed, "forward", "backward", ScaledSink.Slider(oldMotor.SpeedSlider, false));
            }
            return null;
        }

        private static AnalogSink Scaled(BlockBehaviour block, AnalogBus bus, List<MKey> consumed, string positiveKey, string negativeKey, Action<float> scale)
        {
            KeyChannel positive = SteeringSink.Channel(block, positiveKey, bus);
            KeyChannel negative = negativeKey != null ? SteeringSink.Channel(block, negativeKey, bus) : null;
            if (positive == null && negative == null)
            {
                return null;
            }
            Consume(block, consumed, positiveKey, negativeKey);
            return new ScaledSink(block, positive, negative, scale);
        }

        private static void Force(BlockBehaviour block, string key, bool value)
        {
            Mappers.ForceToggle(block, key, value);
        }

        private static void Consume(BlockBehaviour block, List<MKey> consumed, params string[] keys)
        {
            for (int i = 0; i < keys.Length; i++)
            {
                if (keys[i] == null)
                {
                    continue;
                }
                MKey key = Mappers.Key(block, keys[i]);
                if (key != null && !consumed.Contains(key))
                {
                    consumed.Add(key);
                }
            }
        }
    }
}
