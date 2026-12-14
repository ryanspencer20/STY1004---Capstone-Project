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
    public class IntersectionsControllerTests
    {
        // Change default test units/values in one place here
        private const string DefaultLocationSerial = "INT-001";
        private const string DefaultName = "Elm St & Elgin St";
        private const double DefaultLatitude = 46.4917;
        private const double DefaultLongitude = -80.9930;

        private static IntersectionsController CreateController(SpyLocationRepository? locationRepo = null)
        {
            var actions = new IntersectionActions(
                new SpyDeviceRepository(),
                new SpyTelemetryRepository(),
                locationRepo ?? new SpyLocationRepository(),
                new SpySignalRuleRepository());

            return new IntersectionsController(actions);
        }

        [TestMethod]
        [DataRow("INT-001", "Elm St & Elgin St", 46.4917, -80.9930)]
        [DataRow("INT-002", "Brady St & Paris St", 46.4895, -80.9892)]
        public void CreateIntersection_ValidRequest_Returns201CreatedAndSavesInMemory(
            string locationSerial,
            string name,
            double latitude,
            double longitude)
        {
            // Arrange
            var locationRepo = new SpyLocationRepository();
            var controller = CreateController(locationRepo);
            var request = new RegisterIntersectionRequest
            {
                LocationSerial = locationSerial,
                Name = name,
                Latitude = latitude,
                Longitude = longitude
            };

            // Act
            var result = controller.CreateIntersection(request);

            // Assert
            Assert.IsInstanceOfType<CreatedAtActionResult>(result);
            var created = (CreatedAtActionResult)result;
            Assert.AreEqual(nameof(IntersectionsController.GetIntersection), created.ActionName);
            Assert.AreEqual(locationSerial, created.RouteValues?["id"]);
            Assert.IsNotNull(locationRepo.SavedLocation);
            Assert.AreEqual(locationSerial, locationRepo.SavedLocation!.LocationSerial.Value);
            Assert.AreEqual(name, locationRepo.SavedLocation!.LocationName);
        }

        [TestMethod]
        [DataRow("")]
        [DataRow("INVALID")]
        [DataRow("INT-12")]
        public void CreateIntersection_InvalidSerial_Returns400BadRequest(string badSerial)
        {
            // Arrange
            var locationRepo = new SpyLocationRepository();
            var controller = CreateController(locationRepo);
            var request = new RegisterIntersectionRequest
            {
                LocationSerial = badSerial,
                Name = DefaultName,
                Latitude = DefaultLatitude,
                Longitude = DefaultLongitude
            };

            // Act
            var result = controller.CreateIntersection(request);

            // Assert
            Assert.IsInstanceOfType<BadRequestObjectResult>(result);
            Assert.IsNull(locationRepo.SavedLocation);
        }

        [TestMethod]
        public void GetIntersection_ExistingSerial_Returns200OkWithDefaultRedSignals()
        {
            // Arrange
            var serial = SerialNumber.Parse(DefaultLocationSerial);
            var storedLocation = IntersectionLocation.Register(serial, DefaultName, DefaultLatitude, DefaultLongitude);
            var locationRepo = new SpyLocationRepository { LocationToReturn = storedLocation };
            var controller = CreateController(locationRepo);

            // Act
            var result = controller.GetIntersection(DefaultLocationSerial);

            // Assert
            Assert.IsInstanceOfType<OkObjectResult>(result);
            var okResult = (OkObjectResult)result;
            Assert.IsInstanceOfType<IntersectionResponse>(okResult.Value);
            var body = (IntersectionResponse)okResult.Value!;
            Assert.AreEqual(DefaultLocationSerial, body.LocationSerial);
            Assert.AreEqual(DefaultName, body.Name);
            Assert.AreEqual(DefaultLatitude, body.Latitude);
            Assert.AreEqual(DefaultLongitude, body.Longitude);
            Assert.AreEqual(VehicleSignalState.Red, body.NorthSouthVehicle);
            Assert.AreEqual(VehicleSignalState.Red, body.EastWestVehicle);
        }

        [TestMethod]
        [DataRow("")]
        [DataRow("INVALID")]
        [DataRow("LOC-001")]
        public void GetIntersection_MalformedSerial_Returns400BadRequest(string badSerial)
        {
            // Arrange
            var controller = CreateController();

            // Act
            var result = controller.GetIntersection(badSerial);

            // Assert
            Assert.IsInstanceOfType<BadRequestObjectResult>(result);
        }

        [TestMethod]
        public void GetIntersection_UnknownSerial_Returns404NotFound()
        {
            // Arrange
            var controller = CreateController(); // LocationToReturn left null

            // Act
            var result = controller.GetIntersection(DefaultLocationSerial);

            // Assert
            Assert.IsInstanceOfType<NotFoundResult>(result);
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