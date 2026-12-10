using System.Numerics;
using Raylib_cs;

partial class Program
{
    static float ch2Timer = 0f;
    static float ch2RoadScroll = 0f;
    static float ch2BusSpeed = 14.5f;
    static float ch2LookYaw = 0f;
    static float ch2LookPitch = -0.04f;
    static int ch2LastBeatIndex = -1;

    static float ch2FlickerCooldown = 4.5f;
    static float ch2FlickerDuration = 0f;
    static float ch2FinalDepotTimer = 0f;

    static void StartChapter2FromHome()
    {
        if (homeBgmLoaded && Raylib.IsMusicStreamPlaying(homeBgm))
        {
            Raylib.StopMusicStream(homeBgm);
        }

        activeChapter = 2;
        ResetChapter2Story();
        ch2Timer = 0f;
        ch2RoadScroll = 0f;
        ch2BusSpeed = 14.5f;
        ch2LookYaw = 0f;
        ch2LookPitch = -0.04f;
        ch2LastBeatIndex = -1;
        ch2FlickerCooldown = 4.5f;
        ch2FlickerDuration = 0f;
        ch2FinalDepotTimer = 0f;
        ch2EndingFade = 0f;

        // Dọn sạch trạng thái hộp thoại của Chapter 1 trước khi vào xe buýt
        StopDialogueVoice();
        isTalking = false;
        isTalkingToNpc = false;
        dialogueStage = 0;
        currentOptions = [];
        selectedOption = 0;
        subChoiceMode = "";

        isPaused = false;
        gameScene = 0;
        Raylib.DisableCursor();
        Raylib.GetMouseDelta();
        StartChapter2IntroSequence();
    }

