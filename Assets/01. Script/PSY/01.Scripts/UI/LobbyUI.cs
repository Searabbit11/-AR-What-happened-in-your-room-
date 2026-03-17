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

        [Header("Canvas Scaling Control")]
        [Tooltip("MainUICanvas에 부착된 CanvasScaler를 연결하세요.")]
        [SerializeField] private CanvasScaler mainCanvasScaler;
        [SerializeField] private float defaultMatchValue = 0.5f;
        [SerializeField] private float expandedMatchValue = 0f; // 0: Width (해상도 대응용)

        [Header("Main Lobby Buttons")]
        [SerializeField] private Button gameStartButton;
        [SerializeField] private Button rankingButton;

        [Header("Sub Panels (Objects)")]
        [SerializeField] private GameObject stageSelectionPanel; // Stage selection 객체
        [SerializeField] private GameObject rankingPanel;        // Ranking 객체

        [Header("Stage Selection Buttons")]
        [SerializeField] private Button easyButton;
        [SerializeField] private Button normalButton;
        [SerializeField] private Button hardButton;
        [SerializeField] private Button stageCloseButton;       // 스테이지 창 X 버튼

        [Header("Ranking Buttons")]
        [SerializeField] private Button rankingCloseButton;     // 랭킹 창 X 버튼

        [Header("User Info (Legacy)")]
        [SerializeField] private Text userIdText;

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

            // 난이도 선택 버튼 이벤트
            if (easyButton != null) easyButton.onClick.AddListener(() => OnDifficultySelected(0));
            if (normalButton != null) normalButton.onClick.AddListener(() => OnDifficultySelected(1));
            if (hardButton != null) hardButton.onClick.AddListener(() => OnDifficultySelected(2));

            // 닫기 버튼 이벤트
            if (stageCloseButton != null)
                stageCloseButton.onClick.AddListener(CloseAllSubPanels);

            if (rankingCloseButton != null)
                rankingCloseButton.onClick.AddListener(CloseAllSubPanels);
        }

        /// <summary>
        /// 모든 서브 패널을 끄고 메인 로비 상태로 돌아오며, 캔버스 매치 값을 기본값으로 복구합니다.
        /// </summary>
        private void CloseAllSubPanels()
        {
            if (stageSelectionPanel != null) stageSelectionPanel.SetActive(false);
            if (rankingPanel != null) rankingPanel.SetActive(false);
            
            // [복구] 창을 닫을 때 캔버스 스케일링 값을 다시 기본값(0.5)으로 되돌림
            UpdateCanvasMatch(defaultMatchValue);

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

            // [해상도 대응] 스테이지 선택 창이 잘리지 않도록 Match Width(0)로 변경
            UpdateCanvasMatch(expandedMatchValue);

            if (stageSelectionPanel != null)
            {
                stageSelectionPanel.SetActive(true);
            }
        }

        private void OnRankingClick()
        {
            SetMainButtonsActive(false);

            // [해상도 대응] 랭킹 창이 잘리지 않도록 Match Width(0)로 변경
            UpdateCanvasMatch(expandedMatchValue);

            if (rankingPanel != null)
            {
                rankingPanel.SetActive(true);
            }

            RefreshRankingData();
        }

        /// <summary>
        /// CanvasScaler의 matchWidthOrHeight 값을 안전하게 변경합니다.
        /// </summary>
        private void UpdateCanvasMatch(float value)
        {
            if (mainCanvasScaler != null)
            {
                mainCanvasScaler.matchWidthOrHeight = value;
            }
        }

        private void RefreshRankingData() => 
            Debug.Log("[LobbyUI] Requesting ranking data refresh from Firestore...");

        private void OnDifficultySelected(int difficultyIndex)
        {
            Debug.Log($"[LobbyUI] Difficulty {difficultyIndex} Selected. Transitioning to Game Scene.");

            // [추가] 선택한 난이도를 전역 시스템에 저장
            if (GameStatusController.Instance != null)
            {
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
            gameObject.SetActive(true);
            CloseAllSubPanels();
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
                userIdText.text = "Player_ZeroDarkMos"; 
            }
        }
    }
}
