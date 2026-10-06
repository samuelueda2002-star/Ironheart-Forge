using System;
using UnityEngine;

namespace MasterSmith
{
    public enum ForgingCoreState
    {
        Smelting,
        Hammering,
        Cooling,
        Reheating
    }

    public enum ForgingStrikeResult
    {
        Perfect,
        Good,
        Weak,
        ColdStrike,
        Unavailable
    }

    [Serializable]
    public struct ForgeTemperatureRange
    {
        public float Min;
        public float Max;

        public bool Contains(float temperature)
        {
            return temperature >= Min && temperature <= Max;
        }
    }

    [Serializable]
    public sealed class ForgingCoreSettings
    {
        public float AmbientTemp = 20f;
        public float MaxTemp = 1150f;
        public float MinWorkableTemp = 650f;
        public ForgeTemperatureRange IdealTempRange = new ForgeTemperatureRange { Min = 800f, Max = 900f };
        public float BurnTemp = 1050f;
        public float CoolingNearAmbient = 3f;
        public float CoolingWhiteHot = 68f;
        public float CoolingExponent = 2.2f;
        public float BaseHeatGain = 300f;
        public float BurnGracePeriod = 1.1f;
        public float BurnDamagePerSecond = 18f;
        public float ProgressPerHit = 0.24f;
        public float ColdCrackDamage = 18f;
        public float HeatLostPerStrike = 34f;
        public float CoolingBeatDuration = 0.22f;
    }

    public readonly struct ForgingStrikeOutcome
    {
        public ForgingStrikeOutcome(ForgingStrikeResult result, float progressDelta, float integrityDelta)
        {
            Result = result;
            ProgressDelta = progressDelta;
            IntegrityDelta = integrityDelta;
        }

        public ForgingStrikeResult Result { get; }
        public float ProgressDelta { get; }
        public float IntegrityDelta { get; }
    }

    public sealed class ForgingCoreStateMachine
    {
        private readonly ForgingCoreSettings settings;
        private float coolingBeatRemaining;
        private float burnExposure;

        public ForgingCoreStateMachine(ForgingCoreSettings settings = null)
        {
            this.settings = settings ?? new ForgingCoreSettings();
            Reset();
        }

        public ForgingCoreState State { get; private set; }
        public float CurrentTemp { get; private set; }
        public float MaxTemp => settings.MaxTemp;
        public float MinWorkableTemp => settings.MinWorkableTemp;
        public ForgeTemperatureRange IdealTempRange => settings.IdealTempRange;
        public float ForgingProgress { get; private set; }
        public float IronIntegrity { get; private set; }
        public float SmeltingProgress { get; private set; }
        public float SlagContent { get; private set; }
        public float MetalQuality { get; private set; }
        public bool IsForgingComplete => ForgingProgress >= 1f;
        public bool HasFailed => IronIntegrity <= 0f;

        public event Action<ForgingCoreState> StateChanged;

        public void Reset()
        {
            CurrentTemp = settings.AmbientTemp;
            ForgingProgress = 0f;
            IronIntegrity = 100f;
            SmeltingProgress = 0f;
            SlagContent = 1f;
            MetalQuality = 0.5f;
            burnExposure = 0f;
            coolingBeatRemaining = 0f;
            State = ForgingCoreState.Smelting;
        }

        public void AdvanceSmelting(float normalizedAmount)
        {
            if (State != ForgingCoreState.Smelting || normalizedAmount <= 0f)
            {
                return;
            }

            SmeltingProgress = Mathf.Clamp01(SmeltingProgress + normalizedAmount);
            SlagContent = Mathf.Clamp01(SlagContent - normalizedAmount * 0.9f);

            if (SmeltingProgress >= 1f)
            {
                TransitionTo(ForgingCoreState.Reheating);
            }
        }

        public void BeginReheating()
        {
            if (!IsForgingComplete)
            {
                TransitionTo(ForgingCoreState.Reheating);
            }
        }

        public void TickReheating(float deltaTime, float bellowsIntensity, float fuelQuality)
        {
            if (State != ForgingCoreState.Reheating || deltaTime <= 0f)
            {
                return;
            }

            float normalizedHeat = Mathf.InverseLerp(settings.AmbientTemp, settings.MaxTemp, CurrentTemp);
            float bellowsMultiplier = Mathf.Lerp(0f, 1.55f, Mathf.Clamp01(bellowsIntensity));
            float saturationMultiplier = Mathf.Lerp(1f, 0.32f, normalizedHeat);
            float heatGain = settings.BaseHeatGain * Mathf.Clamp(fuelQuality, 0.25f, 1.5f) * bellowsMultiplier * saturationMultiplier;
            CurrentTemp = Mathf.Min(settings.MaxTemp, CurrentTemp + heatGain * deltaTime);
            UpdateBurning(deltaTime);
        }

        public bool TryReturnToHammering()
        {
            if (State != ForgingCoreState.Reheating || CurrentTemp < settings.MinWorkableTemp || HasFailed)
            {
                return false;
            }

            TransitionTo(ForgingCoreState.Hammering);
            return true;
        }