    static void UpdateAndDrawChapter2(float dt)
    {
        if (ch2Ending != Ch2Ending.None)
        {
            UpdateAndDrawCh2EndingScreen(dt);
            return;
        }

        if (ch2CurrentAct == Ch2Act.IntroMonologue)
        {
            UpdateAndDrawCh2IntroMonologue(dt);
            return;
        }

        if (ch2CurrentAct == Ch2Act.BoardingCutscene)
        {
            UpdateAndDrawCh2BoardingCutscene(dt);
            return;
        }

        // Tạm dừng đồng hồ kịch bản khi đang mở hộp thoại/chọn đáp án (giống Chapter 1)
        if (!isTalking)
        {
            ch2Timer += dt;
        }
        ch2RoadScroll += ch2BusSpeed * dt;

        // Cập nhật chuỗi thoại & tương tác dùng chung hệ thống của Chapter 1
        UpdateCh2NarrativeBeats();
        if (isTalking)
        {
            HandleCh2DialogueUpdate(dt);
        }

        // Cập nhật tiến trình trạm dừng, tốc độ xe & animation NPC lên/xuống xe
        UpdateCh2PassengerAnimations(dt);

        ch2LinhPhoneOn = ch2LinhOnBus && ch2LinhState.Mode == Ch2TransitMode.Seated && ch2Timer >= 32.0f && ch2Timer < 48.0f;

        if (ch2CurrentAct == Ch2Act.Boarding && ch2Timer >= 72.5f)
        {
            ch2CurrentAct = Ch2Act.CitySuburbs;
            ch2StopIndex = 3;
        }
        else if (ch2CurrentAct == Ch2Act.CitySuburbs && ch2Timer >= 89.0f)
        {
            ch2CurrentAct = Ch2Act.RaincoatGuest;
            ch2StopIndex = 4; // 23:30: Trạm Cầu Kênh Rạch Cũ
            ch2RaincoatBoarded = true;
            ch2EntityState.Mode = Ch2TransitMode.DoorStep;
            ch2EntityState.Pos = new Vector3(-1.18f, 0f, 3.22f);
            ch2EntityState.YawDeg = 90f; // Quay mặt vào trong xe
        }
        else if (ch2CurrentAct == Ch2Act.RaincoatGuest && ch2Timer >= 112.0f)
        {
            ch2CurrentAct = Ch2Act.IllusionShift;
            ch2StopIndex = 6; // 00:00: Trạm Không Tên // KM 09
            ch2LightsFlickerOff = true;
            ch2FlickerDuration = 0.55f;
        }

        // Xử lý nhìn quanh & giữ chuột phải để ngoái đầu ra sau
        bool wantsLookBack = !isTalking && Raylib.IsMouseButtonDown(MouseButton.Right);
        ch2IsLookingBack = wantsLookBack && !ch2IsExhausted;
        float baseYaw = ch2IsLookingBack ? MathF.PI : 0f;

        Vector2 md = Raylib.GetMouseDelta();
        if (!isTalking)
        {
            ch2LookYaw = Math.Clamp(ch2LookYaw - md.X * 0.0022f, -1.15f, 1.15f);
            ch2LookPitch = Math.Clamp(ch2LookPitch - md.Y * 0.0022f, -0.55f, 0.55f);
        }

        // Kích hoạt ảo giác kéo dãn hành lang ghế khi Tú ngoái đầu lại ở mốc 00:00
        if (ch2CurrentAct == Ch2Act.IllusionShift && (ch2IsLookingBack || ch2Timer >= 125.0f))
        {
            ch2CurrentAct = Ch2Act.SurvivalTiming;
            ch2EntityZ = -24.0f; // Đặt thực thể ở cuối hành lang ghế .glb đã kéo dãn
            ch2BusSpeed = 19.5f;
        }

        // Bấm Space (khi không mở hộp thoại) để giật chuông xin xuống giữa đường vắng -> Bad Ending 2
        if (!isTalking
            && (ch2CurrentAct == Ch2Act.RaincoatGuest || ch2CurrentAct == Ch2Act.IllusionShift || ch2CurrentAct == Ch2Act.SurvivalTiming)
            && Raylib.IsKeyPressed(KeyboardKey.Space))
        {
            ch2Ending = Ch2Ending.PanicJumpOff;
            return;
        }

        // Cập nhật logic sinh tồn Red Light / Green Light + Nhịp thở
        UpdateCh2SurvivalMechanic(dt);

        // Hiệu ứng co dãn chiều sâu khoang xe buýt
        float targetIllusion = ch2CurrentAct == Ch2Act.SurvivalTiming ? 1f : 0f;
        ch2IllusionBlend += (targetIllusion - ch2IllusionBlend) * (1f - MathF.Exp(-3.2f * dt));
        ch2CurrentBusRearZ = Ch2NormalBusRearZ + (Ch2IllusionBusRearZ - Ch2NormalBusRearZ) * ch2IllusionBlend;

        // Rung xóc theo tốc độ xe
        float shakeAmp = ch2CurrentAct == Ch2Act.SurvivalTiming ? 0.015f : 0.008f;
        float bumpY = MathF.Sin(ch2Timer * 18f) * shakeAmp + MathF.Sin(ch2Timer * 7.5f) * (shakeAmp * 1.3f);
        float bumpX = MathF.Cos(ch2Timer * 6.2f) * (shakeAmp * 0.7f);

        // Giữ nguyên độ cao sàn .glb suốt cả lúc ảo giác để camera không bị tụt xuống
        bool usingGlbBus = homeBusModelLoaded;
        float eyeFloorOffset = usingGlbBus ? Props.Ch2GlbCabinFloorY : 0f;
        float baseEyeHeight = usingGlbBus ? 1.08f : 1.22f;
        float seatZ = usingGlbBus ? -2.85f : -3.15f;
        Vector3 seatEyePos = new(0.68f + bumpX, baseEyeHeight + eyeFloorOffset + bumpY, seatZ);
        float totalYaw = baseYaw + ch2LookYaw;

        Vector3 forward = new(
            MathF.Sin(totalYaw) * MathF.Cos(ch2LookPitch),
            MathF.Sin(ch2LookPitch),
            MathF.Cos(totalYaw) * MathF.Cos(ch2LookPitch)
        );

        camera.Position = seatEyePos;
        camera.Target = seatEyePos + forward;
        camera.Up = Vector3.UnitY;
        camera.FovY = NormalFov + ch2IllusionBlend * 11f;

        bool isCity = ch2CurrentAct == Ch2Act.Boarding;

        Raylib.BeginDrawing();
        Raylib.ClearBackground(new Color(5, 7, 11, 255));

        Raylib.BeginMode3D(camera);
        Props.DrawCh2NightEnvironment(ch2RoadScroll, ch2Timer, cityArea: isCity);
        Props.DrawCh2BusInterior(
            rearZ: ch2CurrentBusRearZ,
            lightsOn: !ch2LightsFlickerOff,
            time: ch2Timer,
            workerState: ch2WorkerState,
            auntieState: ch2AuntieState,
            linhState: ch2LinhState,
            linhPhoneOn: ch2LinhPhoneOn,
            entityVisible: ch2RaincoatBoarded,
            entityState: ch2EntityState,
            entityZ: ch2EntityZ,
            isIllusionMode: ch2CurrentAct == Ch2Act.SurvivalTiming
        );
        Raylib.EndMode3D();

        // Tối sầm màn hình khi đèn trần nháy tắt
        if (ch2LightsFlickerOff)
        {
            Raylib.DrawRectangle(0, 0, ScreenWidth, ScreenHeight, new Color(0, 0, 0, 215));
        }

        int vignetteAlpha = ch2CurrentAct == Ch2Act.SurvivalTiming
            ? (int)(135 + (1f - ch2Breath / Ch2MaxBreath) * 85f)
            : 110;
        DrawVignette(vignetteAlpha);

        DrawCh2Hud();

        // Dùng chung hộp thoại và banner thông báo của Chapter 1
        if (isTalking)
        {
            DrawDialogueBox();
        }
        UpdateAndDrawTopNotificationBanner(dt);

        Raylib.EndDrawing();
    }

