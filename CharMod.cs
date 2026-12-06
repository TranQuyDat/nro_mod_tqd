
using System.Collections;
using UnityEngine;

class CharMod
{
    private Char myChar ;

    public CharMod()
    {
        myChar = Char.myCharz();
        
    }

    public void TeleportTo(int x , int y)
    {
        if(myChar == null) return;
        ModLoader.Instance.StartCoroutine(TeleportRoutine(x,y));
    }

    public void StopMovement()
    {
        Char me = Char.myCharz();
        if (me == null) return;

        me.currentMovePoint = null; // Hủy điểm đến đang tự chạy tới
        me.cvx = 0;                  // Xóa vận tốc ngang
        me.cvy = 0;                  // Xóa vận tốc dọc (nếu đang bay)
        Service.gI().charMove();    // Báo tọa độ dừng lên server
    }

    IEnumerator TeleportRoutine(int x, int y)
    {

        // 1. Cập nhật tọa độ nhân vật tại client
        myChar.cx = x;
        myChar.cy = y;

        // 2. Gửi gói tin báo vị trí mới lên server
        Service.gI().charMove();
        yield return new WaitForSecondsRealtime(0.5f);
        

        // 3. Ép cập nhật thêm một bước nhỏ (thường lệch 1 đơn vị Y) để server xác nhận trạng thái đứng/rơi
        myChar.cx = x;
        myChar.cy = y + 1;
        Service.gI().charMove();
        yield return new WaitForSecondsRealtime(0.5f);

        // 4. Trả lại đúng tọa độ đích
        myChar.cx = x;
        myChar.cy = y;
        Service.gI().charMove();

    }    
}