using System.Numerics;
using Raylib_cs;

public partial class Program
{
    enum Ch2Act
    {
        IntroMonologue = 0,   // Độc thoại mở đầu trên nền đen sau đêm trực đường Số 9
        BoardingCutscene = 1, // Cutscene camera lướt từ trạm mưa vào ghế ngồi trên xe buýt 09
        Boarding = 2,         // 22:30 - Rời bến trung tâm, xe còn đông khách đời thường
        CitySuburbs = 3,      // 23:12 - Linh xuống trạm, trên xe chỉ còn bác Ba và Tú trò chuyện
        RaincoatGuest = 4,    // 23:30 - Vị khách áo mưa lên ở trạm cầu kênh tối om
        IllusionShift = 5,    // 00:00 - Ngoái lại thấy khoang xe kéo dãn sâu hun hút
        SurvivalTiming = 6,   // 00:01 - Giai đoạn Red Light / Green Light + căn nhịp thở
        FinalArrival = 7      // 00:15 - Về tới bến cuối & phân nhánh kết thúc
    }

    enum Ch2Ending
    {
        None = 0,
        CaughtInDark = 1,   // Bad Ending 1: Hụt hơi / lỡ nhịp nhìn để thực thể áp sát
        PanicJumpOff = 2,   // Bad Ending 2: Hoảng loạn bấm chuông nhảy xuống giữa đường vắng
        SurvivedToDepot = 3 // Normal/True Ending: Giữ vững nhịp tới khi xe dừng ở bến cuối
    }

    record Ch2BusStop(string NameVi, string NameEn, string TimeText, bool IsGlitched);
    record Ch2StoryBeat(
        Ch2Act Act,
        float TriggerTime,
        string SpeakerVi,
        string SpeakerEn,
        string LineVi,
        string LineEn,
        bool IsBanner = false
    );

    public enum Ch2TransitMode
    {
        Hidden = 0,
        Seated = 1,
        WalkingAisle = 2,
        DoorStep = 3
    }

    public struct Ch2PassengerState
    {
        public Ch2TransitMode Mode;
        public Vector3 Pos;
        public float YawDeg;
        public float WalkPhase;
    }

    // Trạng thái vị trí & animation của 3 khách đời thường + Thực thể áo mưa
    static Ch2PassengerState ch2WorkerState;
    static Ch2PassengerState ch2AuntieState;
    static Ch2PassengerState ch2LinhState;
    static Ch2PassengerState ch2EntityState;
    static bool ch2EntityWalkFinished = false;

    static readonly Ch2BusStop[] ch2Stops =
    [
        new("TRẠM TRUNG TÂM - BẾN THÀNH", "CENTRAL STATION - BEN THANH", "22:30", false),
        new("TRẠM KHU CÔNG NGHIỆP", "INDUSTRIAL PARK STOP", "22:45", false),
        new("NGÃ TƯ HÀNG XANH", "HANG XANH INTERSECTION", "22:58", false),
        new("CẦU BÌNH TRIỆU - QUỐC LỘ 13", "BINH TRIEU BRIDGE - HWY 13", "23:12", false),
        new("CẦU KÊNH RẠCH CŨ (TRẠM TỐI)", "OLD CANAL BRIDGE (DARK STOP)", "23:30", false),
        new("ĐƯỜNG VEN KÊNH - KM 09", "CANAL ROAD - KM 09", "23:48", false),
        new("TRẠM KHÔNG TÊN // KM 09", "UNKNOWN STOP // KM 09", "00:00", true),
        new("BẾN XE NGOẠI Ô (CUỐI TUYẾN)", "SUBURBAN DEPOT (TERMINUS)", "00:15", false)
    ];

