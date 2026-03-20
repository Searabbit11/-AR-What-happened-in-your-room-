using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Cysharp.Threading.Tasks;
using TMPro;

namespace ParkSeyang
{
    /// <summary>
    /// 글로벌 랭킹(리더보드)을 시각적으로 보여주는 UI 클래스입니다.
    /// 슬롯 배열을 미리 생성하여 효율적으로 갱신합니다.
    /// </summary>
    public sealed class RankingUI : BaseUI
    {
        public override UIType UIType => UIType.Ranking;
        public override bool IsPopup => true;

        [Header("Ranking List (Prefabs/Container)")]
        [SerializeField] private List<RankingSlot> rankingSlots = new List<RankingSlot>();
        [SerializeField] private Button closeButton;

        [Header("Status Feedback")]
        [SerializeField] private TMP_Text loadingText;

        protected override void Awake()
        {
            base.Awake();
            if (closeButton != null) closeButton.onClick.AddListener(Close);
        }

        /// <summary>
        /// 랭킹 창이 열릴 때마다 최신 데이터를 서버에서 가져옵니다.
        /// </summary>
        public override void Open()
        {
            base.Open();
            RefreshRankingList().Forget();
        }

        /// <summary>
        /// 데이터를 가져와 랭킹 리스트를 갱신합니다.
        /// </summary>
        private async UniTask RefreshRankingList()
        {
            // 1. 초기화: 모든 슬롯 비활성화 및 로딩 표시
            foreach (var slot in rankingSlots)
            {
                if (slot != null) slot.Clear();
            }

            if (loadingText != null) 
            {
                loadingText.text = "Loading Rankings...";
                loadingText.gameObject.SetActive(true);
            }

            // 2. RankingManager를 통해 서버 데이터 로드
            var rankings = await RankingManager.Instance.GetTopRankings(rankingSlots.Count);
            
            // [수정] 내 데이터 정보 가져오기 (userId -> userUID 참조 변경)
            string myUid = FirebaseFirestoreManager.Instance.currentData?.userUID ?? string.Empty;

            if (loadingText != null) loadingText.gameObject.SetActive(false);

            // 3. 데이터 바인딩
            if (rankings == null || rankings.Count == 0)
            {
                if (loadingText != null)
                {
                    loadingText.text = "No Rankings Found.";
                    loadingText.gameObject.SetActive(true);
                }
                return;
            }

            for (int i = 0; i < rankings.Count; i++)
            {
                // 리스트 범위를 벗어나지 않도록 방어 코드
                if (i >= rankingSlots.Count) break;

                // [수정] UID 비교를 통해 내 순위인지 판정 (userId -> userUID)
                bool isMe = (rankings[i].userUID == myUid);
                rankingSlots[i].SetData(i + 1, rankings[i], isMe);
            }

            Debug.Log("[RankingUI] 랭킹 리스트 갱신 완료.");
        }

        /// <summary>
        /// 외부에서 갱신이 필요할 때 호출합니다.
        /// </summary>
        public override void Refresh()
        {
            RefreshRankingList().Forget();
        }
    }
}
