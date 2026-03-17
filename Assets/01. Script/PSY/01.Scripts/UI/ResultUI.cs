using UnityEngine;

namespace ParkSeyang
{
    /// <summary>
    /// 게임 종료 후 결과(점수 등)를 표시하는 UI입니다.
    /// </summary>
    public class ResultUI : BaseUI
    {
        public override UIType UIType => UIType.Result;
        public override bool IsPopup => true;

        public override void Refresh()
        {
            // TODO: 최종 점수 및 결과 데이터 연동
        }
    }
}