    // Chuỗi lời thoại đời thường & diễn biến được giãn nhịp tự nhiên trước 00:00
    static readonly Ch2StoryBeat[] ch2NarrativeBeats =
    [
        // 22:30 - 22:45: Khởi hành từ bến trung tâm
        new(Ch2Act.Boarding, 2.5f, "Tú", "Tu",
            "Mưa dầm từ chiều tới giờ, xe lại cán đinh ngay đoạn không còn tiệm nào mở...",
            "Been drizzling since afternoon, and my tire blew out with every repair shop closed..."),
        new(Ch2Act.Boarding, 11.0f, "Tin nhắn • Mẹ", "SMS • Mom",
            "Mưa gió đi cẩn thận, tới đầu hẻm nhắn mẹ ra mở cổng nha.",
            "Be careful in the rain, text me when you reach the alley so I can unlock the gate.",
            IsBanner: true),
        new(Ch2Act.Boarding, 18.0f, "Cô đi chợ", "Market Auntie",
            "Trời trở gió lạnh ghê, mai chắc mưa lớn tới sáng luôn quá...",
            "This wind turned freezing cold, looks like it'll pour right through morning..."),
        new(Ch2Act.Boarding, 27.0f, "Anh công nhân", "Factory Worker",
            "Cho con xuống trạm Khu Công Nghiệp này bác tài ơi! Chúc bác chạy bình an.",
            "Let me off at the Industrial Park stop, driver! Have a safe shift."),

        // 22:45 - 23:12: Qua khu phố sáng đèn, hành khách thưa dần
        new(Ch2Act.Boarding, 38.0f, "Tú", "Tu",
            "(Tiếng radio đầu xe phát nhỏ bài nhạc vàng cũ, cô bạn ghế trên vẫn cúi bấm điện thoại...)",
            "(An old ballad crackles softly from the front radio while the girl ahead checks her phone...)"),
        new(Ch2Act.Boarding, 50.0f, "Bác Ba (Tài xế)", "Uncle Ba (Driver)",
            "Tới Ngã Tư Hàng Xanh rồi nha chị Hai, coi chừng trơn trượt bậc lên xuống.",
            "Hang Xanh Intersection here, ma'am—watch your step on the wet stairs."),
        new(Ch2Act.Boarding, 63.0f, "Bác Ba (Tài xế)", "Uncle Ba (Driver)",
            "Cầu Bình Triệu rồi cháu gái ơi! Ngủ quên là qua tới bến cuối luôn đó.",
            "Binh Trieu Bridge, miss! Sleep past this and you're riding all the way to the depot."),
        new(Ch2Act.Boarding, 67.0f, "Linh", "Linh",
            "Dạ dạ con xuống liền! Con cảm ơn bác nhiều ạ!",
            "Oh—getting off right now! Thank you so much, sir!"),

        // 23:12 - 23:30: Chỉ còn hai chú cháu trên xe (có chọn hội thoại giống Chapter 1)
        new(Ch2Act.CitySuburbs, 75.0f, "Bác Ba (Tài xế)", "Uncle Ba (Driver)",
            "Chuyến cuối nay vắng quá ha cháu. Giờ này mới đi học hay đi làm về mà trễ vậy?",
            "Awfully quiet last bus tonight. Just getting off school or a late shift?"),

        // 23:30 - 00:00: Biến cố tại trạm cầu kênh tối
        new(Ch2Act.RaincoatGuest, 92.0f, "Tú", "Tu",
            "Ủa... trạm cầu kênh này tối thui có ai đứng đâu mà bác tài lại mở cửa vậy?",
            "Huh... this canal stop is pitch black with nobody waiting. Why did the driver open the door?"),
        new(Ch2Act.RaincoatGuest, 103.0f, "Tú", "Tu",
            "(Tiếng nước từ chiếc áo mưa xanh đen nhỏ xuống sàn sau lưng: tỏng... tỏng... tỏng...)",
            "(Water from the dark raincoat drips onto the floor right behind you: drip... drip... drip...)"),

        new(Ch2Act.IllusionShift, 114.0f, "Tú", "Tu",
            "Đài FM tắt rồi... Sao tự nhiên im re vậy? Mùi bùn kênh ở đâu nồng nặc ngay sau gáy...",
            "The radio cut out... Why did it go dead silent? That smell of canal mud is right behind my neck...")
    ];

    static readonly (string LineVi, string LineEn)[] ch2IntroMonologue =
    [
        ("Sau cái đêm trực ở cửa hàng tiện lợi cuối đường Số 9, tôi cầm 500 nghìn tiền công rời đi ngay lúc 5 giờ sáng và không bao giờ quay lại đó nữa.",
         "After that overnight shift at the convenience store at the end of Road 9, I took the 500k cash at 5 AM and never went back."),
        ("Mấy hôm đầu cứ nhắm mắt là tôi lại nhớ tiếng gõ trên tấm kính lúc 3 giờ sáng... nên tôi vùi đầu vào chạy đồ án trên trường cho quên.",
         "For the first few days, closing my eyes brought back the tapping on the glass at 3 AM... so I buried myself in campus project deadlines to forget."),
        ("Tối nay ở lại phòng lab sửa nốt bài tới hơn 10 giờ đêm, dắt xe ra cổng thì bánh sau lại cán đinh xẹp lép giữa trời mưa dầm.",
         "Tonight I stayed in the lab past 10 PM finishing the build, only to find my rear tire flat in the pouring rain."),
        ("22:25 — Không còn tiệm sửa xe nào mở cửa, tôi đành gửi tạm xe ở trường rồi chạy bộ ra trạm trung tâm, kịp leo lên chuyến buýt số 09 cuối cùng trong ngày.",
         "22:25 — With every repair shop closed, I left my bike on campus and ran to the central stop, barely catching the last Route 09 bus of the night.")
    ];

