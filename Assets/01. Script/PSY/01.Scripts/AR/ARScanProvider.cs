using System;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace _01._Script.PSY._01.Scripts.AR
{
    public class ARScanProvider : MonoBehaviour
    {
        [Header("지형 스캔")] 
        [SerializeField] private ARPlaneManager planeManager;

        [Header("지형 스캔 범위")] 
        // 목표 수평 면적
        [SerializeField] private float targetHorizontalArea = 3.0f;
        // 목표 수직 면적
        [SerializeField] private float targetVerticalArea = 2.0f;
        
        // 이벤트 : (수평 진행률 0 ~ 100% , 수직 진행률 0 ~ 100)
        public event Action<float, float> OnScanProgressUpdated;

        private float currentHorizontalArea = 0.0f;
        private float currentVerticalArea = 0.0f;
        
        

        private void OnEnable()
        {
            planeManager.planesChanged += HandlePlanesChanged;
        }

        private void OnDisable()
        {
            planeManager.planesChanged -= HandlePlanesChanged;
        }

        private void HandlePlanesChanged(ARPlanesChangedEventArgs eventArgs)
        {
            UpdateTotalArea();
            NotifyProgress();
        }

        private void UpdateTotalArea()
        {
            float horizontalValue = 0.0f;
            float verticalValue = 0.0f;

            foreach (var plane in planeManager.trackables)
            {
                float area = plane.size.x * plane.size.y;

                if (plane.alignment == PlaneAlignment.HorizontalUp || plane.alignment == PlaneAlignment.HorizontalDown)
                {
                    horizontalValue += area;
                }
                else if (plane.alignment == PlaneAlignment.Vertical)
                {
                    verticalValue += area;
                }
                
            }
            
            
            currentHorizontalArea = horizontalValue;
            currentVerticalArea = verticalValue;
        }

        private void NotifyProgress()
        {
            float horizontalProgress = Mathf.Clamp01(currentHorizontalArea / targetHorizontalArea);
            float verticalProgress = Mathf.Clamp01(currentVerticalArea / targetVerticalArea);
            
            OnScanProgressUpdated?.Invoke(horizontalProgress, verticalProgress);
            
        }

        public bool IsScanRequirementMet()
        {
            if (currentHorizontalArea >= targetHorizontalArea && currentVerticalArea >= targetVerticalArea)
            {
                return true;
            }
            return false;
        }


    }
}