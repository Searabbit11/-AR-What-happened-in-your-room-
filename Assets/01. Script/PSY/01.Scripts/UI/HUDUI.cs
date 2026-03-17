using UnityEngine;

namespace ParkSeyang
{
    /// <summary>
    /// 인게임 HUD(시간, 점수, 물 게이지 등)를 관리하는 UI입니다.
    /// </summary>
    public class HUDUI : BaseUI
    {
        public override UIType UIType => UIType.HUD;
        public override bool IsPopup => false;

        public override void Refresh()
        {
            // TODO: 게임 상태에 따른 데이터 갱신 로직 추가
        }
    }
}
