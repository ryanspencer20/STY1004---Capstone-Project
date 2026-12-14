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
    public class ViolationsControllerTests
    {
        // Change default test units/values in one place here
        private const string DefaultDeviceSerial = "CAM-001";
        private const string DefaultLocationSerial = "INT-001";
        private const string DefaultPlate = "ABCD-123";

        private static IntersectionDevice CreateRegisteredDevice(string deviceSerial = DefaultDeviceSerial)
        {
            return IntersectionDevice.Register(
                SerialNumber.Parse(deviceSerial),
                SerialNumber.Parse(DefaultLocationSerial),
                "Elm St & Elgin St North Cam",
                FacingDirection.North,
                "1.0.0");
        }

        private static ViolationsController CreateController(
            SpyDeviceRepository? deviceRepo = null,
            SpyViolationLogRepository? violationRepo = null)
        {
            var deviceActions = new DeviceActions(deviceRepo ?? new SpyDeviceRepository());
            var violationAlerts = new ViolationAlerts(violationRepo ?? new SpyViolationLogRepository());
            return new ViolationsController(deviceActions, violationAlerts);
        }

        // --- Red-Light Endpoint Tests ---

        [TestMethod]
        public void InsertRedLight_SignalIsRed_Returns201CreatedAndLogsInMemory()
        {
            // Arrange
            var deviceRepo = new SpyDeviceRepository { DeviceToReturn = CreateRegisteredDevice() };
            var violationRepo = new SpyViolationLogRepository();
            var controller = CreateController(deviceRepo, violationRepo);
            var request = new RecordViolationRequest
            {
                DeviceSerial = DefaultDeviceSerial,
                Signal = VehicleSignalState.Red,
                SpeedKph = 45m,
                Plate = DefaultPlate
            };

            // Act
            var result = controller.InsertRedLight(request);

            // Assert
            Assert.IsInstanceOfType<ObjectResult>(result);
            var created = (ObjectResult)result;
            Assert.AreEqual(StatusCodes.Status201Created, created.StatusCode);
            Assert.IsInstanceOfType<ViolationResponse>(created.Value);

            var body = (ViolationResponse)created.Value!;
            Assert.AreEqual(DefaultDeviceSerial, body.DeviceSerial);
            Assert.AreEqual(ViolationType.RedLight, body.Type);
            Assert.AreEqual(VehicleSignalState.Red, body.SignalAtTime);
            Assert.AreEqual(DefaultPlate, body.Plate);
            Assert.IsNotNull(violationRepo.SavedViolation);
        }

        [TestMethod]
        [DataRow(VehicleSignalState.Green)]
        [DataRow(VehicleSignalState.Yellow)]
        [DataRow(VehicleSignalState.AdvancedGreen)]
        public void InsertRedLight_SignalIsNotRed_Returns204NoContentWithoutSaving(VehicleSignalState nonRedSignal)
        {
            // Arrange
            var deviceRepo = new SpyDeviceRepository { DeviceToReturn = CreateRegisteredDevice() };
            var violationRepo = new SpyViolationLogRepository();
            var controller = CreateController(deviceRepo, violationRepo);
            var request = new RecordViolationRequest
            {
                DeviceSerial = DefaultDeviceSerial,
                Signal = nonRedSignal,
                SpeedKph = 40m,
                Plate = DefaultPlate
            };

            // Act
            var result = controller.InsertRedLight(request);

            // Assert
            Assert.IsInstanceOfType<NoContentResult>(result);
            Assert.IsNull(violationRepo.SavedViolation);
        }

        [TestMethod]
        [DataRow("")]
        [DataRow("INVALID")]
        public void InsertRedLight_MalformedSerial_Returns400BadRequest(string badSerial)
        {
            // Arrange
            var controller = CreateController();
            var request = new RecordViolationRequest
            {
                DeviceSerial = badSerial,
                Signal = VehicleSignalState.Red
            };

            // Act
            var result = controller.InsertRedLight(request);

            // Assert
            Assert.IsInstanceOfType<BadRequestObjectResult>(result);
        }

        [TestMethod]
        public void InsertRedLight_UnknownDevice_Returns404NotFound()
        {
            // Arrange
            var controller = CreateController(); // DeviceToReturn left null
            var request = new RecordViolationRequest
            {
                DeviceSerial = DefaultDeviceSerial,
                Signal = VehicleSignalState.Red
            };

            // Act
            var result = controller.InsertRedLight(request);

            // Assert
            Assert.IsInstanceOfType<NotFoundResult>(result);
        }

        // --- Speeding Endpoint Tests ---

        [TestMethod]
        [DataRow(71.0)]
        [DataRow(105.5)]
        public void InsertSpeeding_SpeedAboveThreshold_Returns201CreatedAndLogsInMemory(double speedKph)
        {
            // Arrange
            var deviceRepo = new SpyDeviceRepository { DeviceToReturn = CreateRegisteredDevice() };
            var violationRepo = new SpyViolationLogRepository();
            var controller = CreateController(deviceRepo, violationRepo);
            var request = new RecordViolationRequest
            {
                DeviceSerial = DefaultDeviceSerial,
                Signal = VehicleSignalState.Green,
                SpeedKph = (decimal)speedKph,
                Plate = DefaultPlate
            };

            // Act
            var result = controller.InsertSpeeding(request);

            // Assert
            Assert.IsInstanceOfType<ObjectResult>(result);
            var created = (ObjectResult)result;
            Assert.AreEqual(StatusCodes.Status201Created, created.StatusCode);
            Assert.IsInstanceOfType<ViolationResponse>(created.Value);

            var body = (ViolationResponse)created.Value!;
            Assert.AreEqual(DefaultDeviceSerial, body.DeviceSerial);
            Assert.AreEqual(ViolationType.Speeding, body.Type);
            Assert.AreEqual((decimal)speedKph, body.SpeedKph);
            Assert.IsNotNull(violationRepo.SavedViolation);
        }

        [TestMethod]
        [DataRow(70.0)] // Exactly at 70 km/h cutoff -> not speeding
        [DataRow(50.0)] // Below 70 km/h -> not speeding
        [DataRow(0.0)]  // Zero speed -> not speeding
        public void InsertSpeeding_SpeedAtOrBelowThreshold_Returns204NoContentWithoutSaving(double speedKph)
        {
            // Arrange
            var deviceRepo = new SpyDeviceRepository { DeviceToReturn = CreateRegisteredDevice() };
            var violationRepo = new SpyViolationLogRepository();
            var controller = CreateController(deviceRepo, violationRepo);
            var request = new RecordViolationRequest
            {
                DeviceSerial = DefaultDeviceSerial,
                Signal = VehicleSignalState.Green,
                SpeedKph = (decimal)speedKph,
                Plate = DefaultPlate
            };

            // Act
            var result = controller.InsertSpeeding(request);

            // Assert
            Assert.IsInstanceOfType<NoContentResult>(result);
            Assert.IsNull(violationRepo.SavedViolation);
        }

        [TestMethod]
        public void InsertSpeeding_UnknownDevice_Returns404NotFound()
        {
            // Arrange
            var controller = CreateController(); // DeviceToReturn left null
            var request = new RecordViolationRequest
            {
                DeviceSerial = DefaultDeviceSerial,
                Signal = VehicleSignalState.Green,
                SpeedKph = 95m
            };

            // Act
            var result = controller.InsertSpeeding(request);

            // Assert
            Assert.IsInstanceOfType<NotFoundResult>(result);
        }

        // --- In-memory test doubles (zero database access) ---

        private sealed class SpyDeviceRepository : IIntersectionDeviceRepository
        {
            public IntersectionDevice? DeviceToReturn { get; set; }
            public IReadOnlyList<IntersectionDevice> GetAllDevices() => Array.Empty<IntersectionDevice>();
            public IntersectionDevice? GetDeviceBySerial(SerialNumber serial) => DeviceToReturn;
            public void SaveDevice(IntersectionDevice device) { }
            public void UpdateDevice(IntersectionDevice device) { }
        }

        private sealed class SpyViolationLogRepository : IViolationLogRepository
        {
            public ViolationLog? SavedViolation { get; private set; }
            public void SaveViolation(ViolationLog violation) => SavedViolation = violation;
        }
    }
}