    static void UpdateCh2PassengerAnimations(float dt)
    {
        // Điều chỉnh tốc độ xe: giảm tốc khi ghé trạm đón/trả khách
        bool stoppingForWorker = ch2Timer >= 27.5f && ch2Timer <= 33.5f;
        bool stoppingForAuntie = ch2Timer >= 50.5f && ch2Timer <= 56.5f;
        bool stoppingForLinh = ch2Timer >= 67.2f && ch2Timer <= 72.5f;
        bool stoppingForEntity = ch2Timer >= 89.0f && ch2Timer <= 96.5f;

        if (ch2CurrentAct != Ch2Act.SurvivalTiming && ch2CurrentAct != Ch2Act.FinalArrival)
        {
            float targetSpeed = (stoppingForWorker || stoppingForAuntie || stoppingForLinh || stoppingForEntity) ? 2.2f : 14.5f;
            ch2BusSpeed += (targetSpeed - ch2BusSpeed) * (1f - MathF.Exp(-2.8f * dt));
        }

        // 1. Anh công nhân xuống trạm Khu Công Nghiệp (t = 28.0s)
        if (ch2WorkerOnBus && ch2Timer >= 28.0f)
        {
            if (StepNpcAlight(ref ch2WorkerState, dt, 1.35f))
            {
                ch2WorkerOnBus = false;
                ch2StopIndex = 1;
            }
        }

        // 2. Cô đi chợ xuống Ngã Tư Hàng Xanh (t = 51.0s)
        if (ch2AuntieOnBus && ch2Timer >= 51.0f)
        {
            if (StepNpcAlight(ref ch2AuntieState, dt, 1.15f))
            {
                ch2AuntieOnBus = false;
                ch2StopIndex = 2;
            }
        }

        // 3. Linh xuống trạm Cầu Bình Triệu (t = 67.6s)
        if (ch2LinhOnBus && ch2Timer >= 67.6f)
        {
            if (StepNpcAlight(ref ch2LinhState, dt, 1.35f))
            {
                ch2LinhOnBus = false;
            }
        }

        // 4. Thực thể áo mưa bước lên từ cửa trước (23:30), đi dọc lối đi qua ghế Tú rồi ngồi xuống băng sau
        if (ch2RaincoatBoarded && !ch2EntityWalkFinished && ch2CurrentAct == Ch2Act.RaincoatGuest)
        {
            const float backSeatZ = -4.55f;
            float walkSpeed = 1.08f; // Bước chậm rãi, nặng nề

            if (ch2EntityState.Mode == Ch2TransitMode.DoorStep)
            {
                // Bước từ bậc cửa phải (-1.18f) vào giữa lối đi (0.0f)
                ch2EntityState.YawDeg = 90f;
                ch2EntityState.Pos.X += walkSpeed * 0.85f * dt;
                ch2EntityState.WalkPhase += dt * 6.5f;

                if (ch2EntityState.Pos.X >= 0f)
                {
                    ch2EntityState.Pos.X = 0f;
                    ch2EntityState.Mode = Ch2TransitMode.WalkingAisle;
                    ch2EntityState.YawDeg = 180f; // Quay mặt về phía đuôi xe (-Z), đi ngang qua Tú
                }
            }
            else if (ch2EntityState.Mode == Ch2TransitMode.WalkingAisle)
            {
                // Đi dọc lối đi giữa xe từ đầu xe (3.22f) xuống băng ghế cuối (-4.55f)
                ch2EntityState.YawDeg = 180f;
                ch2EntityState.Pos.Z -= walkSpeed * dt;
                ch2EntityState.WalkPhase += dt * 6.8f;
                ch2EntityZ = ch2EntityState.Pos.Z;

                if (ch2EntityState.Pos.Z <= backSeatZ)
                {
                    ch2EntityState.Pos = new Vector3(0.0f, 0f, -4.60f);
                    ch2EntityState.Mode = Ch2TransitMode.Seated;
                    ch2EntityState.YawDeg = 0f; // Ngồi hướng mặt về phía trước (sau lưng Tú)
                    ch2EntityZ = -4.60f;
                    ch2EntityWalkFinished = true;
                }
            }
        }
    }

