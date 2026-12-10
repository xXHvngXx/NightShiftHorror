using System.Numerics;
using Raylib_cs;

partial class Program
{
    enum Ch2Act
    {
        Boarding = 0,       // 22:45 - Lên xe tại trạm trung tâm, nhắn tin báo về nhà
        CitySuburbs = 1,    // 23:10 - Rời phố sáng, Linh xuống trạm
        RaincoatGuest = 2,  // 23:30 - Vị khách áo mưa lên ở trạm cầu kênh tối om
        IllusionShift = 3,  // 00:00 - Ngoái lại thấy khoang xe kéo dãn sâu hun hút
        SurvivalTiming = 4, // 00:01 - Giai đoạn Red Light / Green Light + căn nhịp thở
        FinalArrival = 5    // 00:15 - Về tới bến cuối & phân nhánh kết thúc
    }

    enum Ch2Ending
    {
        None = 0,
        CaughtInDark = 1,   // Bad Ending 1: Hụt hơi / lỡ nhịp nhìn để thực thể áp sát
        PanicJumpOff = 2,   // Bad Ending 2: Hoảng loạn bấm chuông nhảy xuống giữa đường vắng
        SurvivedToDepot = 3 // Normal/True Ending: Giữ vững nhịp tới khi xe dừng ở bến cuối
    }

    record Ch2BusStop(string NameVi, string NameEn, string TimeText, bool IsGlitched);
    record Ch2StoryBeat(Ch2Act Act, float TriggerTime, string SpeakerVi, string SpeakerEn, string LineVi, string LineEn);

    static readonly Ch2BusStop[] ch2Stops =
    [
        new("TRẠM TRUNG TÂM - BẾN THÀNH", "CENTRAL STATION - BEN THANH", "22:45", false),
        new("NGÃ TƯ HÀNG XANH", "HANG XANH INTERSECTION", "22:58", false),
        new("CẦU BÌNH TRIỆU - QUỐC LỘ 13", "BINH TRIEU BRIDGE - HWY 13", "23:10", false),
        new("CẦU KÊNH RẠCH CŨ (TRẠM TỐI)", "OLD CANAL BRIDGE (DARK STOP)", "23:30", false),
        new("ĐƯỜNG VEN KÊNH - KM 09", "CANAL ROAD - KM 09", "23:48", false),
        new("TRẠM KHÔNG TÊN // KM 09", "UNKNOWN STOP // KM 09", "00:00", true),
        new("BẾN XE NGOẠI Ô (CUỐI TUYẾN)", "SUBURBAN DEPOT (TERMINUS)", "00:15", false)
    ];

    // Chuỗi lời thoại & diễn biến tự động theo nhịp thời gian trước 00:00
    static readonly Ch2StoryBeat[] ch2NarrativeBeats =
    [
        new(Ch2Act.Boarding, 1.5f, "Tú", "Tu",
            "Mưa dầm từ chiều tới giờ, xe lại cán đinh ngay đoạn không còn tiệm nào mở...",
            "Been drizzling since afternoon, and my tire blew out with every repair shop closed..."),
        new(Ch2Act.Boarding, 6.5f, "Tú", "Tu",
            "May mà gửi kịp ở bãi bệnh viện rồi bắt được chuyến 09 cuối. Pin còn đúng 14%.",
            "Lucky I parked at the hospital lot and caught the last Route 09 bus. Battery's down to 14%."),
        new(Ch2Act.Boarding, 12.0f, "Tin nhắn • Mẹ", "SMS • Mom",
            "\"Mưa gió đi cẩn thận, tới đầu hẻm nhắn mẹ ra mở cổng nha.\"",
            "\"Be careful in the rain, text me when you reach the alley so I can unlock the gate.\""),

        new(Ch2Act.CitySuburbs, 19.0f, "Bác Ba (Tài xế)", "Uncle Ba (Driver)",
            "Còn mình cháu về tới bến cuối hả? Ngồi chắc tay nha, đoạn ven kênh tối nay sương dày lắm.",
            "Just you left heading to the last stop? Hold tight, the fog along the canal road is thick tonight."),
        new(Ch2Act.CitySuburbs, 25.0f, "Tú", "Tu",
            "Dạ, cháu xuống ngay trạm cuối bến xe ạ.",
            "Yes sir, I'm getting off right at the final depot."),

        new(Ch2Act.RaincoatGuest, 32.0f, "Tú", "Tu",
            "Ủa... trạm cầu kênh này tối thui có ai đứng đâu mà bác tài lại mở cửa vậy?",
            "Huh... this canal stop is pitch black with nobody waiting. Why did the driver open the door?"),
        new(Ch2Act.RaincoatGuest, 38.0f, "Tú", "Tu",
            "(Tiếng nước từ chiếc áo mưa xanh đen nhỏ xuống sàn sau lưng: tỏng... tỏng... tỏng...)",
            "(Water from the dark raincoat drips onto the floor right behind you: drip... drip... drip...)"),

        new(Ch2Act.IllusionShift, 45.0f, "Tú", "Tu",
            "Đài FM tắt rồi... Sao tự nhiên im re vậy? Mùi bùn kênh ở đâu nồng nặc ngay sau gáy...",
            "The radio cut out... Why did it go dead silent? That smell of canal mud is right behind my neck...")
    ];

