using UnityEngine;

namespace ParkSeyang
{
    public class ARPlayerStatus : MonoBehaviour
    {
        [SerializeField] private float currentWaterAmount = 0f;
        [SerializeField] private float maxWaterAmount = 100f;
        
        public float CurrentWater => currentWaterAmount;

        public void FillWater(float amount) =>
            currentWaterAmount = Mathf.Min(currentWaterAmount + amount, maxWaterAmount);
        

    }
}