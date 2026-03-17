using System.Collections;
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
        public const float DEFAULT_GAME_DURATION = 150.0f; // 2분 30초

        [System.Serializable]
        public struct DifficultyPrefabEntry
        {
            public DifficultyLevel difficulty;
            public GameObject prefab;
        }

        [Header("스캔 데이터 참조")]
        [SerializeField] private ARScanProvider scanProvider;
        [SerializeField] private ARPlaneManager planeManager;
        [SerializeField] private ARAnchorManager anchorManager;

        [Header("오염물 설정 (난이도별 매핑)")]
        [SerializeField] private List<DifficultyPrefabEntry> difficultyPrefabs = new List<DifficultyPrefabEntry>();
        
        [SerializeField] private int initialSpawnCount = 5;
        [SerializeField] private float spawnInterval = 3.0f; 
        [SerializeField] private float spawnHeightOffset = 0.05f;

        private Dictionary<DifficultyLevel, GameObject> prefabCache = new Dictionary<DifficultyLevel, GameObject>();
        private List<GameObject> spawnedObjects = new List<GameObject>();
        private Coroutine spawnCoroutine;

        private void Awake()
        {
            InitializePrefabCache();

            if (scanProvider == null) Debug.LogError("[ARObjectSpawner] scanProvider가 할당되지 않았습니다.");
            if (planeManager == null) Debug.LogError("[ARObjectSpawner] planeManager가 할당되지 않았습니다.");
            if (anchorManager == null) Debug.LogError("[ARObjectSpawner] anchorManager가 할당되지 않았습니다.");
        }

        private void InitializePrefabCache()
        {
            prefabCache.Clear();
            foreach (var entry in difficultyPrefabs)
            {
                if (entry.prefab != null && prefabCache.ContainsKey(entry.difficulty) == false)
                {
                    prefabCache.Add(entry.difficulty, entry.prefab);
                }
            }
        }

        /// <summary>
        /// 지형 스캔이 완료된 후 호출되어 오염물 생성을 시작합니다.
        /// </summary>
        public void SpawnContaminations()
        {
            if (spawnCoroutine != null) StopCoroutine(spawnCoroutine);
            spawnCoroutine = StartCoroutine(RoutineSpawnProcess());
        }

        private IEnumerator RoutineSpawnProcess()
        {
            GameObject targetPrefab = GetPrefabByDifficulty();
            if (targetPrefab == null) yield break;

            // [최적화] WaitForSeconds 캐싱하여 GC 발생 억제
            var wait = new WaitForSeconds(spawnInterval);

            // 1. 초기 스폰
            SpawnBatch(targetPrefab, initialSpawnCount);

            // 2. 주기적 추가 스폰 (게임 타이머가 0보다 클 때만 작동)
            while (GameStatusController.Instance.GameTimer > 0)
            {
                yield return wait;

                // 대기 후 한 번 더 체크 (대기 중에 게임이 끝났을 수 있음)
                if (GameStatusController.Instance.GameTimer <= 0)
                {
                    break;
                }

                SpawnBatch(targetPrefab, 1);
            }
        }

        private void SpawnBatch(GameObject targetPrefab, int count)
        {
            if (planeManager == null) return;

            var availablePlanes = GetAvailablePlanes();
            if (availablePlanes.Count == 0) return;

            for (int i = 0; i < count; i++)
            {
                ARPlane targetPlane = availablePlanes[Random.Range(0, availablePlanes.Count)];
                Vector3 spawnPos = GetRandomPositionOnPlane(targetPlane);

                if (spawnPos != Vector3.zero)
                {
                    SpawnSingleContamination(targetPrefab, spawnPos, targetPlane);
                }
            }
        }

        /// <summary>
        /// 게임 종료 시 호출되어 스폰을 중지하고 모든 오브젝트를 제거합니다.
        /// </summary>
        public void StopSpawningAndClear()
        {
            if (spawnCoroutine != null)
            {
                StopCoroutine(spawnCoroutine);
                spawnCoroutine = null;
            }

            ClearAllSpawnedObjects();
            Debug.Log("[ARObjectSpawner] Spawning stopped and all objects cleared.");
        }

        private GameObject GetPrefabByDifficulty()
        {
            if (GameStatusController.Instance == null) return null;

            DifficultyLevel currentLevel = GameStatusController.Instance.SelectedDifficulty;
            
            if (prefabCache.TryGetValue(currentLevel, out GameObject prefab) == true)
            {
                return prefab;
            }

            return null;
        }

        private List<ARPlane> GetAvailablePlanes()
        {
            List<ARPlane> planes = new List<ARPlane>();
            foreach (var plane in planeManager.trackables)
            {
                // 수평(바닥) 및 수직(벽) 평면 모두 포함
                if (plane.alignment == PlaneAlignment.HorizontalUp || plane.alignment == PlaneAlignment.Vertical)
                {
                    planes.Add(plane);
                }
            }
            return planes;
        }

        private Vector3 GetRandomPositionOnPlane(ARPlane plane)
        {
            // 평면의 중심에서 랜덤한 오프셋 계산 (단순화된 바운더리 체크)
            float randomX = Random.Range(-plane.extents.x * 0.8f, plane.extents.x * 0.8f);
            float randomY = Random.Range(-plane.extents.y * 0.8f, plane.extents.y * 0.8f);

            // ARPlane의 로컬 좌표계에서 Z는 0입니다. (extents.x, extents.y가 가로 세로)
            Vector3 localPos = new Vector3(randomX, 0, randomY);
            Vector3 worldPos = plane.transform.TransformPoint(localPos);
            
            // [개선] 평면의 노멀(transform.up) 방향으로 살짝 띄움 (허공 방지 및 Z-Fighting 방지)
            worldPos += plane.transform.up * spawnHeightOffset;

            return worldPos;
        }

        private void SpawnSingleContamination(GameObject prefab, Vector3 position, ARPlane plane)
        {
            // [핵심] 평면의 노멀 방향에 따라 회전값을 결정합니다.
            Quaternion spawnRotation;
            Vector3 normal = plane.transform.up;

            if (plane.alignment == PlaneAlignment.Vertical)
            {
                // 벽면: 노멀 방향을 정면으로 하고, 위쪽 방향을 세계 공간의 Up으로 고정하여 벽에 정렬
                spawnRotation = Quaternion.LookRotation(normal, Vector3.up);
            }
            else
            {
                // 바닥: 노멀 방향(하늘)을 정면으로 하고, 위쪽 방향을 세계 공간의 Forward로 설정
                spawnRotation = Quaternion.LookRotation(normal, Vector3.forward);
            }

            GameObject obj = Instantiate(prefab, position, spawnRotation);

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
