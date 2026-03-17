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

        private void Awake()
        {
            if (planeManager == null)
            {
                Debug.LogError("[ARScanProvider] ARPlaneManager가 할당되지 않았습니다. 인스펙터에서 XR Origin의 PlaneManager를 연결해주세요.");
            }
        }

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
            // 면적 계산 업데이트
            UpdateTotalAreaAABB();
            NotifyProgress();

            // 계산된 면적에 따라 개별 스캔 모드(수평/수직)를 동적으로 제어합니다.
            UpdateDetectionMode();
        }

        private void UpdateDetectionMode()
        {
            if (planeManager == null)
            {
                return;
            }

            bool isHorizontalComplete = currentHorizontalArea >= targetHorizontalArea;
            bool isVerticalComplete = currentVerticalArea >= targetVerticalArea;

            if (isHorizontalComplete == true && isVerticalComplete == true)
            {
                // 둘 다 달성 시 전체 스캔 중단
                SetScanActive(false);
            }
            else if (isHorizontalComplete == true)
            {
                // 수평만 달성 시 수직 평면만 감지하도록 설정
                planeManager.requestedDetectionMode = PlaneDetectionMode.Vertical;
            }
            else if (isVerticalComplete == true)
            {
                // 수직만 달성 시 수평 평면만 감지하도록 설정
                planeManager.requestedDetectionMode = PlaneDetectionMode.Horizontal;
            }
            else
            {
                // 둘 다 미달성 시 전체 감지 유지
                planeManager.requestedDetectionMode = PlaneDetectionMode.Horizontal | PlaneDetectionMode.Vertical;
            }
        }

        public void SetScanActive(bool isActive)
        {
            if (planeManager == null)
            {
                Debug.LogWarning("[ARScanProvider] planeManager가 없어 스캔 상태를 변경할 수 없습니다.");
                return;
            }

            if (isActive == true)
            {
                // 스캔을 다시 시작할 때는 감지 모드를 초기화합니다.
                UpdateDetectionMode();
            }

            // 새로운 평면을 찾거나 기존 평면을 업데이트하는 매니저만 켜고 끕니다.
            planeManager.enabled = isActive;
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

        private List<List<ARPlane>> GroupNearbyPlanes(List<ARPlane> planeList, Dictionary<TrackableId, Bounds> boundsDataMap)
        {
            List<List<ARPlane>> planeGroups = new List<List<ARPlane>>();
            HashSet<TrackableId> visitedPlaneIds = new HashSet<TrackableId>();

            foreach (var startPlane in planeList)
            {
                if (visitedPlaneIds.Contains(startPlane.trackableId)) continue;

                List<ARPlane> currentPlaneGroup = new List<ARPlane>();
                Queue<ARPlane> planeQueue = new Queue<ARPlane>();

                planeQueue.Enqueue(startPlane);
                visitedPlaneIds.Add(startPlane.trackableId);

                while (planeQueue.Count > 0)
                {
                    ARPlane targetPlane = planeQueue.Dequeue();
                    currentPlaneGroup.Add(targetPlane);

                    Bounds expandedBounds = boundsDataMap[targetPlane.trackableId];
                    expandedBounds.Expand(groupingDistance);

                    foreach (var otherPlane in planeList)
                    {
                        if (visitedPlaneIds.Contains(otherPlane.trackableId)) continue;
                        
                        // [수정] 평면 타입(수평/수직)뿐만 아니라, 실제 바라보는 방향(Normal)이 유사한지 확인
                        if (IsHorizontal(targetPlane) != IsHorizontal(otherPlane)) continue;
                        
                        // 노멀 방향이 90도 이상 차이나면(Dot < 0.9) 다른 그룹으로 분류 (ㄱ자 벽면 합침 방지)
                        float dot = Vector3.Dot(targetPlane.transform.up, otherPlane.transform.up);
                        if (dot < 0.9f) continue;

                        if (expandedBounds.Intersects(boundsDataMap[otherPlane.trackableId]))
                        {
                            visitedPlaneIds.Add(otherPlane.trackableId);
                            planeQueue.Enqueue(otherPlane);
                        }
                    }
                }
                planeGroups.Add(currentPlaneGroup);
            }
            return planeGroups;
        }

        private Bounds CalculateSinglePlaneBounds(ARPlane targetPlane)
        {
            Bounds planeBounds = new Bounds();
            bool isInitialized = false;

            foreach (var localPoint in targetPlane.boundary)
            {
                Vector3 worldPoint = targetPlane.transform.TransformPoint(new Vector3(localPoint.x, 0, localPoint.y));
                if (isInitialized == false) { planeBounds = new Bounds(worldPoint, Vector3.zero); isInitialized = true; }
                else planeBounds.Encapsulate(worldPoint);
            }
            return planeBounds;
        }

        private Bounds CalculateCombinedBounds(List<ARPlane> planeGroup, Dictionary<TrackableId, Bounds> boundsDataMap)
        {
            Bounds combinedBounds = boundsDataMap[planeGroup[0].trackableId];
            for (int i = 1; i < planeGroup.Count; i++) combinedBounds.Encapsulate(boundsDataMap[planeGroup[i].trackableId]);
            return combinedBounds;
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

        private bool IsHorizontal(ARPlane targetPlane) => targetPlane.alignment == PlaneAlignment.HorizontalUp || targetPlane.alignment == PlaneAlignment.HorizontalDown;
        private bool IsVertical(ARPlane targetPlane) => targetPlane.alignment == PlaneAlignment.Vertical;
    }
}