    static bool StepNpcAlight(ref Ch2PassengerState state, float dt, float speed)
    {
        const float doorZ = 3.22f;

        if (state.Mode == Ch2TransitMode.Seated)
        {
            // Bước ra giữa lối đi X = 0
            state.Mode = Ch2TransitMode.WalkingAisle;
            state.Pos.X = 0f;
            state.YawDeg = 0f;
        }

        if (state.Mode == Ch2TransitMode.WalkingAisle)
        {
            state.YawDeg = 0f; // Hướng lên cửa trước (+Z)
            state.Pos.Z += speed * dt;
            state.WalkPhase += dt * 8.2f;

            if (state.Pos.Z >= doorZ)
            {
                state.Pos.Z = doorZ;
                state.Mode = Ch2TransitMode.DoorStep;
            }
            return false;
        }

        if (state.Mode == Ch2TransitMode.DoorStep)
        {
            state.YawDeg = -90f; // Quay sang phải (-X) bước xuống cửa
            state.Pos.X -= speed * 0.95f * dt;
            state.WalkPhase += dt * 8.2f;

            if (state.Pos.X <= -1.25f)
            {
                state.Mode = Ch2TransitMode.Hidden;
                return true;
            }
        }

        return false;
    }

    static void UpdateCh2NarrativeBeats()
    {
        if (isTalking) return;

        for (int i = ch2LastBeatIndex + 1; i < ch2NarrativeBeats.Length; i++)
        {
            if (ch2Timer >= ch2NarrativeBeats[i].TriggerTime)
            {
                ch2LastBeatIndex = i;
                var beat = ch2NarrativeBeats[i];
                string speaker = HT(beat.SpeakerEn, beat.SpeakerVi);
                string line = HT(beat.LineEn, beat.LineVi);

                // Cập nhật bảng điện tử sang Km 09 lúc 23:48
                if (i == 10)
                {
                    ch2StopIndex = 5;
                }

                // Tin nhắn của Mẹ hiện banner góc trên giống hệt tin nhắn Zalo ở Chapter 1
                if (beat.IsBanner)
                {
                    ShowTopNotificationBanner(
                        "Tin nhắn",
                        HT("Mom", "Mẹ"),
                        line,
                        new Color(34, 150, 84, 255),
                        5.2f
                    );
                    continue;
                }

                // Câu hỏi thăm của bác Ba (beat index 8) mở bảng lựa chọn chuẩn Chapter 1
                if (i == 8 && !ch2DriverChoiceDone)
                {
                    string[] options =
                    [
                        HT("\"I stayed late at campus finishing a project, sir.\"", "\"Dạ nay cháu ở lại trường làm đồ án nên về trễ bác.\""),
                        HT("\"Yeah, this stretch gets super quiet at night.\"", "\"Dạ, đoạn này khuya xuống vắng thiệt bác ha.\"")
                    ];
                    StartDialogue(speaker, line, stage: 1, options: options, talkingToNpc: false, mode: "ch2_driver_chat");
                }
                else
                {
                    StartDialogue(speaker, line, stage: 2, talkingToNpc: false);
                }
                break;
            }
        }
    }

