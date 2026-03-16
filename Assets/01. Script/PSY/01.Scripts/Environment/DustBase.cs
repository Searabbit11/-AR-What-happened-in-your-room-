using UnityEngine;

namespace ParkSeyang
{
    /// <summary>
    /// 모든 오염물(먼지 3종)의 기본 클래스입니다.
    /// 내구도가 0이 되면 GameStatusController에 점수를 보고하고 제거됩니다.
    /// </summary>
    public class DustBase : MonoBehaviour, ICleanable
    {
        [Header("Settings")]
        [SerializeField] private ContaminationType contaminationType;
        [SerializeField] private float maxDurability = 100f;
        
        [Header("Visuals (Pending)")]
        [SerializeField] private GameObject cleanEffect; 

        private float currentDurability;
        private CleanupHurtBox hurtBox;

        public ContaminationType Type => contaminationType;
        public GameObject GameObject => gameObject;

        private void Start() => InitializeDust();

        private void InitializeDust()
        {
            currentDurability = maxDurability;
            hurtBox = GetComponentInChildren<CleanupHurtBox>();

            if (hurtBox == null)
            {
                Debug.LogError($"[DustBase Error] {gameObject.name}에 CleanupHurtBox가 없습니다!");
                return;
            }
            
            hurtBox.Initialize(this);
        }

        public void OnClean(float power, Vector3 position)
        {
            if (currentDurability <= 0) return;

            currentDurability -= power;

            if (currentDurability <= 0)
            {
                RemoveDust();
            }
        }

        private void RemoveDust()
        {
            // 1. 시스템에 제거 이벤트 전파
            if (CleanupSystem.IsInitialized == true)
            {
                CleanupEvent removeEvent = new CleanupEvent
                {
                    Receiver = this,
                    Power = 0,
                    HitPosition = transform.position
                };
                CleanupSystem.Instance.InvokeRemoveEvent(removeEvent);
            }

            // [정보 허브 연동] 오염물 제거 시 점수 보고 (100점)
            if (GameStatusController.IsInitialized == true)
            {
                GameStatusController.Instance.AddScore(100);
            }

            // 3. 오브젝트 제거
            Destroy(gameObject);
        }
    }
}