    // Tham số không gian & cơ chế sinh tồn Tập 2 (đã cân bằng lại nhịp thở)
    const float Ch2NormalBusRearZ = -5.2f;     // Chiều dài khoang sau bình thường
    const float Ch2IllusionBusRearZ = -34.0f;  // Chiều dài khi bẻ gãy không gian (15+ hàng ghế)
    const float Ch2MaxBreath = 100f;           // Thanh nhịp thở / giữ bình tĩnh khi quay đầu
    const float Ch2BreathDrainRate = 13.0f;    // Tốc độ hụt hơi mỗi giây khi ngoái nhìn ra sau (giảm một nửa)
    const float Ch2BreathRecoverRate = 24.0f;  // Tốc độ hồi nhịp thở khi quay mặt về trước
    const float Ch2SurvivalDuration = 85f;     // Thời gian bác tài chạy nước rút qua đoạn sương mù (giây)

    // Trạng thái tiến trình kịch bản Tập 2
    static Ch2Act ch2CurrentAct = Ch2Act.Boarding;
    static Ch2Ending ch2Ending = Ch2Ending.None;
    static int ch2StopIndex = 0;

    // Trạng thái hành khách đời thường theo từng khung giờ
    static bool ch2WorkerOnBus = true;         // 22:30 - 22:45: Anh công nhân
    static bool ch2AuntieOnBus = true;         // 22:30 - 22:58: Cô đi chợ muộn
    static bool ch2LinhOnBus = true;           // 22:30 - 23:12: Linh
    static bool ch2LinhPhoneOn = false;        // 22:45 - 22:55: Linh mở điện thoại nhắn tin
    static bool ch2DriverChoiceDone = false;

    static bool ch2RaincoatBoarded = false;    // Vị khách áo mưa lên xe lúc 23:30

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
        ch2CurrentAct = Ch2Act.IntroMonologue;
        ch2Ending = Ch2Ending.None;
        ch2StopIndex = 0;

        ch2WorkerOnBus = true;
        ch2AuntieOnBus = true;
        ch2LinhOnBus = true;
        ch2LinhPhoneOn = false;
        ch2DriverChoiceDone = false;

        ch2RaincoatBoarded = false;
        ch2EntityWalkFinished = false;

        // Khởi tạo tọa độ ngồi chuẩn trên ghế xe buýt (X > 0: dãy trái, X < 0: dãy phải)
        ch2WorkerState = new Ch2PassengerState
        {
            Mode = Ch2TransitMode.Seated,
            Pos = new Vector3(-0.64f, 0f, 1.95f),
            YawDeg = 0f,
            WalkPhase = 0f
        };
        ch2AuntieState = new Ch2PassengerState
        {
            Mode = Ch2TransitMode.Seated,
            Pos = new Vector3(0.64f, 0f, -0.25f),
            YawDeg = 0f,
            WalkPhase = 0f
        };
        ch2LinhState = new Ch2PassengerState
        {
            Mode = Ch2TransitMode.Seated,
            Pos = new Vector3(0.64f, 0f, 0.88f),
            YawDeg = 0f,
            WalkPhase = 0f
        };
        ch2EntityState = new Ch2PassengerState
        {
            Mode = Ch2TransitMode.Hidden,
            Pos = new Vector3(-1.15f, 0f, 3.22f),
            YawDeg = 90f,
            WalkPhase = 0f
        };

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
        if (isTalking && dialogueStage == 1)
        {
            return HT("Choose a reply ([W/S] + [Enter] or [1/2]).", "Chọn câu trả lời ([W/S] + [Enter] hoặc phím [1/2]).");
        }

        return ch2CurrentAct switch
        {
            Ch2Act.Boarding => HT("Ride the last Route 09 bus home.", "Ngồi chuyến xe buýt 09 cuối cùng về nhà."),
            Ch2Act.CitySuburbs => HT("Chat with Uncle Ba while crossing the suburbs.", "Trò chuyện cùng bác Ba khi xe qua vùng ngoại thành."),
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