    static void HandleCh2DialogueUpdate(float dt)
    {
        UpdateTypewriter(dt, GetSpeakerPitch(currentSpeaker));
        bool textFinished = (int)visibleChars >= fullText.Length;

        if (!textFinished)
        {
            if (Raylib.IsKeyPressed(KeyboardKey.Space) || Raylib.IsKeyPressed(KeyboardKey.F) || IsConfirmKeyPressed())
            {
                visibleChars = fullText.Length;
            }
            return;
        }

        if (dialogueStage == 1 && currentOptions.Length > 0)
        {
            if (Raylib.IsKeyPressed(KeyboardKey.Down) || Raylib.IsKeyPressed(KeyboardKey.S))
            {
                selectedOption = (selectedOption + 1) % currentOptions.Length;
                Raylib.SetSoundPitch(voiceStaticSound, 1.3f);
                Raylib.PlaySound(voiceStaticSound);
            }
            else if (Raylib.IsKeyPressed(KeyboardKey.Up) || Raylib.IsKeyPressed(KeyboardKey.W))
            {
                selectedOption = (selectedOption - 1 + currentOptions.Length) % currentOptions.Length;
                Raylib.SetSoundPitch(voiceStaticSound, 1.3f);
                Raylib.PlaySound(voiceStaticSound);
            }
            else if (Raylib.IsKeyPressed(KeyboardKey.One) || Raylib.IsKeyPressed(KeyboardKey.Kp1))
            {
                selectedOption = 0;
                ResolveCh2DialogueChoice();
            }
            else if (Raylib.IsKeyPressed(KeyboardKey.Two) || Raylib.IsKeyPressed(KeyboardKey.Kp2))
            {
                selectedOption = Math.Min(1, currentOptions.Length - 1);
                ResolveCh2DialogueChoice();
            }
            else if (IsConfirmKeyPressed())
            {
                ResolveCh2DialogueChoice();
            }
        }
        else if (dialogueStage == 2 || currentOptions.Length == 0)
        {
            if (IsConfirmKeyPressed() || Raylib.IsKeyPressed(KeyboardKey.Space) || Raylib.IsKeyPressed(KeyboardKey.F))
            {
                isTalking = false;
                StopDialogueVoice();
                isTalkingToNpc = false;
                dialogueStage = 0;
                subChoiceMode = "";
                Raylib.GetMouseDelta();
            }
        }
    }

    static void ResolveCh2DialogueChoice()
    {
        if (subChoiceMode == "ch2_driver_chat")
        {
            ch2DriverChoiceDone = true;
            subChoiceMode = "";
            string reply = selectedOption == 0
                ? HT("Haha, college project deadlines never sleep! Rest your eyes a bit, I'll wake you at the depot.",
                     "Haha, chạy đồ án sinh viên hả cháu! Chợp mắt xíu đi, tới bến cuối bác kêu cho.")
                : HT("Yeah, it gets dead quiet past the canal bridge. Hold tight, the fog's rolling in thick.",
                     "Ừ, qua cầu kênh là vắng tanh à. Ngồi chắc nha cháu, đoạn sau sương xuống dày lắm.");

            StartDialogue(HT("Uncle Ba (Driver)", "Bác Ba (Tài xế)"), reply, stage: 2, talkingToNpc: false);
            return;
        }

        subChoiceMode = "";
        isTalking = false;
        StopDialogueVoice();
        dialogueStage = 0;
        Raylib.GetMouseDelta();
    }

    static void UpdateCh2SurvivalMechanic(float dt)
    {
        // Xử lý đèn nhấp nháy
        if (ch2FlickerDuration > 0f)
        {
            ch2FlickerDuration -= dt;
            if (ch2FlickerDuration <= 0f)
            {
                ch2LightsFlickerOff = false;
            }
        }
        else if (ch2CurrentAct == Ch2Act.SurvivalTiming)
        {
            ch2FlickerCooldown -= dt;
            if (ch2FlickerCooldown <= 0f)
            {
                ch2LightsFlickerOff = true;
                ch2FlickerDuration = 0.65f + (float)rng.NextDouble() * 0.65f;
                ch2FlickerCooldown = 4.2f + (float)rng.NextDouble() * 3.0f;
            }
        }

        if (ch2CurrentAct == Ch2Act.SurvivalTiming)
        {
            ch2SurvivalTimer += dt;

            // Thanh nhịp thở / giữ bình tĩnh khi ngoái nhìn
            if (ch2IsLookingBack)
            {
                ch2Breath -= Ch2BreathDrainRate * dt;
                if (ch2Breath <= 0f)
                {
                    ch2Breath = 0f;
                    ch2IsExhausted = true;
                }
            }
            else
            {
                ch2Breath = MathF.Min(Ch2MaxBreath, ch2Breath + Ch2BreathRecoverRate * dt);
                if (ch2IsExhausted && ch2Breath >= 30f)
                {
                    ch2IsExhausted = false;
                }
            }

            // Thực thể chỉ bị ghìm chân khi Tú đang nhìn thẳng lại VÀ đèn đang sáng
            bool entityFrozen = ch2IsLookingBack && !ch2LightsFlickerOff;
            if (!entityFrozen)
            {
                float urgency = 1f + (ch2SurvivalTimer / Ch2SurvivalDuration) * 0.45f;
                ch2EntityZ += 1.55f * urgency * dt;
            }

            // Bị bắt kịp ngay sau lưng ghế (-3.15f)
            if (ch2EntityZ >= -3.65f)
            {
                ch2Ending = Ch2Ending.CaughtInDark;
                return;
            }

            // Sống sót qua hết quãng đường sương mù -> Tới Bến Xe Ngoại Ô
            if (ch2SurvivalTimer >= Ch2SurvivalDuration)
            {
                ch2CurrentAct = Ch2Act.FinalArrival;
                ch2StopIndex = 7;
                ch2RaincoatBoarded = false;
                ch2LightsFlickerOff = false;
                ch2BusSpeed = 5.0f;
                ch2FinalDepotTimer = 0f;
            }
        }
        else if (ch2CurrentAct == Ch2Act.FinalArrival)
        {
            ch2FinalDepotTimer += dt;
            ch2BusSpeed = MathF.Max(0f, ch2BusSpeed - 1.5f * dt);
            if (ch2FinalDepotTimer >= 3.8f)
            {
                ch2Ending = Ch2Ending.SurvivedToDepot;
            }
        }
    }

