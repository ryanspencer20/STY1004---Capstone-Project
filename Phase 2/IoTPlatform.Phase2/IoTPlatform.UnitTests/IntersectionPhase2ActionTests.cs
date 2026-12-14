using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using IoTPlatform.Application;
using IoTPlatform.Domain;

namespace IoTPlatform.UnitTests
{
    [TestClass]
    public class IntersectionPhase2ActionTests
    {
        // Change default test units/values in one place here
        private const string DefaultLocationSerial = "INT-001";
        private const string DefaultLocationName = "Elm St & Elgin St";
        private const double DefaultLatitude = 46.4917;
        private const double DefaultLongitude = -80.9930;

        private static IntersectionLocation CreateSampleLocation(string serial = DefaultLocationSerial)
        {
            return IntersectionLocation.Register(
                SerialNumber.Parse(serial),
                DefaultLocationName,
                DefaultLatitude,
                DefaultLongitude);
        }

        private static SignalRule CreateSampleRule(
            string locationSerial = DefaultLocationSerial,
            Approach approach = Approach.NorthSouth,
            int minGreen = 10,
            int maxGreen = 60,
            int yellow = 4,
            int advancedGreen = 8,
            int threshold = 15,
            bool isEnabled = true)
        {
            return SignalRule.Create(
                SerialNumber.Parse(locationSerial),
                approach,
                minGreen,
                maxGreen,
                yellow,
                advancedGreen,
                threshold,
                isEnabled);
        }

        private static IntersectionActions CreateActions(
            SpyLocationRepository? locationRepo = null,
            SpySignalRuleRepository? ruleRepo = null,
            SpyDeviceRepository? deviceRepo = null,
            SpyTelemetryRepository? telemetryRepo = null)
        {
            return new IntersectionActions(
                deviceRepo ?? new SpyDeviceRepository(),
                telemetryRepo ?? new SpyTelemetryRepository(),
                locationRepo ?? new SpyLocationRepository(),
                ruleRepo ?? new SpySignalRuleRepository());
        }

        [TestMethod]
        public void ExecuteRegisterLocation_ValidInputs_SavesInMemoryOnly()
        {
            // Arrange
            var locationRepo = new SpyLocationRepository();
            var actions = CreateActions(locationRepo: locationRepo);
            var serial = SerialNumber.Parse(DefaultLocationSerial);

            // Act
            actions.ExecuteRegisterLocation(serial, DefaultLocationName, DefaultLatitude, DefaultLongitude);

            // Assert
            Assert.IsNotNull(locationRepo.SavedLocation);
            Assert.AreEqual(serial, locationRepo.SavedLocation!.LocationSerial);
            Assert.AreEqual(DefaultLocationName, locationRepo.SavedLocation!.LocationName);
        }

        [TestMethod]
        public void GetLocationBySerialNumber_NotFound_ThrowsInvalidOperationException()
        {
            // Arrange
            var actions = CreateActions();
            var serial = SerialNumber.Parse(DefaultLocationSerial);

            // Act
            Action act = () => actions.GetLocationBySerialNumber(serial);

            // Assert
            Assert.ThrowsExactly<InvalidOperationException>(act);
        }

        [TestMethod]
        [DataRow("INT-001", Approach.NorthSouth)]
        [DataRow("INT-002", Approach.EastWest)]
        public void GetRule_MatchingLocationAndApproach_ReturnsExpectedRule(string targetSerial, Approach targetApproach)
        {
            // Arrange
            var matchingRule = CreateSampleRule(locationSerial: targetSerial, approach: targetApproach, threshold: 25);
            var otherRule = CreateSampleRule(locationSerial: "INT-999", approach: Approach.NorthSouth, threshold: 5);
            var ruleRepo = new SpySignalRuleRepository { Rules = new List<SignalRule> { otherRule, matchingRule } };
            var actions = CreateActions(ruleRepo: ruleRepo);

            // Act
            var result = actions.GetRule(SerialNumber.Parse(targetSerial), targetApproach);

            // Assert
            Assert.AreSame(matchingRule, result);
        }

