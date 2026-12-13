using AnalogLink.Sources;

namespace AnalogLink.Core
{
    /// <summary>Which vanilla blocks can output analog values, and how.</summary>
    internal static class SourceKinds
    {
        public static bool TryGetRange(BlockBehaviour block, out Range range)
        {
            range = Range.None;
            if (block is AltimeterBlock)
            {
                range = Range.Of(0f, 50f, 0f, 500f, "m");
                return true;
            }
            if (block is SpeedometerBlock)
            {
                range = Range.Of(0f, 30f, 0f, 250f, string.Empty);
                return true;
            }
            if (block is RopeMeasure)
            {
                range = Range.Of(0f, 10f, 0f, 50f, string.Empty);
                return true;
            }
            return block is AnglometerBlock || block is SensorBlock || block is TimerBlock
                || block is FuelMeterBehaviour || block is LogicGate;
        }

        /// <summary>The block's emulate key (where the analog value goes).</summary>
        public static MKey EmulateKey(BlockBehaviour block)
        {
            return Mappers.Key(block, "emulate");
        }

        public static AnalogSource Create(BlockBehaviour block, int[] outputs)
        {
            AltimeterBlock altimeter = block as AltimeterBlock;
            if (altimeter != null)
            {
                return new AltimeterSource(altimeter, outputs);
            }
            SpeedometerBlock speedometer = block as SpeedometerBlock;
            if (speedometer != null)
            {
                return new SpeedometerSource(speedometer, outputs);
            }
            AnglometerBlock anglometer = block as AnglometerBlock;
            if (anglometer != null)
            {
                return new AnglometerSource(anglometer, outputs);
            }
            SensorBlock sensor = block as SensorBlock;
            if (sensor != null)
            {
                return new SensorSource(sensor, outputs);
            }
            TimerBlock timer = block as TimerBlock;
            if (timer != null)
            {
                return new TimerSource(timer, outputs);
            }
            FuelMeterBehaviour fuel = block as FuelMeterBehaviour;
            if (fuel != null)
            {
                return new FuelMeterSource(fuel, outputs);
            }
            RopeMeasure rope = block as RopeMeasure;
            if (rope != null)
            {
                return new RopeMeasureSource(rope, outputs);
            }
            LogicGate gate = block as LogicGate;
            if (gate != null)
            {
                return new GateSource(gate, outputs);
            }
            return null;
        }
    }
}
