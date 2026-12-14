using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using IoTPlatform.Api.Controllers;
using IoTPlatform.Application;
using IoTPlatform.Domain;

namespace IoTPlatform.UnitTests
{
    [TestClass]
    public class SignalRulesControllerTests
    {
        // Change default test units/values in one place here
        private const string DefaultLocationSerial = "INT-001";
        private const string DefaultLocationName = "Elm St & Elgin St";
        private const Approach DefaultApproach = Approach.NorthSouth;

        private static IntersectionLocation CreateSampleLocation(string serial = DefaultLocationSerial)
        {
            return IntersectionLocation.Register(
                SerialNumber.Parse(serial),
                DefaultLocationName,
                46.4917,
                -80.9930);
        }

        private static SignalRule CreateSampleRule(
            string serial = DefaultLocationSerial,
            Approach approach = DefaultApproach,
            int minGreen = 10,
            int maxGreen = 60,
            int yellow = 4,
            int advancedGreen = 8,
            int threshold = 15,
            bool isEnabled = true)
        {
            return SignalRule.Create(
                SerialNumber.Parse(serial),
                approach,
                minGreen,
                maxGreen,
                yellow,
                advancedGreen,
                threshold,
                isEnabled);
        }

        private static SignalRulesController CreateController(
            SpyLocationRepository? locationRepo = null,
            SpySignalRuleRepository? ruleRepo = null)
        {
            var actions = new IntersectionActions(
                new SpyDeviceRepository(),
                new SpyTelemetryRepository(),
                locationRepo ?? new SpyLocationRepository(),
                ruleRepo ?? new SpySignalRuleRepository());

            return new SignalRulesController(actions);
        }

        [TestMethod]
        [DataRow("INT-001", Approach.NorthSouth, 10, 60, 4, 8, 15, true)]
        [DataRow("INT-002", Approach.EastWest, 12, 50, 3, 6, 25, false)]
        public void CreateSignalRule_ValidRequest_Returns201Created(
            string serial,
            Approach approach,
            int minGreen,
            int maxGreen,
            int yellow,
            int advancedGreen,
            int threshold,
            bool isEnabled)
        {
            // Arrange
            var location = CreateSampleLocation(serial);
            var locationRepo = new SpyLocationRepository { LocationToReturn = location };
            var controller = CreateController(locationRepo: locationRepo);
            var request = new RegisterSignalRuleRequest
            {
                LocationSerial = serial,
                Approach = approach,
                MinGreenSeconds = minGreen,
                MaxGreenSeconds = maxGreen,
                YellowSeconds = yellow,
                AdvancedGreenSeconds = advancedGreen,
                CountOverrideThreshold = threshold,
                IsEnabled = isEnabled
            };

            // Act
            var result = controller.CreateSignalRule(request);

            // Assert
            Assert.IsInstanceOfType<CreatedAtActionResult>(result);
            var created = (CreatedAtActionResult)result;
            Assert.AreEqual(nameof(SignalRulesController.GetSignalRule), created.ActionName);
            Assert.AreSame(location, locationRepo.UpdatedLocation);
        }

        [TestMethod]
        [DataRow("INVALID", 10, 60)] // Bad serial
        [DataRow("INT-001", 0, 60)]  // Zero min green
        [DataRow("INT-001", 60, 10)] // Min green > max green
        public void CreateSignalRule_InvalidInput_Returns400BadRequest(string serial, int minGreen, int maxGreen)
        {
            // Arrange
            var location = CreateSampleLocation();
            var locationRepo = new SpyLocationRepository { LocationToReturn = location };
            var controller = CreateController(locationRepo: locationRepo);
            var request = new RegisterSignalRuleRequest
            {
                LocationSerial = serial,
                Approach = DefaultApproach,
                MinGreenSeconds = minGreen,
                MaxGreenSeconds = maxGreen,
                YellowSeconds = 4,
                AdvancedGreenSeconds = 8,
                CountOverrideThreshold = 15,
                IsEnabled = true
            };

            // Act
            var result = controller.CreateSignalRule(request);

            // Assert
            Assert.IsInstanceOfType<BadRequestObjectResult>(result);
        }

        [TestMethod]
        public void CreateSignalRule_MissingLocation_Returns404NotFound()
        {
            // Arrange
            var controller = CreateController(); // LocationToReturn left null
            var request = new RegisterSignalRuleRequest
            {
                LocationSerial = DefaultLocationSerial,
                Approach = DefaultApproach,
                MinGreenSeconds = 10,
                MaxGreenSeconds = 60,
                YellowSeconds = 4,
                AdvancedGreenSeconds = 8,
                CountOverrideThreshold = 15,
                IsEnabled = true
            };

            // Act
            var result = controller.CreateSignalRule(request);

            // Assert
            Assert.IsInstanceOfType<NotFoundObjectResult>(result);
        }

