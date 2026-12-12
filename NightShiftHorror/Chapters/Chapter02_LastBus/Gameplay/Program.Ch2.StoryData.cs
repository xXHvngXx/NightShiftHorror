using System.Numerics;
using Raylib_cs;

public partial class Program
{
    enum Ch2Act
    {
        IntroMonologue = 0,   // Độc thoại mở đầu trên nền đen sau đêm trực đường Số 9
        BoardingCutscene = 1, // Cutscene camera lướt từ trạm mưa vào ghế ngồi trên xe buýt 09
        Boarding = 2,         // 22:30 - Rời bến trung tâm, soi vé xe & nhắn tin Zalo với Mẹ
        CitySuburbs = 3,      // 23:12 - Linh xuống trạm, bác Ba kể chuyện vùng kênh & Tú ngủ thiếp
        RaincoatGuest = 4,    // 23:30 - Vị khách áo mưa lên ở trạm cầu kênh tối om
        Investigation = 5,    // 23:45 - Tú đứng dậy hỏi bác Ba & điều tra băng ghế cuối
        IllusionShift = 6,    // 00:00 - Không gian khoang xe kéo dãn sâu hun hút
        SurvivalTiming = 7,   // 00:01 - Sinh tồn 2 đợt (Đèn đỏ/xanh + Cuộc gọi giả giọng Mẹ)
        FinalArrival = 8      // 00:15 - Về tới bến cuối & phân nhánh kết thúc
    }

    enum Ch2Ending
    {
        None = 0,
        CaughtInDark = 1,    // Bad Ending 1: Hụt hơi / lỡ nhịp nhìn -> Jumpscare cận cảnh
        PanicJumpOff = 2,    // Bad Ending 2: Hoảng loạn bấm chuông nhảy xuống giữa đường vắng
        SurvivedToDepot = 3, // Normal Ending: Sống sót tới bến cuối nhưng bỏ sót manh mối
        TrueEnding = 4       // True Ending: Đủ 3 manh mối (Soi vé + Nhặt báo 2018 + Dập cuộc gọi giả)
    }

