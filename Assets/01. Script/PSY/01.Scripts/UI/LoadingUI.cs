using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ParkSeyang
{
    /// <summary>
    /// 로딩 씬에서 유저 정보를 불러오는 시각적 연출을 담당하며, 완료 후 로비로 이동하는 UI 클래스입니다.
    /// </summary>
    public class LoadingUI : BaseUI
    {
        public override UIType UIType => UIType.Loading;

        [Header("UI References")]
        [SerializeField] private TMP_Text stateText;          // 상단 상태 텍스트
        [SerializeField] private TMP_Text tipContentText;    // 하단 팁 내용 텍스트
        [SerializeField] private Image loadingIcon;          // 로딩 아이콘 이미지
        [SerializeField] private Animator loadingAnimator;   // 로딩 애니메이터

        [Header("Settings")]
        [SerializeField] private string targetSceneName = "02_TestLobbyScene";
        [SerializeField] private float loadingDuration = 2.0f; // 연출 최소 보장 시간

        private readonly string[] tips = 
        {
            "물탱크 근처로 가면 수분을 보충할 수 있습니다.",
            "오염물의 종류에 따라 정화되는 속도가 다릅니다.",
            "스캔 게이지를 100% 채워야 게임을 시작할 수 있습니다.",
            "먼지는 한 번, 때는 여러 번 물을 맞춰야 사라집니다."
        };

        private void Start()
        {
            InitLoadingUI();
            StartCoroutine(RoutineLoadingProcess());
        }

        private void InitLoadingUI()
        {
            // 팁 텍스트 초기화
            if (tipContentText != null)
            {
                int randomIndex = Random.Range(0, tips.Length);
                tipContentText.text = tips[randomIndex];
            }

            UpdateStateText(0);
        }

        /// <summary>
        /// 데이터 로딩 연출 및 실제 데이터 로드(미래 확장용)를 수행하는 코루틴입니다.
        /// </summary>
        private IEnumerator RoutineLoadingProcess()
        {
            float elapsedTime = 0f;

            // [추후 확장] 실제 Json 데이터 로드 시작 지점
            LoadUserData();

            // 최소 로딩 연출 시간 동안 진행률 업데이트
            while (elapsedTime < loadingDuration)
            {
                elapsedTime += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsedTime / loadingDuration) * 100f;
                
                UpdateStateText(Mathf.FloorToInt(progress));
                yield return null;
            }

            // 100% 도달 및 전환 대기
            UpdateStateText(100);
            yield return new WaitForSeconds(0.5f);

            // GameSceneManager를 통한 안전한 씬 전환
            if (GameSceneManager.Instance != null)
            {
                GameSceneManager.Instance.LoadScene(targetSceneName);
            }
            else
            {
                // 인스턴스가 없을 경우 대비한 폴백 로직
                UnityEngine.SceneManagement.SceneManager.LoadScene(targetSceneName);
            }

            // 씬 전환이 시작되면 UI 닫기
            Close();
        }

        /// <summary>
        /// 실제 유저 정보를 Json 등에서 불러오는 로직이 들어갈 자리입니다.
        /// </summary>
        private void LoadUserData()
        {
            // TODO: JsonDataManager.LoadUserInfo(); 와 같은 로직 연동 예정
            Debug.Log("User data loading sequence initialized...");
        }

        private void UpdateStateText(int progress)
        {
            if (stateText != null)
            {
                stateText.text = $"유저의 정보를 불러오는중... {progress}%";
            }
        }

        // --- BaseUI 추상 메서드 구현 ---

        public override void Open() => gameObject.SetActive(true);

        public override void Close() => gameObject.SetActive(false);

        public override void Refresh() => InitLoadingUI();
    }
}
