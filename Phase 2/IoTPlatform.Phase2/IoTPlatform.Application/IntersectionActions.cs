using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using IoTPlatform.Domain;

namespace IoTPlatform.Application
{
    public class IntersectionActions
    {
        private readonly IIntersectionDeviceRepository repositoryDevice;
        private readonly ITrafficTelemetryRepository repositoryTelemetry;
        private readonly IIntersectionLocationRepository repositoryLocation;
        private readonly ISignalRuleRepository repositoryRule; 


        public IntersectionActions(
            IIntersectionDeviceRepository repositoryDevice,
            ITrafficTelemetryRepository repositoryTelemetry,
            IIntersectionLocationRepository repositoryLocation,
            ISignalRuleRepository repositoryRule)
        {
            this.repositoryDevice = repositoryDevice;
            this.repositoryTelemetry = repositoryTelemetry;
            this.repositoryLocation = repositoryLocation;
            this.repositoryRule = repositoryRule;
        }

        public IntersectionLocation TrafficSignalCorridorOverride(SerialNumber locationSerial, Approach approach, VehicleSignalState nextState,  SignalRule signalRule)
        {
            var location = repositoryLocation.GetLocationBySerial(locationSerial)
                ?? throw new InvalidOperationException("Location not found.");

            repositoryRule.Apply(location, signalRule);

            if (signalRule.IsEnabled)
            {
                location.ChangePhase(approach, nextState); // domain enforces the rule
                repositoryLocation.UpdateLocation(location);
            }
            return location; 
        }

        public void ExecuteRegisterLocation(SerialNumber serial, string name, double latitude, double longitude)
        {
            var location = IntersectionLocation.Register(serial, name, latitude, longitude);
            repositoryLocation.SaveLocation(location);
        }

        public IntersectionLocation GetLocationBySerialNumber(SerialNumber serial)
        {
            return repositoryLocation.GetLocationBySerial(serial)
                ?? throw new InvalidOperationException("Location not found.");
        }

        public IReadOnlyList<IntersectionLocation> GetAllLocations()
        {
            return repositoryLocation.GetAllLocations();
        }

        public void ExecuteCreateRule(
            SerialNumber location,
            Approach approach,
            int minGreen,
            int maxGreen,
            int yellow,
            int advancedGreen,
            int threshold,
            bool isEnabled)
        {
            var rule = SignalRule.Create(
                location, approach, minGreen, maxGreen, yellow, advancedGreen, threshold, isEnabled);
            ExecuteAddRule(location, rule);
        }

        public SignalRule GetRule(SerialNumber location, Approach approach)
        {
            var rule = repositoryRule.GetAll()
                .FirstOrDefault(existing => existing.LocationSerial == location && existing.Approach == approach);

            return rule ?? throw new InvalidOperationException("Rule not found.");
        }

        public IReadOnlyList<SignalRule> GetAllRules()
        {
            return repositoryRule.GetAll();
        }

        public void ExecuteAddRule(SerialNumber locationSerial, SignalRule rule)
        {
            var location = repositoryLocation.GetLocationBySerial(locationSerial)
                ?? throw new InvalidOperationException("Location not found.");

            location.AddRule(rule);
            repositoryLocation.UpdateLocation(location);
        }

        public SignalRule ExecuteUpdateRule(
            SerialNumber locationSerial,
            Approach approach,
            int minGreen,
            int maxGreen,
            int yellow,
            int advancedGreen,
            int threshold,
            bool isEnabled)
        {
            var location = GetLocationBySerialNumber(locationSerial);
            var rule = SignalRule.Create(
                locationSerial, approach, minGreen, maxGreen, yellow, advancedGreen, threshold, isEnabled);
            repositoryRule.Apply(location, rule);
            return rule;
        }

        public void ExecuteDeleteRule(SerialNumber locationSerial, Approach approach)
        {
            var location = GetLocationBySerialNumber(locationSerial);
            location.RemoveRule(approach);
            repositoryLocation.UpdateLocation(location);
        }

        public TrafficTelemetry InsertRecord(SerialNumber device, Approach approach, int count, decimal speed)
        {
            var telemetry = TrafficTelemetry.Record(device, approach, count, speed);
            return repositoryTelemetry.SaveTelemetry(telemetry);
        }

        public TrafficTelemetry GetTrafficSignalById(string telemetryId)
        {
            var telemetry = repositoryTelemetry.GetTelemetryByTelemetryId(telemetryId)
                ?? throw new InvalidOperationException("Telemetry not found.");
            return telemetry;
        }

        public bool EvaluateOverride(SerialNumber location, Approach approach, int vehicleCount)
        {
            var rule = GetRule(location, approach);
            var reading = TrafficTelemetry.Record(SerialNumber.Parse("CAM-001"), approach, vehicleCount, 1m);
            return rule.ShouldOverride(reading);
        }

        public VehicleSignalState EvaluateNextState(
            SerialNumber location,
            Approach approach,
            VehicleSignalState current,
            int elapsedSeconds
        )
        {
            var rule = GetRule(location, approach);
            return rule.NextState(current, elapsedSeconds);
        }
    }
}