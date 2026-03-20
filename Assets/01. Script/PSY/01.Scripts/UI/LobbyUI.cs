using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Cysharp.Threading.Tasks;

namespace ParkSeyang
{
    /// <summary>
    /// 로비 화면의 메인 로직, 스테이지 선택, 랭킹 시스템 연동을 관리하는 UI 클래스입니다.
    /// </summary>
    public sealed class LobbyUI : BaseUI
    {
        public override UIType UIType => UIType.Lobby;
        public override bool IsPopup => false;

        [Header("Main Menu Elements")]
        [SerializeField] private GameObject lobbyMainContent;
        [SerializeField] private TMP_Text userIdText;
        [SerializeField] private Button gameStartButton;
        [SerializeField] private Button rankingButton;

        [Header("Sub Panels")]
        [SerializeField] private GameObject stageSelectionPanel;
        [SerializeField] private GameObject rankingPanel;

        [Header("Ranking List (Top 15)")]
        [Tooltip("랭킹 슬롯들이 들어있는 그리드 그룹입니다.")]
        [SerializeField] private GridLayoutGroup rankingGrid; 
        
        [Tooltip("인스펙터에서 직접 넣거나, 없으면 rankingGrid 하위에서 자동으로 수집합니다.")]
        [SerializeField] private List<RankingSlot> rankingSlots = new List<RankingSlot>();
        
        [SerializeField] private TMP_Text rankingLoadingText;

        private bool isRankingLoading = false;

        [Header("Difficulty Buttons")]
        [SerializeField] private Button easyButton;
        [SerializeField] private Button normalButton;
        [SerializeField] private Button hardButton;

        [Header("Close Buttons")]
        [SerializeField] private Button stageCloseButton;
        [SerializeField] private Button rankingCloseButton; // X 버튼

        protected override void Start()
        {
            base.Start();
            InitButtonEvents();
            CloseAllSubPanels();
        }

        private void InitButtonEvents()
        {
            if (gameStartButton != null) gameStartButton.onClick.AddListener(OnGameStartClick);
            if (rankingButton != null) rankingButton.onClick.AddListener(OnRankingClick);

            if (easyButton != null) easyButton.onClick.AddListener(() => OnDifficultySelected(0));
            if (normalButton != null) normalButton.onClick.AddListener(() => OnDifficultySelected(1));
            if (hardButton != null) hardButton.onClick.AddListener(() => OnDifficultySelected(2));

            if (stageCloseButton != null) stageCloseButton.onClick.AddListener(CloseAllSubPanels);
            if (rankingCloseButton != null) rankingCloseButton.onClick.AddListener(CloseAllSubPanels);
        }

        private void CloseAllSubPanels()
        {
            if (stageSelectionPanel != null) stageSelectionPanel.SetActive(false);
            if (rankingPanel != null) rankingPanel.SetActive(false);
            
            // [추가] 패널을 닫을 때 로딩 상태를 확실히 초기화하여 다음 진입을 보장합니다.
            isRankingLoading = false;

            if (lobbyMainContent != null) lobbyMainContent.SetActive(true);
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
            if (lobbyMainContent != null) lobbyMainContent.SetActive(false);
            if (stageSelectionPanel != null) stageSelectionPanel.SetActive(true);
        }

        private async void OnRankingClick()
        {
            if (isRankingLoading == true) return;

            if (lobbyMainContent != null) lobbyMainContent.SetActive(false);
            if (rankingPanel != null) rankingPanel.SetActive(true);

            await RefreshRankingBoard();
        }

        private async UniTask RefreshRankingBoard()
        {
            isRankingLoading = true;

            try
            {
                // [지능형 수집] 리스트가 비어있을 때만 그리드 하위에서 자동으로 가져옵니다.
                if (rankingSlots.Count == 0 && rankingGrid != null)
                {
                    rankingSlots.AddRange(rankingGrid.GetComponentsInChildren<RankingSlot>(true));
                    Debug.Log($"[LobbyUI] {rankingSlots.Count}개의 랭킹 슬롯을 자동 수집했습니다.");
                }

                // 슬롯 초기화
                foreach (var slot in rankingSlots) if (slot != null) slot.Clear();
                
                if (rankingLoadingText != null) 
                {
                    rankingLoadingText.text = "Loading Leaderboard...";
                    rankingLoadingText.gameObject.SetActive(true);
                }

                // RankingManager를 통해 Top 15위 데이터 로드
                var rankings = await RankingManager.Instance.GetTopRankings(15);
                string myUid = FirebaseFirestoreManager.Instance.currentData?.userUID ?? string.Empty;

                if (rankingLoadingText != null) rankingLoadingText.gameObject.SetActive(false);

                if (rankings == null || rankings.Count == 0)
                {
                    if (rankingLoadingText != null)
                    {
                        rankingLoadingText.text = "No Rankings Data.";
                        rankingLoadingText.gameObject.SetActive(true);
                    }
                    return;
                }

                // 데이터 바인딩
                for (int i = 0; i < rankings.Count; i++)
                {
                    if (i >= rankingSlots.Count) break;

                    bool isMe = (rankings[i].userUID == myUid);
                    rankingSlots[i].SetData(i + 1, rankings[i], isMe);
                }

                Debug.Log("[LobbyUI] Leaderboard updated successfully.");
            }
            finally
            {
                isRankingLoading = false;
            }
        }

        private void OnDifficultySelected(int difficultyIndex)
        {
            if (GameStatusController.Instance != null)
            {
                GameStatusController.Instance.SelectedDifficulty = (DifficultyLevel)difficultyIndex;
            }

            if (GameSceneManager.Instance != null)
            {
                GameSceneManager.Instance.ToGame();
            }
        }

        #endregion

        private void OnEnable()
        {
            if (FirebaseFirestoreManager.Instance != null)
                FirebaseFirestoreManager.Instance.OnDataUpdated += Refresh;
        }

        private void OnDisable()
        {
            if (FirebaseFirestoreManager.Instance != null)
                FirebaseFirestoreManager.Instance.OnDataUpdated -= Refresh;
        }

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
                var data = FirebaseFirestoreManager.Instance.currentData;
                userIdText.text = (data != null && string.IsNullOrEmpty(data.userName) == false) ? data.userName : "Loading...";
            }
        }
    }
}
