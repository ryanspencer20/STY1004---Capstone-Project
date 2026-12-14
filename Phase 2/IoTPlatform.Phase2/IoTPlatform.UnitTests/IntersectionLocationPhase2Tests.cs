using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using IoTPlatform.Domain;

namespace IoTPlatform.UnitTests
{
    [TestClass]
    public class IntersectionLocationPhase2Tests
    {
        private const string DefaultSerial = "INT-001";
        private const string DefaultName = "Elm St & Elgin St";

        [TestMethod]
        public void Restore_ValidStateAndRules_RehydratesExactLocationState()
        {
            // Arrange
            var serial = SerialNumber.Parse(DefaultSerial);
            var timestamp = new DateTime(2026, 12, 13, 12, 0, 0, DateTimeKind.Utc);
            var rule = SignalRule.Create(serial, Approach.NorthSouth, 10, 60, 4, 8, 15, true);

            // Act
            var location = IntersectionLocation.Restore(
                serial,
                DefaultName,
                46.4917,
                -80.9930,
                VehicleSignalState.Green,
                VehicleSignalState.Red,
                PedestrianSignalState.DontWalk,
                PedestrianSignalState.Walk,
                new List<SignalRule> { rule },
                timestamp);

            // Assert
            Assert.AreEqual(serial, location.LocationSerial);
            Assert.AreEqual(DefaultName, location.LocationName);
            Assert.AreEqual(VehicleSignalState.Green, location.NorthSouthVehicle);
            Assert.AreEqual(VehicleSignalState.Red, location.EastWestVehicle);
            Assert.AreEqual(PedestrianSignalState.Walk, location.EastWestPedestrian);
            Assert.AreEqual(timestamp, location.SignalStateTimestamp);
            Assert.AreEqual(1, location.Rules.Count);
        }

        [TestMethod]
        public void Restore_NullSerial_ThrowsArgumentNullException()
        {
            // Act
            Action act = () => IntersectionLocation.Restore(
                null!,
                DefaultName,
                0.0,
                0.0,
                VehicleSignalState.Red,
                VehicleSignalState.Red,
                PedestrianSignalState.DontWalk,
                PedestrianSignalState.DontWalk);

            // Assert
            Assert.ThrowsExactly<ArgumentNullException>(act);
        }
    }
}