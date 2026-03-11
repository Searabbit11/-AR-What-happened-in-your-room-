using UnityEngine;

namespace _01._Script.PSY._01.Scripts.System
{
    public struct hitInfo
    {
        public ICleanAgent receiver;
        
        public Vector3 hitPoint;
        public GameObject hitObject;
    }


    public interface ICleanAgent
    {
        void TakeDamage(hitInfo hitInfo);
    }
}