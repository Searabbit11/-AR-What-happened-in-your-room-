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

            int currentSpawned = 0;
            var horizontalPlanes = GetHorizontalPlanes();

            if (horizontalPlanes.Count == 0)
            {
                Debug.LogWarning("[ARObjectSpawner] 수평 평면을 찾을 수 없어 오염물을 생성할 수 없습니다.");
                return;
            }

            while (currentSpawned < spawnCount)
            {
                // 랜덤하게 평면 선택
                ARPlane targetPlane = horizontalPlanes[Random.Range(0, horizontalPlanes.Count)];
                Vector3 spawnPos = GetRandomPositionOnPlane(targetPlane);

                if (spawnPos != Vector3.zero)
                {
                    SpawnSingleContamination(spawnPos, targetPlane);
                    currentSpawned++;
                }
            }
            
            Debug.Log($"[ARObjectSpawner] {currentSpawned}개의 오염물 생성이 완료되었습니다.");
        }

        private List<ARPlane> GetHorizontalPlanes()
        {
            List<ARPlane> horizontalPlanes = new List<ARPlane>();
            foreach (var plane in planeManager.trackables)
            {
                if (plane.alignment == PlaneAlignment.HorizontalUp)
                {
                    horizontalPlanes.Add(plane);
                }
            }
            return horizontalPlanes;
        }

        private Vector3 GetRandomPositionOnPlane(ARPlane plane)
        {
            // 평면의 중심에서 랜덤한 오프셋 계산 (단순화된 바운더리 체크)
            float randomX = Random.Range(-plane.extents.x * 0.8f, plane.extents.x * 0.8f);
            float randomZ = Random.Range(-plane.extents.y * 0.8f, plane.extents.y * 0.8f);

            Vector3 localPos = new Vector3(randomX, 0, randomZ);
            Vector3 worldPos = plane.transform.TransformPoint(localPos);
            worldPos.y += spawnHeightOffset;

            return worldPos;
        }

        private void SpawnSingleContamination(Vector3 position, ARPlane plane)
        {
            // Quad 메쉬가 바닥에 눕도록 X축으로 90도 회전시킵니다.
            Quaternion spawnRotation = Quaternion.Euler(90f, Random.Range(0f, 360f), 0f);
            GameObject obj = Instantiate(contaminationPrefab, position, spawnRotation);

            // AR Anchor를 추가하여 현실 공간 좌표에 고정
            if (anchorManager != null)
            {
                ARAnchor anchor = anchorManager.AttachAnchor(plane, new Pose(position, spawnRotation));
                if (anchor != null)
                {
                    obj.transform.parent = anchor.transform;
                }
            }

            spawnedObjects.Add(obj);
        }

        public void ClearAllSpawnedObjects()
        {
            foreach (var obj in spawnedObjects)
            {
                if (obj != null) Destroy(obj);
            }
            spawnedObjects.Clear();
        }
    }
}
