using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace ParkSeyang
{
    public class ARScanProvider : MonoBehaviour
    {
        [Header("지형 스캔 설정")]
        [SerializeField] private ARPlaneManager planeManager;

        [Header("스캔 목표 영역 (평방 미터)")]
        [SerializeField] private float targetHorizontalArea = 3.0f;
        [SerializeField] private float targetVerticalArea = 2.0f;

        [Header("AABB 그룹화 설정")]
        [Tooltip("두 평면이 이 거리 이내에 있으면 같은 그룹으로 묶습니다.")]
        [SerializeField] private float groupingDistance = 0.1f;

        // 진행률 업데이트 이벤트: (수평 진행률 0~1, 수직 진행률 0~1)
        public event Action<float, float> OnScanProgressUpdated;

        private float currentHorizontalArea = 0.0f;
        private float currentVerticalArea = 0.0f;

        private void OnEnable()
        {
            if (planeManager != null)
            {
                // [최종 해결] Unity 6.0 (AR Foundation 6.0)에서는 UnityEvent 방식인 AddListener를 사용해야 합니다.
                planeManager.trackablesChanged.AddListener(HandleTrackablesChanged);
            }
        }

        private void OnDisable()
        {
            if (planeManager != null)
            {
                planeManager.trackablesChanged.RemoveListener(HandleTrackablesChanged);
            }
        }

        private void HandleTrackablesChanged(ARTrackablesChangedEventArgs<ARPlane> args)
        {
            if (IsScanRequirementMet() == true)
            {
                return;
            }

            UpdateTotalAreaAABB();
            NotifyProgress();
        }

        public void SetScanActive(bool isActive)
        {
            if (planeManager == null)
            {
                return;
            }

            planeManager.enabled = isActive;

            if (isActive == false)
            {
                foreach (var plane in planeManager.trackables)
                {
                    if (plane != null)
                    {
                        plane.gameObject.SetActive(false);
                    }
                }
            }
        }

        private void UpdateTotalAreaAABB()
        {
            if (planeManager == null)
            {
                return;
            }

            List<ARPlane> activePlanes = new List<ARPlane>();
            foreach (var plane in planeManager.trackables)
            {
                if (plane != null && plane.trackingState != TrackingState.None)
                {
                    activePlanes.Add(plane);
                }
            }

            if (activePlanes.Count == 0)
            {
                currentHorizontalArea = 0f;
                currentVerticalArea = 0f;
                return;
            }

            var planeBoundsMap = new Dictionary<TrackableId, Bounds>();
            foreach (var plane in activePlanes)
            {
                planeBoundsMap[plane.trackableId] = CalculateSinglePlaneBounds(plane);
            }

            List<List<ARPlane>> groups = GroupNearbyPlanes(activePlanes, planeBoundsMap);

            float horizontalValue = 0.0f;
            float verticalValue = 0.0f;

            foreach (var group in groups)
            {
                if (group == null || group.Count == 0) continue;

                Bounds combinedBounds = CalculateCombinedBounds(group, planeBoundsMap);
                
                bool isHorizontal = group.Any(IsHorizontal);
                bool isVertical = group.Any(IsVertical);

                if (isHorizontal == true)
                {
                    horizontalValue += combinedBounds.size.x * combinedBounds.size.z;
                }
                
                if (isVertical == true)
                {
                    float areaXZ = combinedBounds.size.x * combinedBounds.size.z;
                    float areaXY = combinedBounds.size.x * combinedBounds.size.y;
                    float areaZY = combinedBounds.size.z * combinedBounds.size.y;
                    verticalValue += Mathf.Max(areaXZ, areaXY, areaZY);
                }
            }

            currentHorizontalArea = horizontalValue;
            currentVerticalArea = verticalValue;
        }

        private List<List<ARPlane>> GroupNearbyPlanes(List<ARPlane> planes, Dictionary<TrackableId, Bounds> boundsMap)
        {
            List<List<ARPlane>> groups = new List<List<ARPlane>>();
            HashSet<TrackableId> visited = new HashSet<TrackableId>();

            foreach (var startPlane in planes)
            {
                if (visited.Contains(startPlane.trackableId)) continue;

                List<ARPlane> currentGroup = new List<ARPlane>();
                Queue<ARPlane> queue = new Queue<ARPlane>();

                queue.Enqueue(startPlane);
                visited.Add(startPlane.trackableId);

                while (queue.Count > 0)
                {
                    ARPlane p = queue.Dequeue();
                    currentGroup.Add(p);

                    Bounds expandedBounds = boundsMap[p.trackableId];
                    expandedBounds.Expand(groupingDistance);

                    foreach (var other in planes)
                    {
                        if (visited.Contains(other.trackableId)) continue;
                        if (IsHorizontal(p) != IsHorizontal(other)) continue;

                        if (expandedBounds.Intersects(boundsMap[other.trackableId]))
                        {
                            visited.Add(other.trackableId);
                            queue.Enqueue(other);
                        }
                    }
                }
                groups.Add(currentGroup);
            }
            return groups;
        }

        private Bounds CalculateSinglePlaneBounds(ARPlane plane)
        {
            Bounds bounds = new Bounds();
            bool initialized = false;

            foreach (var localPoint in plane.boundary)
            {
                Vector3 worldPoint = plane.transform.TransformPoint(new Vector3(localPoint.x, 0, localPoint.y));
                if (initialized == false) { bounds = new Bounds(worldPoint, Vector3.zero); initialized = true; }
                else bounds.Encapsulate(worldPoint);
            }
            return bounds;
        }

        private Bounds CalculateCombinedBounds(List<ARPlane> group, Dictionary<TrackableId, Bounds> boundsMap)
        {
            Bounds combined = boundsMap[group[0].trackableId];
            for (int i = 1; i < group.Count; i++) combined.Encapsulate(boundsMap[group[i].trackableId]);
            return combined;
        }

        private void NotifyProgress()
        {
            float horizontalProgress = Mathf.Clamp01(currentHorizontalArea / targetHorizontalArea);
            float verticalProgress = Mathf.Clamp01(currentVerticalArea / targetVerticalArea);
            OnScanProgressUpdated?.Invoke(horizontalProgress, verticalProgress);
        }

        public bool IsScanRequirementMet()
        {
            return currentHorizontalArea >= targetHorizontalArea && currentVerticalArea >= targetVerticalArea;
        }

        private bool IsHorizontal(ARPlane p) => p.alignment == PlaneAlignment.HorizontalUp || p.alignment == PlaneAlignment.HorizontalDown;
        private bool IsVertical(ARPlane p) => p.alignment == PlaneAlignment.Vertical;
    }
}