        public void TickHammering(float deltaTime)
        {
            if ((State != ForgingCoreState.Hammering && State != ForgingCoreState.Cooling) || deltaTime <= 0f)
            {
                return;
            }

            ApplyCooling(deltaTime);

            if (CurrentTemp < settings.MinWorkableTemp)
            {
                TransitionTo(ForgingCoreState.Reheating);
                return;
            }

            if (State == ForgingCoreState.Cooling)
            {
                coolingBeatRemaining -= deltaTime;
                if (coolingBeatRemaining <= 0f)
                {
                    TransitionTo(ForgingCoreState.Hammering);
                }
            }
        }

        public ForgingStrikeOutcome Strike(float timingAccuracy, float aimAccuracy, float force)
        {
            if (State != ForgingCoreState.Hammering || IsForgingComplete || HasFailed)
            {
                return new ForgingStrikeOutcome(ForgingStrikeResult.Unavailable, 0f, 0f);
            }

            timingAccuracy = Mathf.Clamp01(timingAccuracy);
            aimAccuracy = Mathf.Clamp01(aimAccuracy);
            force = Mathf.Clamp01(force);
            float precision = Mathf.Sqrt(timingAccuracy * aimAccuracy);

            if (CurrentTemp < settings.MinWorkableTemp)
            {
                float before = IronIntegrity;
                float damage = settings.ColdCrackDamage * Mathf.Lerp(1.2f, 0.75f, precision) * Mathf.Lerp(0.5f, 1f, force);
                IronIntegrity = Mathf.Max(0f, IronIntegrity - damage);
                TransitionTo(ForgingCoreState.Reheating);
                return new ForgingStrikeOutcome(ForgingStrikeResult.ColdStrike, 0f, IronIntegrity - before);
            }

            bool idealTemperature = settings.IdealTempRange.Contains(CurrentTemp);
            float temperatureEfficiency;

            if (idealTemperature)
            {
                temperatureEfficiency = 1f;
            }
            else if (CurrentTemp < settings.IdealTempRange.Min)
            {
                temperatureEfficiency = Mathf.Lerp(
                    0.35f,
                    0.8f,
                    Mathf.InverseLerp(settings.MinWorkableTemp, settings.IdealTempRange.Min, CurrentTemp));
            }
            else
            {
                temperatureEfficiency = Mathf.Lerp(
                    0.8f,
                    0.45f,
                    Mathf.InverseLerp(settings.IdealTempRange.Max, settings.MaxTemp, CurrentTemp));
            }

            float previousProgress = ForgingProgress;
            float previousIntegrity = IronIntegrity;
            float progressGain = settings.ProgressPerHit
                * Mathf.Lerp(0.4f, 1f, precision)
                * Mathf.Lerp(0.55f, 1f, force)
                * temperatureEfficiency;

            ForgingProgress = Mathf.Clamp01(ForgingProgress + progressGain);
            ForgingStrikeResult result;

            if (idealTemperature && precision >= 0.84f)
            {
                MetalQuality = Mathf.Clamp01(MetalQuality + 0.04f);
                result = ForgingStrikeResult.Perfect;
            }
            else if (precision >= 0.55f)
            {
                MetalQuality = Mathf.Clamp01(MetalQuality + 0.012f);
                result = ForgingStrikeResult.Good;
            }
            else
            {
                IronIntegrity = Mathf.Max(0f, IronIntegrity - 3f);
                result = ForgingStrikeResult.Weak;
            }

            CurrentTemp = Mathf.Max(settings.AmbientTemp, CurrentTemp - settings.HeatLostPerStrike * Mathf.Max(0.35f, force));

            if (!IsForgingComplete && !HasFailed)
            {
                coolingBeatRemaining = settings.CoolingBeatDuration;
                TransitionTo(ForgingCoreState.Cooling);
            }

            return new ForgingStrikeOutcome(
                result,
                ForgingProgress - previousProgress,
                IronIntegrity - previousIntegrity);
        }

        private void ApplyCooling(float deltaTime)
        {
            float normalizedHeat = Mathf.InverseLerp(settings.AmbientTemp, settings.MaxTemp, CurrentTemp);
            float nonlinearHeat = Mathf.Pow(normalizedHeat, settings.CoolingExponent);
            float lossPerSecond = Mathf.Lerp(settings.CoolingNearAmbient, settings.CoolingWhiteHot, nonlinearHeat);
            CurrentTemp = Mathf.Max(settings.AmbientTemp, CurrentTemp - lossPerSecond * deltaTime);
        }

        private void UpdateBurning(float deltaTime)
        {
            if (CurrentTemp >= settings.BurnTemp)
            {
                burnExposure += deltaTime;
                if (burnExposure >= settings.BurnGracePeriod)
                {
                    IronIntegrity = Mathf.Max(0f, IronIntegrity - settings.BurnDamagePerSecond * deltaTime);
                    MetalQuality = Mathf.Max(0f, MetalQuality - 0.04f * deltaTime);
                }
            }
            else
            {
                burnExposure = Mathf.Max(0f, burnExposure - deltaTime * 2f);
            }
        }

        private void TransitionTo(ForgingCoreState next)
        {
            if (State == next)
            {
                return;
            }

            State = next;
            StateChanged?.Invoke(next);
        }
    }
}
