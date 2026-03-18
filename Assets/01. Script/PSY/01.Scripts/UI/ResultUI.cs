using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ParkSeyang
{
    /// <summary>
    /// 게임 종료 후 결과(최종 점수)를 보여주고 재시작 또는 로비 이동을 처리하는 UI입니다.
    /// </summary>
    public class ResultUI : BaseUI
    {
        public override UIType UIType => UIType.Result;
        public override bool IsPopup => true;

        [Header("UI Components")]
        [SerializeField] private TMP_Text finalScoreText;
        [SerializeField] private Button menuButton;
        [SerializeField] private Button restartButton;

        protected override void Awake()
        {
            base.Awake();
            InitButtonEvents();
        }

        private void InitButtonEvents()
        {
            if (menuButton != null)
                menuButton.onClick.AddListener(OnMenuClick);

            if (restartButton != null)
                restartButton.onClick.AddListener(OnRestartClick);
        }

        public override void Open()
        {
            base.Open();
            
            // [데이터 로드] 최종 점수 반영
            if (GameStatusController.Instance != null)
            {
                finalScoreText.text = $"Score : {GameStatusController.Instance.CurrentScore}";
            }
        }

        /// <summary>
        /// 로비로 돌아가기 버튼 클릭 시 호출
        /// </summary>
        private void OnMenuClick()
        {
            if (GameSceneManager.Instance != null)
            {
                // 1. 현재 UI 비활성화
                UIManager.Instance.SetUIActive(UIType.Result, false);
                
                // 2. 로비 씬으로 이동 (GameSceneManager 내 ToLobby 또는 유사 메서드 활용)
                GameSceneManager.Instance.ToLobby();
                
                // 3. 로비 UI 활성화는 로비 씬 로드 시 UIManager나 LobbyUI에서 자동 처리됨
            }
        }

        /// <summary>
        /// 게임 재시작 버튼 클릭 시 호출
        /// </summary>
        private void OnRestartClick()
        {
            // 1. 현재 결과 UI 끄기
            UIManager.Instance.SetUIActive(UIType.Result, false);

            // 2. 데이터 초기화 (150초, 물 100%)
            if (GameStatusController.Instance != null)
            {
                GameStatusController.Instance.ResetStatus(InGameSystem.DEFAULT_GAME_DURATION, InGameSystem.MAX_WATER_CAPACITY);
            }

            // 3. 인게임 시스템을 카운트다운 상태로 되돌림
            if (InGameSystem.Instance != null)
            {
                InGameSystem.Instance.ChangeState<CountdownState>();
            }
            
            Debug.Log("[ResultUI] Game Restarted. Transitioning to CountdownState.");
        }
    }
}
