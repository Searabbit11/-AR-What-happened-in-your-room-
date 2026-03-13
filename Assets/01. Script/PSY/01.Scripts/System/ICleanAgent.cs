using UnityEngine;

namespace ParkSeyang
{
    public struct HitInfo
    {
        public ICleanAgent receiver;

        public Vector3 hitPoint;
        public GameObject hitObject;
    }

    public interface ICleanAgent
    {
        void TakeDamage(HitInfo hitInfo);
    }
}