    record Ch2BusStop(string NameVi, string NameEn, string TimeText, bool IsGlitched);
    record Ch2StoryBeat(
        Ch2Act Act,
        float ActTime,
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

    // Mốc thời gian tính theo ch2ActTimer của từng Act riêng biệt
    static readonly Ch2StoryBeat[] ch2NarrativeBeats =
    [
        // === ACT: Boarding (0s -> 66s) ===
        new(Ch2Act.Boarding, 2.2f, "Tú", "Tu",
            "Mưa dầm từ chiều tới giờ, xe lại cán đinh ngay đoạn không còn tiệm nào mở... May mà còn kịp chuyến 09 cuối.",
            "Been drizzling all evening, and my tire blew out with every shop closed... Lucky I caught the last Route 09."),
        new(Ch2Act.Boarding, 10.5f, "Tin nhắn • Mẹ", "SMS • Mom",
            "Mưa gió đi cẩn thận, tới đầu hẻm nhắn mẹ ra mở cổng nha con.",
            "Be careful in the rain, text me when you reach the alley so I can unlock the gate.",
            IsBanner: true),
        new(Ch2Act.Boarding, 16.5f, "Tú", "Tu",
            "(Điện thoại rung nhẹ tin nhắn của Mẹ. Nhân tiện lấy tờ vé giấy trong túi ra xem thử tuyến này còn mấy trạm...)",
            "(Your phone buzzes with Mom's message. Might as well check the paper bus ticket in your pocket for the remaining stops...)"),
        new(Ch2Act.Boarding, 26.0f, "Anh công nhân", "Factory Worker",
            "Cho con xuống trạm Khu Công Nghiệp này bác tài ơi! Chúc bác chạy bình an.",
            "Let me off at the Industrial Park stop, driver! Have a safe shift."),
        new(Ch2Act.Boarding, 38.0f, "Tú", "Tu",
            "(Tiếng radio đầu xe phát nhỏ bài nhạc vàng cũ, cô bạn ghế trên vẫn cúi bấm điện thoại...)",
            "(An old ballad crackles softly from the front radio while the girl ahead checks her phone...)"),
        new(Ch2Act.Boarding, 48.0f, "Bác Ba (Tài xế)", "Uncle Ba (Driver)",
            "Tới Ngã Tư Hàng Xanh rồi nha chị Hai, coi chừng trơn trượt bậc lên xuống.",
            "Hang Xanh Intersection here, ma'am—watch your step on the wet stairs."),
        new(Ch2Act.Boarding, 59.5f, "Bác Ba (Tài xế)", "Uncle Ba (Driver)",
            "Cầu Bình Triệu rồi cháu gái ơi! Ngủ quên là qua tới bến cuối luôn đó.",
            "Binh Trieu Bridge, miss! Sleep past this and you're riding all the way to the depot."),
        new(Ch2Act.Boarding, 62.5f, "Linh", "Linh",
            "Dạ dạ con xuống liền! Con cảm ơn bác nhiều ạ!",
            "Oh—getting off right now! Thank you so much, sir!"),

        // === ACT: CitySuburbs (0s -> 24s) ===
        new(Ch2Act.CitySuburbs, 2.5f, "Bác Ba (Tài xế)", "Uncle Ba (Driver)",
            "Chuyến cuối nay vắng quá ha cháu. Giờ này mới đi học hay đi làm về mà trễ vậy?",
            "Awfully quiet last bus tonight. Just getting off school or a late shift?"),
        new(Ch2Act.CitySuburbs, 6.5f, "Tú", "Tu",
            "(Cả ngày ngồi phòng lab căng thẳng, giờ nghe tiếng máy xe êm êm tự nhiên mí mắt nặng trĩu...)",
            "(After hours straining in the lab, the steady hum of the engine makes my eyelids feel like lead...)"),
        new(Ch2Act.CitySuburbs, 21.0f, "Tú", "Tu",
            "Ưm... Mình ngủ quên mất bao lâu rồi? Sao ngoài cửa kính tối đen thế này...",
            "Ngh... How long was I out? Why is it pitch black outside the window..."),

        // === ACT: RaincoatGuest (0s -> 16s) ===
        new(Ch2Act.RaincoatGuest, 2.5f, "Tú", "Tu",
            "Ủa... trạm cầu kênh này tối thui có ai đứng đâu mà bác tài lại mở cửa vậy?",
            "Huh... this canal stop is pitch black with nobody waiting. Why did the driver open the door?"),
        new(Ch2Act.RaincoatGuest, 11.5f, "Tú", "Tu",
            "(Tiếng nước từ chiếc áo mưa xanh đen nhỏ xuống sàn sau lưng: tỏng... tỏng... tỏng...)",
            "(Water from the dark raincoat drips onto the floor right behind you: drip... drip... drip...)")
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

    // Tham số không gian & cân bằng sinh tồn 2 đợt
    const float Ch2NormalBusRearZ = -5.2f;
    const float Ch2IllusionBusRearZ = -34.0f;
    const float Ch2MaxBreath = 100f;
    const float Ch2BreathDrainRate = 6.8f;     // ~14.7s nhìn liên tục mới cạn
    const float Ch2BreathRecoverRate = 38.0f;  // ~2.6s quay mặt về trước hồi đầy
    const float Ch2Wave1Duration = 34.0f;      // Đợt 1: Làm quen luật Đèn đỏ / Đèn xanh
    const float Ch2WaveRestDuration = 4.5f;    // Khoảng nghỉ giữa 2 đợt
    const float Ch2Wave2Duration = 36.0f;      // Đợt 2: Thực thể nhanh hơn + Cuộc gọi giả giọng Mẹ

    // Trạng thái tiến trình kịch bản & timer riêng từng Act
    static Ch2Act ch2CurrentAct = Ch2Act.Boarding;
    static Ch2Ending ch2Ending = Ch2Ending.None;
    static int ch2StopIndex = 0;
    static float ch2ActTimer = 0f;

    // Trạng thái manh mối & phân nhánh True Ending
    static bool ch2ClueTicketChecked = false;
    static bool ch2ClueNewspaperFound = false;
    static bool ch2ClueFakeCallRejected = false;
    static int ch2MomReplyVariant = 0; // 0: "Con đang về tới Cầu Bình Triệu", 1: "Xe hơi kẹt mưa, mẹ đừng chờ cửa"
    static bool ch2MomReplyDone = false;
    static bool ch2InspectingTicket = false;
    static bool ch2InspectingNewspaper = false;

    // Trạng thái Act Điều tra (Investigation)
    static int ch2InvestigationStep = 0; // 0: Đi lên hỏi bác Ba, 1: Đi xuống soi vũng nước & nhặt báo 2018
    static float ch2PlayerAisleZ = -2.85f;
    static float ch2PlayerStandBlend = 0f; // 0 = ngồi ghế, 1 = đứng giữa lối đi

    // Trạng thái hành khách đời thường
    static bool ch2WorkerOnBus = true;
    static bool ch2AuntieOnBus = true;
    static bool ch2LinhOnBus = true;
    static bool ch2LinhPhoneOn = false;
    static bool ch2DriverChoiceDone = false;
    static bool ch2RaincoatBoarded = false;

    // Trạng thái sinh tồn 2 đợt & cuộc gọi giả
    static float ch2CurrentBusRearZ = Ch2NormalBusRearZ;
    static float ch2IllusionBlend = 0f;
    static float ch2EntityZ = -4.6f;
    static float ch2Breath = Ch2MaxBreath;
    static bool ch2IsLookingBack = false;
    static bool ch2IsExhausted = false;
    static bool ch2LightsFlickerOff = false;
    static float ch2SurvivalTimer = 0f;
    static int ch2SurvivalWave = 1;
    static float ch2WaveRestTimer = 0f;
    static bool ch2FakeCallActive = false;
    static bool ch2FakeCallTriggered = false;
    static float ch2FakeCallTimer = 0f;

    static void ResetChapter2Story()
    {
        ch2CurrentAct = Ch2Act.IntroMonologue;
        ch2Ending = Ch2Ending.None;
        ch2StopIndex = 0;
        ch2ActTimer = 0f;

        ch2ClueTicketChecked = false;
        ch2ClueNewspaperFound = false;
        ch2ClueFakeCallRejected = false;
        ch2MomReplyVariant = 0;
        ch2MomReplyDone = false;
        ch2InspectingTicket = false;
        ch2InspectingNewspaper = false;

        ch2InvestigationStep = 0;
        ch2PlayerAisleZ = -2.85f;
        ch2PlayerStandBlend = 0f;

        ch2WorkerOnBus = true;
        ch2AuntieOnBus = true;
        ch2LinhOnBus = true;
        ch2LinhPhoneOn = false;
        ch2DriverChoiceDone = false;

        ch2RaincoatBoarded = false;
        ch2EntityWalkFinished = false;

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
        ch2SurvivalWave = 1;
        ch2WaveRestTimer = 0f;
        ch2FakeCallActive = false;
        ch2FakeCallTriggered = false;
        ch2FakeCallTimer = 0f;
    }

    static string GetCh2Objective()
    {
        if (ch2InspectingTicket || ch2InspectingNewspaper)
        {
            return HT("Press [T] or [ESC] to put away.", "Bấm [T] hoặc [ESC] để cất.");
        }

        if (isTalking && dialogueStage == 1)
        {
            return HT("Choose a reply ([W/S] + [Enter] or [1/2]).", "Chọn câu trả lời ([W/S] + [Enter] hoặc phím [1/2]).");
        }

        return ch2CurrentAct switch
        {
            Ch2Act.Boarding => ch2ClueTicketChecked
                ? HT("Ride Route 09 through the city.", "Ngồi chuyến xe buýt 09 qua khu nội thành.")
                : HT("Press [T] to inspect your bus ticket.", "Bấm [T] để xem vé xe buýt."),
            Ch2Act.CitySuburbs => HT("Chat with Uncle Ba while crossing the bridge.", "Trò chuyện cùng bác Ba khi xe qua cầu."),
            Ch2Act.RaincoatGuest => HT("Someone boarded at the dark canal stop...", "Có người vừa lên ở trạm cầu kênh tối..."),
            Ch2Act.Investigation => ch2InvestigationStep == 0
                ? HT("Walk forward [W/S] and press [E] to ask Uncle Ba.", "Đi lên đầu xe [W/S] và bấm [E] hỏi bác Ba.")
                : HT("Walk to the back row [W/S] and press [E] to inspect.", "Đi xuống băng ghế cuối [W/S] và bấm [E] kiểm tra."),
            Ch2Act.IllusionShift => HT("Hold Right-Click to peek behind you!", "Giữ Chuột Phải để nghiêng người nhìn ra sau!"),
            Ch2Act.SurvivalTiming => ch2FakeCallActive
                ? HT("FAKE CALL! Press [X] to hang up immediately!", "CUỘC GỌI GIẢ! Bấm [X] dập máy ngay lập tức!")
                : HT($"Wave {ch2SurvivalWave}/2: Hold Right-Click to freeze it. Release to breathe.",
                     $"Đợt {ch2SurvivalWave}/2: Giữ Chuột Phải ghìm chân nó. Nhả ra lấy hơi."),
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
                HT("The bus screeched to a halt under the yellow depot lights. Mom was waiting by the gate, yet as you stepped down, the rustle of a wet raincoat echoed from the empty cabin behind you.",
                   "Chiếc xe phanh kít dưới ánh đèn vàng của bến cuối. Mẹ đã đứng chờ ngoài cổng, nhưng ngay lúc bạn bước xuống bậc xe, tiếng áo mưa sột soạt lại vang lên từ khoang xe trống phía sau.")
            ),
            Ch2Ending.TrueEnding => (
                HT("TRUE ENDING: ROUTE 09 ARCHIVE", "KẾT THÚC THẬT: HỒ SƠ TUYẾN 09"),
                HT("Ticket, 2018 clipping, and the mimicked call pieced together: Old Canal Bridge stop was decommissioned after the 2018 crash—and the driver tonight never looked into the rear mirror once.",
                   "Tấm vé cũ, mẩu báo năm 2018 và cuộc gọi nhại giọng khớp lại thành sự thật: trạm Cầu Kênh Rạch Cũ đã bị xóa bỏ sau tai nạn năm 2018—và suốt cả đêm nay, bác tài chưa từng một lần nhìn vào gương chiếu hậu.")
            ),
            _ => ("", "")
        };
    }
}