    // Tham số không gian & cơ chế sinh tồn Tập 2
    const float Ch2NormalBusRearZ = -5.2f;     // Chiều dài khoang sau bình thường
    const float Ch2IllusionBusRearZ = -34.0f;  // Chiều dài khi bẻ gãy không gian (15+ hàng ghế)
    const float Ch2MaxBreath = 100f;           // Thanh nhịp thở / giữ bình tĩnh khi quay đầu
    const float Ch2BreathDrainRate = 26f;      // Tốc độ hụt hơi mỗi giây khi ngoái nhìn ra sau
    const float Ch2BreathRecoverRate = 18f;    // Tốc độ hồi nhịp thở khi quay mặt về trước
    const float Ch2SurvivalDuration = 85f;     // Thời gian bác tài chạy nước rút qua đoạn sương mù (giây)

    // Trạng thái tiến trình kịch bản Tập 2
    static Ch2Act ch2CurrentAct = Ch2Act.Boarding;
    static Ch2Ending ch2Ending = Ch2Ending.None;
    static int ch2StopIndex = 0;
    static bool ch2LinhOnBus = true;           // Linh ngồi phía trước ở Chặng 1, xuống xe ở Chặng 2
    static bool ch2RaincoatBoarded = false;    // Vị khách áo mưa lên xe ở Chặng 3

    static float ch2CurrentBusRearZ = Ch2NormalBusRearZ;
    static float ch2IllusionBlend = 0f;        // 0 = xe bình thường, 1 = hành lang ghế kéo dài
    static float ch2EntityZ = -4.6f;           // Tọa độ Z của thực thể áo mưa trong khoang xe
    static float ch2Breath = Ch2MaxBreath;
    static bool ch2IsLookingBack = false;
    static bool ch2IsExhausted = false;        // Bị hụt hơi, buộc phải quay mặt về trước
    static bool ch2LightsFlickerOff = false;   // Đèn trần đang tắt phụt (thực thể vẫn đi được dù đang nhìn)
    static float ch2SurvivalTimer = 0f;

    static void ResetChapter2Story()
    {
        ch2CurrentAct = Ch2Act.Boarding;
        ch2Ending = Ch2Ending.None;
        ch2StopIndex = 0;
        ch2LinhOnBus = true;
        ch2RaincoatBoarded = false;
        ch2CurrentBusRearZ = Ch2NormalBusRearZ;
        ch2IllusionBlend = 0f;
        ch2EntityZ = -4.6f;
        ch2Breath = Ch2MaxBreath;
        ch2IsLookingBack = false;
        ch2IsExhausted = false;
        ch2LightsFlickerOff = false;
        ch2SurvivalTimer = 0f;
    }

    static string GetCh2Objective()
    {
        return ch2CurrentAct switch
        {
            Ch2Act.Boarding => HT("Ride the last Route 09 bus home.", "Ngồi chuyến xe buýt 09 cuối cùng về nhà."),
            Ch2Act.CitySuburbs => HT("The bus is leaving the city lights behind.", "Xe đang rời khỏi khu phố sáng đèn."),
            Ch2Act.RaincoatGuest => HT("Someone boarded at the dark canal stop. Stay calm.", "Có người vừa lên ở trạm cầu kênh tối. Giữ bình tĩnh."),
            Ch2Act.IllusionShift => HT("Something feels wrong behind you. Hold Right-Click to look back.", "Sau lưng có cảm giác bất thường. Giữ Chuột Phải để ngoái lại."),
            Ch2Act.SurvivalTiming => HT("Hold Right-Click to freeze it. Release to catch your breath.", "Giữ Chuột Phải để ghìm chân nó. Nhả ra để lấy lại nhịp thở."),
            Ch2Act.FinalArrival => HT("The depot lights are ahead. Hold on!", "Ánh đèn bến cuối đã hiện ra. Cố giữ vững!"),
            _ => ""
        };
    }

    static (string Title, string Body) GetCh2EndingText(Ch2Ending ending)
    {
        return ending switch
        {
            Ch2Ending.CaughtInDark => (
                HT("ENDING 1: LOST IN THE AISLE", "KẾT THÚC 1: LẠC GIỮA LỐI ĐI"),
                HT("You ran out of breath as the fluorescent tube died. When the light flickered back on, the endless seats were gone—and the wet raincoat stood right behind your shoulder.",
                   "Bạn hụt hơi đúng lúc bóng đèn trần tắt phụt. Khi ánh sáng nháy bật trở lại, dãy ghế dài hun hút đã biến mất—và chiếc áo mưa ướt sũng đứng sát ngay sau vai bạn.")
            ),
            Ch2Ending.PanicJumpOff => (
                HT("ENDING 2: WRONG STOP", "KẾT THÚC 2: XUỐNG NHẦM TRẠM"),
                HT("You slammed the stop bell and bolted into the dark canal road. The bus taillights vanished into the fog, leaving you alone with the sound of wet footsteps behind you.",
                   "Bạn đập chuông liên hồi rồi lao xuống đoạn đường ven kênh tối om. Đèn hậu xe buýt khuất hẳn trong sương mù, để lại bạn một mình cùng tiếng bước chân ướt sũng phía sau.")
            ),
            Ch2Ending.SurvivedToDepot => (
                HT("ENDING 3: END OF THE LINE", "KẾT THÚC 3: BẾN CUỐI"),
                HT("The bus screeched to a halt under the yellow lights of the depot. The back row was completely empty—save for a dark puddle of canal water dripping onto the floor.",
                   "Chiếc xe phanh kít dưới ánh đèn vàng của bến cuối. Băng ghế sau trống trơn—chỉ còn một vũng nước bùn kênh đọng lại trên sàn xe.")
            ),
            _ => ("", "")
        };
    }
}