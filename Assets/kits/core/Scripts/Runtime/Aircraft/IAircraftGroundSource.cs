using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    public interface IAircraftGroundSource
    {
        AircraftGroundContact GroundContact(VehicleMotorInput input, Vector3 localVelocity, Vector3 localAngularVelocity);
    }
}