        [TestMethod]
        public void GetRule_WrongApproachForExistingLocation_ThrowsInvalidOperationException()
        {
            // Arrange
            var existingRule = CreateSampleRule(locationSerial: DefaultLocationSerial, approach: Approach.NorthSouth);
            var ruleRepo = new SpySignalRuleRepository { Rules = new List<SignalRule> { existingRule } };
            var actions = CreateActions(ruleRepo: ruleRepo);

            // Act
            Action act = () => actions.GetRule(SerialNumber.Parse(DefaultLocationSerial), Approach.EastWest);

            // Assert
            Assert.ThrowsExactly<InvalidOperationException>(act);
        }

        [TestMethod]
        [DataRow(15, 14, true, false)]  // Below threshold -> false
        [DataRow(15, 15, true, true)]   // At threshold -> true
        [DataRow(15, 25, true, true)]   // Above threshold -> true
        [DataRow(15, 25, false, false)] // Above threshold but disabled -> false
        public void EvaluateOverride_VariousCountsAndEnabledStates_ReturnsExpectedDecision(
            int threshold,
            int vehicleCount,
            bool isEnabled,
            bool expectedOverride)
        {
            // Arrange
            var rule = CreateSampleRule(threshold: threshold, isEnabled: isEnabled);
            var ruleRepo = new SpySignalRuleRepository { Rules = new List<SignalRule> { rule } };
            var actions = CreateActions(ruleRepo: ruleRepo);

            // Act
            var result = actions.EvaluateOverride(SerialNumber.Parse(DefaultLocationSerial), Approach.NorthSouth, vehicleCount);

            // Assert
            Assert.AreEqual(expectedOverride, result);
        }

        [TestMethod]
        public void ExecuteUpdateRule_LocationExists_AppliesUpdatedRuleToRepository()
        {
            // Arrange
            var location = CreateSampleLocation();
            var locationRepo = new SpyLocationRepository { LocationToReturn = location };
            var ruleRepo = new SpySignalRuleRepository();
            var actions = CreateActions(locationRepo: locationRepo, ruleRepo: ruleRepo);

            // Act
            var updated = actions.ExecuteUpdateRule(
                SerialNumber.Parse(DefaultLocationSerial),
                Approach.NorthSouth,
                minGreen: 12,
                maxGreen: 45,
                yellow: 4,
                advancedGreen: 6,
                threshold: 20,
                isEnabled: true);

            // Assert
            Assert.IsNotNull(ruleRepo.AppliedRule);
            Assert.AreEqual(20, updated.CountOverrideThreshold);
            Assert.AreEqual(45, ruleRepo.AppliedRule!.MaxGreenSeconds);
        }

        [TestMethod]
        public void ExecuteDeleteRule_RuleExists_RemovesRuleAndUpdatesLocationInMemory()
        {
            // Arrange
            var location = CreateSampleLocation();
            var existingRule = CreateSampleRule();
            location.AddRule(existingRule);
            var locationRepo = new SpyLocationRepository { LocationToReturn = location };
            var actions = CreateActions(locationRepo: locationRepo);

            // Act
            actions.ExecuteDeleteRule(SerialNumber.Parse(DefaultLocationSerial), Approach.NorthSouth);

            // Assert
            Assert.AreSame(location, locationRepo.UpdatedLocation);
        }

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
            public IntersectionLocation? LocationToReturn { get; set; }
            public IntersectionLocation? SavedLocation { get; private set; }
            public IntersectionLocation? UpdatedLocation { get; private set; }

            public IReadOnlyList<IntersectionLocation> GetAllLocations()
            {
                throw new NotImplementedException();
            }

            public IntersectionLocation? GetLocationBySerial(SerialNumber serial) => LocationToReturn;
            public void SaveLocation(IntersectionLocation location) => SavedLocation = location;
            public void UpdateLocation(IntersectionLocation location) => UpdatedLocation = location;
        }

        private sealed class SpySignalRuleRepository : ISignalRuleRepository
        {
            public List<SignalRule> Rules { get; set; } = new();
            public SignalRule? AppliedRule { get; private set; }

            public IReadOnlyList<SignalRule> GetAll() => Rules;
            public void Apply(IntersectionLocation location, SignalRule rule) => AppliedRule = rule;
            public void Add(SignalRule rule) => Rules.Add(rule);
        }
    }
}