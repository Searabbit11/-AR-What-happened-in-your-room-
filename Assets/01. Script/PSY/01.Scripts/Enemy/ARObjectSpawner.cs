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
        [System.Serializable]
        public struct DifficultySpawnSettings
        {
            public DifficultyLevel difficulty;
            public GameObject prefab;
            public int initialSpawnCount;
            public float spawnInterval;
        }

        [Header("스캔 데이터 참조")]
        [SerializeField] private ARScanProvider scanProvider;
        [SerializeField] private ARPlaneManager planeManager;
        [SerializeField] private ARAnchorManager anchorManager;

        [Header("난이도별 스폰 설정")]
        [Tooltip("각 난이도별로 사용할 프리팹, 초기 개수, 생성 간격을 설정하세요.")]
        [SerializeField] private List<DifficultySpawnSettings> difficultySettings = new List<DifficultySpawnSettings>();
        
        [Header("공통 설정")]
        [SerializeField] private float spawnHeightOffset = 0.05f;

        private Dictionary<DifficultyLevel, DifficultySpawnSettings> settingsCache = new Dictionary<DifficultyLevel, DifficultySpawnSettings>();
        private List<GameObject> spawnedObjects = new List<GameObject>();
        private Coroutine spawnCoroutine;

        // 런타임에서 사용할 현재 난이도 설정값
        private DifficultySpawnSettings currentSettings;

        private void Awake()
        {
            InitializeSettingsCache();

            if (scanProvider == null) Debug.LogError("[ARObjectSpawner] scanProvider가 할당되지 않았습니다.");
            if (planeManager == null) Debug.LogError("[ARObjectSpawner] planeManager가 할당되지 않았습니다.");
            if (anchorManager == null) Debug.LogError("[ARObjectSpawner] anchorManager가 할당되지 않았습니다.");
        }

        private void InitializeSettingsCache()
        {
            settingsCache.Clear();
            foreach (var setting in difficultySettings)
            {
                if (settingsCache.ContainsKey(setting.difficulty) == false)
                {
                    settingsCache.Add(setting.difficulty, setting);
                }
            }
        }

        /// <summary>
        /// 지형 스캔이 완료된 후 호출되어 오염물 생성을 시작합니다.
        /// </summary>
        public void SpawnContaminations()
        {
            if (spawnCoroutine != null) StopCoroutine(spawnCoroutine);
            
            // [개선!] 난이도에 따른 모든 설정을 한 번에 로드합니다.
            if (GameStatusController.IsInitialized == true)
            {
                DifficultyLevel selectedLevel = GameStatusController.Instance.SelectedDifficulty;
                if (settingsCache.TryGetValue(selectedLevel, out currentSettings) == false)
                {
                    Debug.LogError($"[ARObjectSpawner] {selectedLevel} 난이도 설정이 인스펙터에서 누락되었습니다!");
                    return;
                }
            }

            spawnCoroutine = StartCoroutine(RoutineSpawnProcess());
        }

        private IEnumerator RoutineSpawnProcess()
        {
            if (currentSettings.prefab == null) yield break;

            // [최적화] 인스펙터에서 설정한 난이도별 간격 적용
            var wait = new WaitForSeconds(currentSettings.spawnInterval);

            // 1. 초기 스폰 (난이도별 개수 적용)
            SpawnBatch(currentSettings.prefab, currentSettings.initialSpawnCount);

            // 2. 주기적 추가 스폰
            while (GameStatusController.Instance.GameTimer > 0)
            {
                yield return wait;

                if (GameStatusController.Instance.GameTimer <= 0) break;

                SpawnBatch(currentSettings.prefab, 1);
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
