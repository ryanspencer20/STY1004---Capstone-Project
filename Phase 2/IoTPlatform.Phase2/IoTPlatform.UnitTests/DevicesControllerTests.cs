using System;
using Microsoft.AspNetCore.Mvc;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using IoTPlatform.Api.Controllers;
using IoTPlatform.Application;
using IoTPlatform.Domain;

namespace IoTPlatform.UnitTests
{
    [TestClass]
    public class DevicesControllerTests
    {
        // Change default test units/values in one place here
        private const string DefaultDeviceSerial = "CAM-001";
        private const string DefaultLocationSerial = "INT-001";
        private const string DefaultName = "Elm St & Elgin St North Cam";
        private const FacingDirection DefaultDirection = FacingDirection.North;
        private const string DefaultFirmware = "1.0.0";

        private static DevicesController CreateController(SpyDeviceRepository? repository = null)
        {
            var actions = new DeviceActions(repository ?? new SpyDeviceRepository());
            return new DevicesController(actions);
        }

        [TestMethod]
        [DataRow("CAM-001", "INT-001", "Elm St & Elgin St North Cam", FacingDirection.North, "1.0.0")]
        [DataRow("CAM-002", "INT-002", "Brady St & Paris St East Cam", FacingDirection.East, "2.1.0")]
        public void CreateDevice_ValidRequest_Returns201CreatedAndSavesInMemory(
            string deviceSerial,
            string locationSerial,
            string name,
            FacingDirection direction,
            string firmware)
        {
            // Arrange
            var repository = new SpyDeviceRepository();
            var controller = CreateController(repository);
            var request = new RegisterDeviceRequest
            {
                DeviceSerial = deviceSerial,
                LocationSerial = locationSerial,
                Name = name,
                FacingDirection = direction,
                FirmwareVersion = firmware
            };

            // Act
            var result = controller.CreateDevice(request);

            // Assert
            Assert.IsInstanceOfType<CreatedAtActionResult>(result);
            var created = (CreatedAtActionResult)result;
            Assert.AreEqual(nameof(DevicesController.GetDevice), created.ActionName);
            Assert.AreEqual(deviceSerial, created.RouteValues?["id"]);
            Assert.IsNotNull(repository.SavedDevice);
            Assert.AreEqual(deviceSerial, repository.SavedDevice!.Serial.Value);
        }

        [TestMethod]
        [DataRow("INVALID", DefaultLocationSerial, DefaultName, DefaultFirmware)] // Bad device serial
        [DataRow(DefaultDeviceSerial, "BAD-LOC", DefaultName, DefaultFirmware)] // Bad location serial
        [DataRow(DefaultDeviceSerial, DefaultLocationSerial, "   ", DefaultFirmware)] // Blank name
        [DataRow(DefaultDeviceSerial, DefaultLocationSerial, DefaultName, "")] // Blank firmware
        public void CreateDevice_InvalidRequest_Returns400BadRequest(
            string deviceSerial,
            string locationSerial,
            string name,
            string firmware)
        {
            // Arrange
            var repository = new SpyDeviceRepository();
            var controller = CreateController(repository);
            var request = new RegisterDeviceRequest
            {
                DeviceSerial = deviceSerial,
                LocationSerial = locationSerial,
                Name = name,
                FacingDirection = DefaultDirection,
                FirmwareVersion = firmware
            };

            // Act
            var result = controller.CreateDevice(request);

            // Assert
            Assert.IsInstanceOfType<BadRequestObjectResult>(result);
            Assert.IsNull(repository.SavedDevice);
        }

        [TestMethod]
        public void GetDevice_ExistingSerial_Returns200OkWithMatchingResponse()
        {
            // Arrange
            var serial = SerialNumber.Parse(DefaultDeviceSerial);
            var location = SerialNumber.Parse(DefaultLocationSerial);
            var storedDevice = IntersectionDevice.Register(serial, location, DefaultName, DefaultDirection, DefaultFirmware);
            var repository = new SpyDeviceRepository { DeviceToReturn = storedDevice };
            var controller = CreateController(repository);

            // Act
            var result = controller.GetDevice(DefaultDeviceSerial);

            // Assert
            Assert.IsInstanceOfType<OkObjectResult>(result);
            var okResult = (OkObjectResult)result;
            Assert.IsInstanceOfType<DeviceResponse>(okResult.Value);
            var body = (DeviceResponse)okResult.Value!;
            Assert.AreEqual(DefaultDeviceSerial, body.DeviceSerial);
            Assert.AreEqual(DefaultLocationSerial, body.LocationSerial);
            Assert.AreEqual(DefaultName, body.Name);
            Assert.AreEqual(DefaultDirection, body.FacingDirection);
            Assert.AreEqual(DefaultFirmware, body.FirmwareVersion);
        }

        [TestMethod]
        [DataRow("")]
        [DataRow("INVALID")]
        [DataRow("CAM-12")]
        public void GetDevice_MalformedSerial_Returns400BadRequest(string badSerial)
        {
            // Arrange
            var controller = CreateController();

            // Act
            var result = controller.GetDevice(badSerial);

            // Assert
            Assert.IsInstanceOfType<BadRequestObjectResult>(result);
        }

        [TestMethod]
        public void GetDevice_UnknownSerial_Returns404NotFound()
        {
            // Arrange
            var controller = CreateController(); // DeviceToReturn left null

            // Act
            var result = controller.GetDevice(DefaultDeviceSerial);

            // Assert
            Assert.IsInstanceOfType<NotFoundResult>(result);
        }

        /// <summary>
        /// In-memory test double that captures calls without touching SQLite.
        /// </summary>
        private sealed class SpyDeviceRepository : IIntersectionDeviceRepository
        {
            public IntersectionDevice? DeviceToReturn { get; set; }
            public IntersectionDevice? SavedDevice { get; private set; }
            public IntersectionDevice? UpdatedDevice { get; private set; }

            public IReadOnlyList<IntersectionDevice> GetAllDevices()
            {
                throw new NotImplementedException();
            }

            public IntersectionDevice? GetDeviceBySerial(SerialNumber serial) => DeviceToReturn;
            public void SaveDevice(IntersectionDevice device) => SavedDevice = device;
            public void UpdateDevice(IntersectionDevice device) => UpdatedDevice = device;
        }
    }
}
