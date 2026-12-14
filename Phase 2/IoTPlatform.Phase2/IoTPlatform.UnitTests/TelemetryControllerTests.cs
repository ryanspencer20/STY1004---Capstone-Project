using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using IoTPlatform.Api.Controllers;
using IoTPlatform.Application;
using IoTPlatform.Domain;

namespace IoTPlatform.UnitTests
{
    [TestClass]
    public class TelemetryControllerTests
    {
        // Change default test units/values in one place here
        private const string DefaultDeviceSerial = "CAM-001";
        private const string DefaultLocationSerial = "INT-001";
        private const Approach DefaultApproach = Approach.NorthSouth;
        private const int DefaultVehicleCount = 12;
        private const double DefaultSpeedKph = 55.5;

        private static IntersectionDevice CreateRegisteredDevice(string deviceSerial = DefaultDeviceSerial)
        {
            return IntersectionDevice.Register(
                SerialNumber.Parse(deviceSerial),
                SerialNumber.Parse(DefaultLocationSerial),
                "Elm St & Elgin St North Cam",
                FacingDirection.North,
                "1.0.0");
        }

        private static TelemetryController CreateController(
            SpyDeviceRepository? deviceRepo = null,
            SpyTelemetryRepository? telemetryRepo = null)
        {
            var sharedDeviceRepo = deviceRepo ?? new SpyDeviceRepository();
            var sharedTelemetryRepo = telemetryRepo ?? new SpyTelemetryRepository();

            var deviceActions = new DeviceActions(sharedDeviceRepo);
            var intersectionActions = new IntersectionActions(
                sharedDeviceRepo,
                sharedTelemetryRepo,
                new SpyLocationRepository(),
                new SpySignalRuleRepository());

            return new TelemetryController(deviceActions, intersectionActions);
        }

        [TestMethod]
        [DataRow("CAM-001", Approach.NorthSouth, 12, 55.5)]
        [DataRow("CAM-002", Approach.EastWest, 0, 80.0)]
        public void InsertTelemetry_ValidRequestForExistingDevice_Returns201Created(
            string deviceSerial,
            Approach approach,
            int vehicleCount,
            double speedKph)
        {
            // Arrange
            var device = CreateRegisteredDevice(deviceSerial);
            var deviceRepo = new SpyDeviceRepository { DeviceToReturn = device };
            var telemetryRepo = new SpyTelemetryRepository();
            var controller = CreateController(deviceRepo, telemetryRepo);
            var request = new InsertTelemetryRequest
            {
                DeviceSerial = deviceSerial,
                Approach = approach,
                VehicleCount = vehicleCount,
                SpeedKph = (decimal)speedKph
            };

            // Act
            var result = controller.InsertTelemetry(request);

            // Assert
            Assert.IsInstanceOfType<ObjectResult>(result);
            var created = (ObjectResult)result;
            Assert.AreEqual(StatusCodes.Status201Created, created.StatusCode);
            Assert.IsInstanceOfType<TelemetryResponse>(created.Value);

            var body = (TelemetryResponse)created.Value!;
            Assert.AreEqual(deviceSerial, body.DeviceSerial);
            Assert.AreEqual(approach, body.Approach);
            Assert.AreEqual(vehicleCount, body.VehicleCount);
            Assert.AreEqual((decimal)speedKph, body.SpeedKph);
            Assert.IsNotNull(telemetryRepo.SavedTelemetry);
        }

        [TestMethod]
        [DataRow("INVALID", 10, 50.0)]       // Bad serial format
        [DataRow(DefaultDeviceSerial, -1, 50.0)] // Negative vehicle count
        [DataRow(DefaultDeviceSerial, 10, 0.0)]  // Zero speed
        [DataRow(DefaultDeviceSerial, 10, -15.0)] // Negative speed
        public void InsertTelemetry_InvalidInput_Returns400BadRequest(
            string deviceSerial,
            int vehicleCount,
            double speedKph)
        {
            // Arrange
            var device = CreateRegisteredDevice();
            var deviceRepo = new SpyDeviceRepository { DeviceToReturn = device };
            var telemetryRepo = new SpyTelemetryRepository();
            var controller = CreateController(deviceRepo, telemetryRepo);
            var request = new InsertTelemetryRequest
            {
                DeviceSerial = deviceSerial,
                Approach = DefaultApproach,
                VehicleCount = vehicleCount,
                SpeedKph = (decimal)speedKph
            };

            // Act
            var result = controller.InsertTelemetry(request);

            // Assert
            Assert.IsInstanceOfType<BadRequestObjectResult>(result);
            Assert.IsNull(telemetryRepo.SavedTelemetry);
        }

        [TestMethod]
        public void InsertTelemetry_UnknownDevice_Returns404NotFound()
        {
            // Arrange
            var telemetryRepo = new SpyTelemetryRepository();
            var controller = CreateController(telemetryRepo: telemetryRepo); // DeviceToReturn left null
            var request = new InsertTelemetryRequest
            {
                DeviceSerial = DefaultDeviceSerial,
                Approach = DefaultApproach,
                VehicleCount = DefaultVehicleCount,
                SpeedKph = (decimal)DefaultSpeedKph
            };

            // Act
            var result = controller.InsertTelemetry(request);

            // Assert
            Assert.IsInstanceOfType<NotFoundResult>(result);
            Assert.IsNull(telemetryRepo.SavedTelemetry);
        }

        // --- In-memory test doubles (zero database access) ---

        private sealed class SpyDeviceRepository : IIntersectionDeviceRepository
        {
            public IntersectionDevice? DeviceToReturn { get; set; }

            public IReadOnlyList<IntersectionDevice> GetAllDevices()
            {
                throw new NotImplementedException();
            }

            public IntersectionDevice? GetDeviceBySerial(SerialNumber serial) => DeviceToReturn;
            public void SaveDevice(IntersectionDevice device) { }
            public void UpdateDevice(IntersectionDevice device) { }
        }

        private sealed class SpyTelemetryRepository : ITrafficTelemetryRepository
        {
            public TrafficTelemetry? SavedTelemetry { get; private set; }
            public TrafficTelemetry? GetLastTelemetryByDevice(SerialNumber device) => null;
            public TrafficTelemetry? GetTelemetryByTelemetryId(string telemetryId) => null;
            public TrafficTelemetry SaveTelemetry(TrafficTelemetry telemetry)
            {
                SavedTelemetry = telemetry;
                return telemetry;
            }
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
            public IReadOnlyList<SignalRule> GetAll() => Array.Empty<SignalRule>();
            public void Apply(IntersectionLocation location, SignalRule rule) { }
            public void Add(SignalRule rule) { }
        }
    }
}