    static void DrawCh2Hud()
    {
        var stop = ch2Stops[Math.Clamp(ch2StopIndex, 0, ch2Stops.Length - 1)];
        string stopTitle = HT(stop.NameEn, stop.NameVi);

        // Khung bảng LED báo trạm & giờ góc trên bên trái
        Raylib.DrawRectangle(24, 20, 490, 68, new Color(8, 10, 14, 195));
        Raylib.DrawRectangleLines(24, 20, 490, 68, stop.IsGlitched ? new Color(220, 50, 50, 220) : new Color(90, 105, 125, 160));

        Color ledCol = stop.IsGlitched ? new Color(255, 65, 65, 255) : new Color(255, 165, 55, 255);
        Raylib.DrawTextEx(viFont, $"{stop.TimeText}  •  {stopTitle}", new Vector2(38, 30), 20f, 1f, ledCol);
        Raylib.DrawTextEx(viFont, GetCh2Objective(), new Vector2(38, 56), 18f, 1f, new Color(205, 212, 224, 220));

        // Thanh nhịp thở khi vào giai đoạn sinh tồn
        if (ch2CurrentAct == Ch2Act.SurvivalTiming)
        {
            float barW = 340f;
            float barH = 14f;
            float bx = (ScreenWidth - barW) * 0.5f;
            float by = ScreenHeight - 135f;

            string breathLabel = ch2IsExhausted
                ? HT("GASPING FOR AIR — FACE FORWARD!", "HỤT HƠI — QUAY MẶT VỀ TRƯỚC LẤY HƠI!")
                : HT("COMPOSURE / BREATH", "NHỊP THỞ / BÌNH TĨNH");

            Color labelCol = ch2IsExhausted ? new Color(255, 70, 70, 255) : new Color(220, 228, 240, 230);
            float lw = Raylib.MeasureTextEx(viFont, breathLabel, 18f, 1f).X;
            Raylib.DrawTextEx(viFont, breathLabel, new Vector2((ScreenWidth - lw) * 0.5f, by - 24f), 18f, 1f, labelCol);

            Raylib.DrawRectangle((int)bx, (int)by, (int)barW, (int)barH, new Color(15, 18, 24, 210));
            Color fillCol = ch2IsExhausted ? new Color(235, 55, 55, 255) : new Color(95, 210, 235, 240);
            Raylib.DrawRectangle((int)bx, (int)by, (int)(barW * (ch2Breath / Ch2MaxBreath)), (int)barH, fillCol);
            Raylib.DrawRectangleLines((int)bx, (int)by, (int)barW, (int)barH, new Color(180, 195, 215, 180));

            string bellHint = HT("[SPACE] Ring Stop Bell (Get Off Now)", "[SPACE] Bấm chuông dừng xe khẩn cấp");
            float bw = Raylib.MeasureTextEx(viFont, bellHint, 17f, 1f).X;
            Raylib.DrawTextEx(viFont, bellHint, new Vector2((ScreenWidth - bw) * 0.5f, by + 22f), 17f, 1f, new Color(170, 178, 190, 185));
        }
    }
}