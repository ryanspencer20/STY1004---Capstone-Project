using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using IoTPlatform.Application;
using IoTPlatform.Domain;

namespace IoTPlatform.UnitTests
{
    [TestClass]
    public class SignalRuleNextStateTests
    {
        // Change default rule timings in one place here
        private const string DefaultLocationSerial = "INT-001";
        private const Approach DefaultApproach = Approach.NorthSouth;
        private const int DefaultMinGreen = 10;
        private const int DefaultMaxGreen = 60;
        private const int DefaultYellow = 4;
        private const int DefaultAdvancedGreen = 8;
        private const int DefaultThreshold = 15;

        private static SignalRule CreateSampleRule(bool isEnabled = true)
        {
            return SignalRule.Create(
                SerialNumber.Parse(DefaultLocationSerial),
                DefaultApproach,
                DefaultMinGreen,
                DefaultMaxGreen,
                DefaultYellow,
                DefaultAdvancedGreen,
                DefaultThreshold,
                isEnabled);
        }

        [TestMethod]
        [DataRow(VehicleSignalState.AdvancedGreen, 7, VehicleSignalState.AdvancedGreen)] // Below AdvancedGreenSeconds (8) -> stays
        [DataRow(VehicleSignalState.AdvancedGreen, 8, VehicleSignalState.Green)]         // At AdvancedGreenSeconds (8) -> transitions to Green
        [DataRow(VehicleSignalState.Green, 59, VehicleSignalState.Green)]                // Below MaxGreenSeconds (60) -> stays
        [DataRow(VehicleSignalState.Green, 60, VehicleSignalState.Yellow)]               // At MaxGreenSeconds (60) -> transitions to Yellow
        [DataRow(VehicleSignalState.Yellow, 3, VehicleSignalState.Yellow)]               // Below YellowSeconds (4) -> stays
        [DataRow(VehicleSignalState.Yellow, 4, VehicleSignalState.Red)]                  // At YellowSeconds (4) -> transitions to Red
        [DataRow(VehicleSignalState.Red, 30, VehicleSignalState.Red)]                    // Red never auto-advances via NextState
        public void NextState_EnabledRule_TransitionsAtConfiguredThresholds(
            VehicleSignalState currentState,
            int elapsedSeconds,
            VehicleSignalState expectedNextState)
        {
            // Arrange
            var rule = CreateSampleRule(isEnabled: true);

            // Act
            var result = rule.NextState(currentState, elapsedSeconds);

            // Assert
            Assert.AreEqual(expectedNextState, result);
        }

        [TestMethod]
        [DataRow(VehicleSignalState.AdvancedGreen, 20)]
        [DataRow(VehicleSignalState.Green, 120)]
        [DataRow(VehicleSignalState.Yellow, 10)]
        public void NextState_DisabledRule_AlwaysReturnsCurrentState(
            VehicleSignalState currentState,
            int elapsedSeconds)
        {
            // Arrange
            var rule = CreateSampleRule(isEnabled: false);

            // Act
            var result = rule.NextState(currentState, elapsedSeconds);

            // Assert
            Assert.AreEqual(currentState, result);
        }

        [TestMethod]
        [DataRow(-1)]
        [DataRow(-15)]
        public void NextState_NegativeElapsedSeconds_ThrowsArgumentException(int negativeElapsed)
        {
            // Arrange
            var rule = CreateSampleRule(isEnabled: true);

            // Act
            Action act = () => rule.NextState(VehicleSignalState.Green, negativeElapsed);

            // Assert
            Assert.ThrowsExactly<ArgumentException>(act);
        }

        [TestMethod]
        [DataRow(VehicleSignalState.Green, 60, VehicleSignalState.Yellow)]
        [DataRow(VehicleSignalState.Yellow, 4, VehicleSignalState.Red)]
        public void EvaluateNextState_ViaIntersectionActions_ReturnsExpectedState(
            VehicleSignalState currentState,
            int elapsedSeconds,
            VehicleSignalState expectedState)
        {
            // Arrange
            var rule = CreateSampleRule(isEnabled: true);
            var ruleRepo = new SpySignalRuleRepository { Rules = new List<SignalRule> { rule } };
            var actions = new IntersectionActions(
                new SpyDeviceRepository(),
                new SpyTelemetryRepository(),
                new SpyLocationRepository(),
                ruleRepo);

            // Act
            var result = actions.EvaluateNextState(
                SerialNumber.Parse(DefaultLocationSerial),
                DefaultApproach,
                currentState,
                elapsedSeconds);

            // Assert
            Assert.AreEqual(expectedState, result);
        }

        // --- In-memory test doubles (zero database access) ---

        private sealed class SpyDeviceRepository : IIntersectionDeviceRepository
        {
            public IReadOnlyList<IntersectionDevice> GetAllDevices()
            {
                throw new NotImplementedException();
            }

            public IntersectionDevice? GetDeviceBySerial(SerialNumber serial) => null;
            public void SaveDevice(IntersectionDevice device) { }
            public void UpdateDevice(IntersectionDevice device) { }
        }

        private sealed class SpyTelemetryRepository : ITrafficTelemetryRepository
        {
            public TrafficTelemetry? GetLastTelemetryByDevice(SerialNumber device) => null;
            public TrafficTelemetry? GetTelemetryByTelemetryId(string telemetryId) => null;
            public TrafficTelemetry SaveTelemetry(TrafficTelemetry telemetry) => telemetry;
        }

        private sealed class SpyLocationRepository : IIntersectionLocationRepository
        {
            public IReadOnlyList<IntersectionLocation> GetAllLocations()
            {
                throw new NotImplementedException();
            }

            public IntersectionLocation? GetLocationBySerial(SerialNumber serial) => null;
            public void SaveLocation(IntersectionLocation location) { }
            public void UpdateLocation(IntersectionLocation location) { }
        }

        private sealed class SpySignalRuleRepository : ISignalRuleRepository
        {
            public List<SignalRule> Rules { get; set; } = new();
            public IReadOnlyList<SignalRule> GetAll() => Rules;
            public void Apply(IntersectionLocation location, SignalRule rule) { }
            public void Add(SignalRule rule) => Rules.Add(rule);
        }
    }
}