        [TestMethod]
        public void CreateSignalRule_DuplicateApproachRule_Returns409Conflict()
        {
            // Arrange
            var location = CreateSampleLocation();
            location.AddRule(CreateSampleRule());
            var locationRepo = new SpyLocationRepository { LocationToReturn = location };
            var controller = CreateController(locationRepo: locationRepo);
            var request = new RegisterSignalRuleRequest
            {
                LocationSerial = DefaultLocationSerial,
                Approach = DefaultApproach,
                MinGreenSeconds = 10,
                MaxGreenSeconds = 60,
                YellowSeconds = 4,
                AdvancedGreenSeconds = 8,
                CountOverrideThreshold = 15,
                IsEnabled = true
            };

            // Act
            var result = controller.CreateSignalRule(request);

            // Assert
            Assert.IsInstanceOfType<ConflictObjectResult>(result);
        }

        [TestMethod]
        public void GetSignalRule_Found_Returns200OkWithMatchingValues()
        {
            // Arrange
            var rule = CreateSampleRule(threshold: 22);
            var ruleRepo = new SpySignalRuleRepository { Rules = new List<SignalRule> { rule } };
            var controller = CreateController(ruleRepo: ruleRepo);

            // Act
            var result = controller.GetSignalRule(DefaultLocationSerial, DefaultApproach);

            // Assert
            Assert.IsInstanceOfType<OkObjectResult>(result);
            var okResult = (OkObjectResult)result;
            var body = (SignalRuleResponse)okResult.Value!;
            Assert.AreEqual(DefaultLocationSerial, body.LocationSerial);
            Assert.AreEqual(DefaultApproach, body.Approach);
            Assert.AreEqual(22, body.CountOverrideThreshold);
        }

        [TestMethod]
        public void GetSignalRule_NotFound_Returns404NotFound()
        {
            // Arrange
            var controller = CreateController();

            // Act
            var result = controller.GetSignalRule(DefaultLocationSerial, DefaultApproach);

            // Assert
            Assert.IsInstanceOfType<NotFoundResult>(result);
        }

        [TestMethod]
        [DataRow(15, 20, true)]  // Above threshold -> true
        [DataRow(15, 10, false)] // Below threshold -> false
        public void DecideSignal_ValidRequest_Returns200OkWithDecision(
            int threshold,
            int vehicleCount,
            bool expectedOverride)
        {
            // Arrange
            var rule = CreateSampleRule(threshold: threshold, isEnabled: true);
            var ruleRepo = new SpySignalRuleRepository { Rules = new List<SignalRule> { rule } };
            var controller = CreateController(ruleRepo: ruleRepo);
            var request = new DecisionRequest
            {
                VehicleCount = vehicleCount,
                CurrentState = VehicleSignalState.Green,
                ElapsedSeconds = 5
            };

            // Act
            var result = controller.DecideSignal(DefaultLocationSerial, DefaultApproach, request);

            // Assert
            Assert.IsInstanceOfType<OkObjectResult>(result);
            var okResult = (OkObjectResult)result;
            var body = (DecisionResponse)okResult.Value!;
            Assert.AreEqual(expectedOverride, body.ShouldOverride);
        }

        [TestMethod]
        public void UpdateSignalRule_Found_Returns200OkWithUpdatedRule()
        {
            // Arrange
            var location = CreateSampleLocation();
            var locationRepo = new SpyLocationRepository { LocationToReturn = location };
            var ruleRepo = new SpySignalRuleRepository();
            var controller = CreateController(locationRepo: locationRepo, ruleRepo: ruleRepo);
            var request = new UpdateSignalRuleRequest
            {
                MinGreenSeconds = 15,
                MaxGreenSeconds = 75,
                YellowSeconds = 5,
                AdvancedGreenSeconds = 10,
                CountOverrideThreshold = 30,
                IsEnabled = true
            };

            // Act
            var result = controller.UpdateSignalRule(DefaultLocationSerial, DefaultApproach, request);

            // Assert
            Assert.IsInstanceOfType<OkObjectResult>(result);
            var body = (SignalRuleResponse)((OkObjectResult)result).Value!;
            Assert.AreEqual(75, body.MaxGreenSeconds);
            Assert.AreEqual(30, body.CountOverrideThreshold);
        }

        [TestMethod]
        public void DeleteSignalRule_Found_Returns204NoContent()
        {
            // Arrange
            var location = CreateSampleLocation();
            location.AddRule(CreateSampleRule());
            var locationRepo = new SpyLocationRepository { LocationToReturn = location };
            var controller = CreateController(locationRepo: locationRepo);

            // Act
            var result = controller.DeleteSignalRule(DefaultLocationSerial, DefaultApproach);

            // Assert
            Assert.IsInstanceOfType<NoContentResult>(result);
            Assert.AreSame(location, locationRepo.UpdatedLocation);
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
            public IReadOnlyList<SignalRule> GetAll() => Rules;
            public void Apply(IntersectionLocation location, SignalRule rule) { }
            public void Add(SignalRule rule) => Rules.Add(rule);
        }
    }
}