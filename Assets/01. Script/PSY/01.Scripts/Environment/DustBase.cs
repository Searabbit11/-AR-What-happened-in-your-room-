using UnityEngine;

namespace ParkSeyang
{
    /// <summary>
    /// 모든 오염물(먼지 3종)의 기본 클래스입니다. (ICombatAgent 계승)
    /// 내구도(Durability)를 가지고 있으며, 0이 되면 제거됩니다.
    /// </summary>
    public class DustBase : MonoBehaviour, ICleanable
    {
        [Header("Settings")]
        [SerializeField] private ContaminationType contaminationType;
        [SerializeField] private float maxDurability = 100f;
        
        [Header("Visuals (Pending)")]
        [SerializeField] private GameObject cleanEffect; // 제거될 때 이펙트

        private float currentDurability;
        private CleanupHurtBox hurtBox;

        public ContaminationType Type => contaminationType;
        public GameObject GameObject => gameObject;

        private void Start() => InitializeDust();

        private void InitializeDust()
        {
            currentDurability = maxDurability;
            
            // 1. 자식이나 자신에게서 CleanupHurtBox를 찾음
            hurtBox = GetComponentInChildren<CleanupHurtBox>();

            // [수정] 자동 추가 대신 명시적 경고 출력 (Loud Fail 정책 적용)
            if (hurtBox == null)
            {
                Debug.LogError($"<color=red>[DustBase Error]</color> {gameObject.name}에 CleanupHurtBox가 없습니다! " +
                               "오염물 제거를 위해 반드시 해당 컴포넌트를 추가해야 합니다.");
                return;
            }
            
            hurtBox.Initialize(this);
        }

        /// <summary>
        /// 세척 시 호출됩니다. (Combat의 TakeDamage 계승)
        /// </summary>
        public void OnClean(float power, Vector3 position)
        {
            if (currentDurability <= 0) return;

            // 세척력만큼 내구도 감소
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

            // 2. [임시 주석] 이펙트 생성 (연출 담당자 작업 대기)
            /*
            if (cleanEffect != null)
            {
                GameObject effect = Instantiate(cleanEffect, transform.position, Quaternion.identity);
                Destroy(effect, 2.0f);
            }
            */

            // 3. 오브젝트 제거
            Destroy(gameObject);
        }
    }
}
