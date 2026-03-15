using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace ParkSeyang
{
    /// <summary>
    /// AR 지형 스캔 완료 후, 바닥 평면에 오염물(Contamination)을 무작위로 생성하는 클래스입니다.
    /// </summary>
    public class ARObjectSpawner : MonoBehaviour
    {
        [Header("스캔 데이터 참조")]
        [SerializeField] private ARScanProvider scanProvider;
        [SerializeField] private ARPlaneManager planeManager;
        [SerializeField] private ARAnchorManager anchorManager;

        [Header("오염물 설정")]
        [SerializeField] private GameObject contaminationPrefab;
        [SerializeField] private int spawnCount = 5;
        [SerializeField] private float spawnHeightOffset = 0.05f; // 바닥에서 살짝 띄워서 생성

        private List<GameObject> spawnedObjects = new List<GameObject>();

        private void Awake()
        {
            if (scanProvider == null) Debug.LogError("[ARObjectSpawner] scanProvider가 할당되지 않았습니다.");
            if (planeManager == null) Debug.LogError("[ARObjectSpawner] planeManager가 할당되지 않았습니다.");
            if (anchorManager == null) Debug.LogError("[ARObjectSpawner] anchorManager가 할당되지 않았습니다.");
        }

        /// <summary>
        /// 지형 스캔이 완료된 후 호출되어 오염물을 생성합니다.
        /// </summary>
        public void SpawnContaminations()
        {
            if (contaminationPrefab == null || planeManager == null) return;

            int currentSpawnedCount = 0;
            var availablePlanes = GetAvailablePlanes();

            if (availablePlanes.Count == 0)
            {
                Debug.LogWarning("[ARObjectSpawner] 생성 가능한 평면을 찾을 수 없어 오염물을 생성할 수 없습니다.");
                return;
            }

            while (currentSpawnedCount < spawnCount)
            {
                // 랜덤하게 평면 선택
                ARPlane targetPlane = availablePlanes[Random.Range(0, availablePlanes.Count)];
                Vector3 spawnPosition = GetRandomPositionOnPlane(targetPlane);

                if (spawnPosition != Vector3.zero)
                {
                    SpawnSingleContamination(spawnPosition, targetPlane);
                    currentSpawnedCount++;
                }
            }
            
            Debug.Log($"[ARObjectSpawner] {currentSpawnedCount}개의 오염물 생성이 완료되었습니다.");
        }

        private List<ARPlane> GetAvailablePlanes()
        {
            List<ARPlane> availablePlanes = new List<ARPlane>();
            foreach (var plane in planeManager.trackables)
            {
                // 수평(바닥) 및 수직(벽) 평면 모두 포함
                if (plane.alignment == PlaneAlignment.HorizontalUp || plane.alignment == PlaneAlignment.Vertical)
                {
                    availablePlanes.Add(plane);
                }
            }
            return availablePlanes;
        }

        private Vector3 GetRandomPositionOnPlane(ARPlane plane)
        {
            // 평면의 중심에서 랜덤한 오프셋 계산 (단순화된 바운더리 체크)
            float randomX = Random.Range(-plane.extents.x * 0.8f, plane.extents.x * 0.8f);
            float randomZ = Random.Range(-plane.extents.y * 0.8f, plane.extents.y * 0.8f);

            Vector3 localPosition = new Vector3(randomX, 0, randomZ);
            Vector3 worldPosition = plane.transform.TransformPoint(localPosition);
            worldPosition.y += spawnHeightOffset;

            return worldPosition;
        }

        private void SpawnSingleContamination(Vector3 position, ARPlane plane)
        {
            Quaternion spawnRotation;

            // 수평면(바닥)일 경우 눕히고, 수직면(벽)일 경우 원래 상태 유지
            if (plane.alignment == PlaneAlignment.HorizontalUp)
            {
                // 바닥에 눕히기 위해 X축으로만 90도 회전
                spawnRotation = Quaternion.Euler(90f, 0f, 0f);
            }
            else
            {
                // 벽면일 경우 프리팹의 원래 상태(수직) 유지
                spawnRotation = Quaternion.identity;
            }

            GameObject spawnedObject = Instantiate(contaminationPrefab, position, spawnRotation);

            // AR Anchor를 추가하여 현실 공간 좌표에 고정
            if (anchorManager != null)
            {
                ARAnchor anchor = anchorManager.AttachAnchor(plane, new Pose(position, spawnRotation));
                if (anchor != null)
                {
                    spawnedObject.transform.parent = anchor.transform;
                }
            }

            spawnedObjects.Add(spawnedObject);
        }

        public void ClearAllSpawnedObjects()
        {
            foreach (var spawnedObject in spawnedObjects)
            {
                if (spawnedObject != null) Destroy(spawnedObject);
            }
            spawnedObjects.Clear();
        }
    }
}
