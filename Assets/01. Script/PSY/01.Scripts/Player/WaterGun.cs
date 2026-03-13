using UnityEngine;
using UnityEngine.InputSystem;
using PixPlays.ElementalVFX;

namespace ParkSeyang
{
    /// <summary>
    /// 플레이어의 물총 기능을 담당하는 클래스입니다.
    /// 총구 위치(muzzlePoint)를 기준으로 물줄기를 생성하고, 
    /// 카메라 정면의 조준점(targetPoint)을 향해 빔을 쏩니다.
    /// </summary>
    public class WaterGun : MonoBehaviour
    {
        [Header("Beam Settings")]
        [SerializeField] private Transform muzzlePoint;    // 물줄기가 시작될 총구 위치 (오른쪽 하단 추천)
        [SerializeField] private BeamVfx waterBeamPrefab; // 프로젝트 창의 프리팹
        [SerializeField] private float maxDistance = 20.0f;
        [SerializeField] private LayerMask hitLayers;
        [SerializeField] private float beamRadius = 0.5f;

        private BeamVfx beamInstance;      // 씬에 생성된 실제 인스턴스
        private Transform targetPoint;     // 빔이 실시간으로 따라다닐 가상의 조준점
        private bool isSpraying = false;
        private Transform mainCameraTransform;

        private void Start() => InitializeWaterGun();

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                ToggleSpray();
            }

            if (isSpraying == true)
            {
                UpdateTargetPosition();
            }
        }

        private void InitializeWaterGun()
        {
            mainCameraTransform = Camera.main.transform;
            
            // 1. 프리팹을 미리 생성 (총구 위치가 있으면 그 자식으로, 없으면 현재 오브젝트 자식으로)
            CreateBeamInstance();

            // 2. 빔이 조준할 가상의 포인트 생성 (카메라의 직접적인 자식으로 설정하여 정면 유지)
            GameObject dummy = new GameObject("WaterBeam_TargetPoint");
            targetPoint = dummy.transform;
            targetPoint.SetParent(mainCameraTransform); // 카메라 자식으로 두어 정면 조준 유지
        }

        private void CreateBeamInstance()
        {
            if (waterBeamPrefab != null && beamInstance == null)
            {
                // muzzlePoint가 설정되어 있다면 그 위치에서 생성, 아니면 현재 오브젝트(카메라) 위치
                Transform spawnParent = muzzlePoint != null ? muzzlePoint : transform;
                
                beamInstance = Instantiate(waterBeamPrefab, spawnParent);
                
                // 위치와 회전 초기화 (부모 위치에 딱 붙게 함)
                beamInstance.transform.localPosition = Vector3.zero;
                beamInstance.transform.localRotation = Quaternion.identity;
                
                beamInstance.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// 레이캐스트를 통해 조준점 위치를 실시간으로 갱신합니다.
        /// </summary>
        private void UpdateTargetPosition()
        {
            if (targetPoint == null) return;

            // 카메라 정면으로 레이를 쏴서 실제 지형/오브젝트 충돌 지점 파악
            Ray ray = new Ray(mainCameraTransform.position, mainCameraTransform.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, maxDistance, hitLayers))
            {
                targetPoint.position = hit.point;
            }
            else
            {
                targetPoint.position = mainCameraTransform.position + (mainCameraTransform.forward * maxDistance);
            }
        }

        public void ToggleSpray()
        {
            if (beamInstance == null)
            {
                CreateBeamInstance();
            }

            if (isSpraying == false)
            {
                StartSpraying();
            }
            else
            {
                StopSpraying();
            }
        }

        private void StartSpraying()
        {
            if (beamInstance == null) return;

            isSpraying = true;
            beamInstance.gameObject.SetActive(true);

            // [핵심] 빔의 시작점(beamInstance.transform)과 끝점(targetPoint)을 실시간 추적
            VfxData data = new VfxData(beamInstance.transform, targetPoint, 9999f, beamRadius);
            beamInstance.Play(data);
        }

        private void StopSpraying()
        {
            isSpraying = false;
            
            if (beamInstance != null)
            {
                beamInstance.Stop();
                beamInstance = null;

                // 다음 발사를 위해 잠시 후 새로 생성
                Invoke(nameof(CreateBeamInstance), 0.5f);
            }
        }

        public bool IsSpraying => isSpraying;
    }
}
