using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ParkSeyang
{
    /// <summary>
    /// 로비 화면의 메인 로직, 스테이지 선택, 랭킹 시스템 연동을 관리하는 UI 클래스입니다.
    /// 패널 활성화 시 기기 해상도에 맞춰 CanvasScaler의 Match 값을 동적으로 제어합니다.
    /// </summary>
    public class LobbyUI : BaseUI
    {
        public override UIType UIType => UIType.Lobby;

        [Header("Main Lobby Buttons")]
        [SerializeField] private Button gameStartButton;
        [SerializeField] private Button rankingButton;
        [SerializeField] private Button helpButton;
        
        [Header("Sub Panels (Objects)")]
        [SerializeField] private GameObject stageSelectionPanel; // Stage selection 객체
        [SerializeField] private GameObject rankingPanel;        // Ranking 객체
        [SerializeField] private GameObject helpPanel;           // Help Tap 객체
        
        [Header("Stage Selection Buttons")]
        [SerializeField] private Button easyButton;
        [SerializeField] private Button normalButton;
        [SerializeField] private Button hardButton;
        [SerializeField] private Button stageCloseButton;       // 스테이지 창 X 버튼

        [Header("Ranking Buttons")]
        [SerializeField] private Button rankingCloseButton;     // 랭킹 창 X 버튼

        [Header("Help tap")]
        [SerializeField] private Button helpCloseButton;        // 도움말 창 X 버튼
        
        [Header("User Info (Legacy)")]
        [SerializeField] private TMP_Text userIdText;

        private void OnEnable()
        {
            if (FirebaseFirestoreManager.Instance != null)
            {
                FirebaseFirestoreManager.Instance.OnDataUpdated += Refresh;
            }
        }

        private void OnDisable()
        {
            if (FirebaseFirestoreManager.Instance != null)
            {
                FirebaseFirestoreManager.Instance.OnDataUpdated -= Refresh;
            }
        }

        protected override void Start()
        {
            base.Start();
            InitButtonEvents();
            CloseAllSubPanels();
        }

        private void InitButtonEvents()
        {
            // 메인 로비 버튼 이벤트
            if (gameStartButton != null)
                gameStartButton.onClick.AddListener(OnGameStartClick);

            if (rankingButton != null)
                rankingButton.onClick.AddListener(OnRankingClick);

            if (helpButton != null)
                helpButton.onClick.AddListener(OnHelpClick);
            
            // 난이도 선택 버튼 이벤트
            if (easyButton != null) easyButton.onClick.AddListener(() => OnDifficultySelected(0));
            if (normalButton != null) normalButton.onClick.AddListener(() => OnDifficultySelected(1));
            if (hardButton != null) hardButton.onClick.AddListener(() => OnDifficultySelected(2));

            // 닫기 버튼 이벤트
            if (stageCloseButton != null)
                stageCloseButton.onClick.AddListener(CloseAllSubPanels);

            if (rankingCloseButton != null)
                rankingCloseButton.onClick.AddListener(CloseAllSubPanels);
            
            if (helpCloseButton != null)
                helpCloseButton.onClick.AddListener(CloseAllSubPanels);
        }

        /// <summary>
        /// 모든 서브 패널을 끄고 메인 로비 상태로 돌아오며, 캔버스 매치 값을 기본값으로 복구합니다.
        /// </summary>
        private void CloseAllSubPanels()
        {
            if (stageSelectionPanel != null) stageSelectionPanel.SetActive(false);
            if (rankingPanel != null) rankingPanel.SetActive(false);
            if (helpPanel != null) helpPanel.SetActive(false);
            
            SetMainButtonsActive(true);
        }

        private void SetMainButtonsActive(bool isActive)
        {
            if (gameStartButton != null) gameStartButton.gameObject.SetActive(isActive);
            if (rankingButton != null) rankingButton.gameObject.SetActive(isActive);
        }

        #region Interaction Methods

        private void OnGameStartClick()
        {
            SetMainButtonsActive(false);

            if (stageSelectionPanel != null)
            {
                stageSelectionPanel.SetActive(true);
            }
        }

        private void OnRankingClick()
        {
            // [수정] 통합 UIManager를 통해 RankingUI를 엽니다.
            if (UIManager.Instance != null)
            {
                UIManager.Instance.SetUIActive(UIType.Ranking, true);
            }
        }

<<<<<<< Updated upstream
        private void OnHelpClick()
        {
            SetMainButtonsActive(false);

            if (helpPanel != null)
            {
                helpPanel.SetActive(true);
            }
        }
        
        private void RefreshRankingData() => 
            Debug.Log("[LobbyUI] Requesting ranking data refresh from Firestore...");

=======
>>>>>>> Stashed changes
        private void OnDifficultySelected(int difficultyIndex)
        {
            Debug.Log($"[LobbyUI] Difficulty {difficultyIndex} Selected. Transitioning to Game Scene.");

            if (GameStatusController.Instance != null)
            {
                // [참고] DifficultyLevel enum 타입 캐스팅 확인 필요
                GameStatusController.Instance.SelectedDifficulty = (DifficultyLevel)difficultyIndex;
            }

            if (GameSceneManager.Instance != null)
            {
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.SetUIActive(UIType.Lobby, false);
                }

                GameSceneManager.Instance.ToGame();
            }
        }

        #endregion

        // --- BaseUI 추상 메서드 구현 ---

        public override void Open()
        {
            base.Open();
            CloseAllSubPanels();
            Refresh();
        }

        public override void Close()
        {
            CloseAllSubPanels();
            gameObject.SetActive(false);
        }

        public override void Refresh()
        {
            if (userIdText != null)
            {
                // [수정] 고도화된 매니저에서 실제 유저의 이름을 가져와서 출력합니다.
                var data = FirebaseFirestoreManager.Instance.currentData;
                if (data != null && string.IsNullOrEmpty(data.userName) == false)
                {
                    userIdText.text = data.userName;
                }
                else
                {
<<<<<<< Updated upstream
                    // 데이터가 없는 경우 기본값 혹은 로딩 중 표시
                    userIdText.text = "익명";
=======
                    userIdText.text = "Loading...";
>>>>>>> Stashed changes
                }
            }
        }
    }
}
