using System.Numerics;
using Raylib_cs;

partial class Program
{
    static float ch2VisualTime = 0f;         // Đồng hồ hình ảnh chạy liên tục, không bao giờ freeze
    static float ch2RoadScroll = 0f;
    static float ch2BusSpeed = 14.5f;
    static float ch2LookYaw = 0f;
    static float ch2LookPitch = -0.04f;
    static int ch2LastBeatIndex = -1;

    static float ch2FlickerCooldown = 7.5f;
    static float ch2FlickerWarning = 0f;
    static float ch2FlickerDuration = 0f;
    static float ch2FinalDepotTimer = 0f;
    static int ch2BridgeTileIndex = -1;

    static float ch2SleepFade = 0f;
    static float ch2SleepPitchOffset = 0f;
    static float ch2SleepRollOffset = 0f;
    static bool ch2IsDrowsySleeping = false;
    static float ch2PeekAmount = 0f;

    static string ch2ThoughtText = "";
    static float ch2ThoughtTimer = 0f;
    static bool ch2FirstFlickerHintShown = false;

    // Trạng thái Jumpscare cận cảnh 1.8s (tận dụng JumpscareSystem.cs)
    static bool ch2JumpscareActive = false;
    static float ch2JumpscareTimer = 0f;
    const float Ch2JumpscareDuration = 1.8f;

    static void StartChapter2FromHome()
    {
        if (homeBgmLoaded && Raylib.IsMusicStreamPlaying(homeBgm))
        {
            Raylib.StopMusicStream(homeBgm);
        }
        StopCh2HorrorBgm();

        activeChapter = 2;
        ResetChapter2Story();
        ch2VisualTime = 0f;
        ch2RoadScroll = 0f;
        ch2BusSpeed = 14.5f;
        ch2LookYaw = 0f;
        ch2LookPitch = -0.04f;
        ch2LastBeatIndex = -1;
        ch2FlickerCooldown = 7.5f;
        ch2FlickerWarning = 0f;
        ch2FlickerDuration = 0f;
        ch2FinalDepotTimer = 0f;
        ch2BridgeTileIndex = -1;
        ch2SleepFade = 0f;
        ch2SleepPitchOffset = 0f;
        ch2SleepRollOffset = 0f;
        ch2IsDrowsySleeping = false;
        ch2PeekAmount = 0f;
        ch2ThoughtText = "";
        ch2ThoughtTimer = 0f;
        ch2FirstFlickerHintShown = false;
        ch2JumpscareActive = false;
        ch2JumpscareTimer = 0f;
        ch2EndingFade = 0f;

        ForceCloseCh2Dialogue();

        isPaused = false;
        gameScene = 0;
        Raylib.DisableCursor();
        Raylib.GetMouseDelta();
        StartChapter2IntroSequence();
    }

    static void TransitionCh2Act(Ch2Act nextAct)
    {
        ch2CurrentAct = nextAct;
        ch2ActTimer = 0f;
    }

    static void ForceCloseCh2Dialogue()
    {
        StopDialogueVoice();
        isTalking = false;
        isTalkingToNpc = false;
        dialogueStage = 0;
        currentOptions = [];
        selectedOption = 0;
        subChoiceMode = "";
    }

    static void TriggerCh2InnerThought(string text, float duration = 4.2f)
    {
        ch2ThoughtText = text;
        ch2ThoughtTimer = duration;
    }

    static void UpdateAndDrawChapter2(float dt)
    {
        if (ch2Ending != Ch2Ending.None)
        {
            StopCh2HorrorBgm();
            UpdateAndDrawCh2EndingScreen(dt);
            return;
        }

        if (ch2JumpscareActive)
        {
            StopCh2HorrorBgm();
            UpdateAndDrawCh2Jumpscare(dt);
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

        ch2VisualTime += dt;
        ch2RoadScroll += ch2BusSpeed * dt;

        if (ch2ThoughtTimer > 0f)
        {
            ch2ThoughtTimer = MathF.Max(0f, ch2ThoughtTimer - dt);
        }

        // Bấm [T] hoặc [ESC] để mở/đóng vé xe (Boarding/CitySuburbs) hoặc đóng mẩu báo
        if (!isTalking && Raylib.IsKeyPressed(KeyboardKey.T))
        {
            if (ch2InspectingNewspaper)
            {
                ch2InspectingNewspaper = false;
            }
            else if (ch2CurrentAct == Ch2Act.Boarding || ch2CurrentAct == Ch2Act.CitySuburbs)
            {
                ch2InspectingTicket = !ch2InspectingTicket;
                if (ch2InspectingTicket) ch2ClueTicketChecked = true;
            }
        }
        if ((ch2InspectingTicket || ch2InspectingNewspaper) && Raylib.IsKeyPressed(KeyboardKey.Escape))
        {
            ch2InspectingTicket = false;
            ch2InspectingNewspaper = false;
        }

        bool uiBlocking = isTalking || ch2InspectingTicket || ch2InspectingNewspaper;
        if (!uiBlocking)
        {
            ch2ActTimer += dt;
        }

        UpdateCh2NarrativeBeats();
        if (isTalking)
        {
            HandleCh2DialogueUpdate(dt);
        }

        UpdateCh2PassengerAnimations(dt);

        if (!uiBlocking && ch2CurrentAct == Ch2Act.CitySuburbs)
        {
            UpdateCh2DrowsySleep(dt);
        }
        else
        {
            ch2SleepFade += (0f - ch2SleepFade) * (1f - MathF.Exp(-6.0f * dt));
            ch2SleepPitchOffset += (0f - ch2SleepPitchOffset) * (1f - MathF.Exp(-5.0f * dt));
            ch2SleepRollOffset += (0f - ch2SleepRollOffset) * (1f - MathF.Exp(-5.0f * dt));
            ch2IsDrowsySleeping = false;
        }

        ch2LinhPhoneOn = ch2LinhOnBus && ch2LinhState.Mode == Ch2TransitMode.Seated
            && ch2CurrentAct == Ch2Act.Boarding && ch2ActTimer >= 32.0f && ch2ActTimer < 48.0f;

        // === CHUYỂN TIẾP GIỮA CÁC ACT BẰNG ch2ActTimer RIÊNG ===
        if (ch2CurrentAct == Ch2Act.Boarding && ch2ActTimer >= 66.0f)
        {
            ch2InspectingTicket = false;
            TransitionCh2Act(Ch2Act.CitySuburbs);
            ch2StopIndex = 3;
            ch2BridgeTileIndex = (int)MathF.Floor((ch2RoadScroll + 65f) / 6.5f);
        }
        else if (ch2CurrentAct == Ch2Act.CitySuburbs && ch2ActTimer >= 24.0f)
        {
            TransitionCh2Act(Ch2Act.RaincoatGuest);
            ch2StopIndex = 4; // 23:30: Cầu Kênh Rạch Cũ
            ch2RaincoatBoarded = true;
            ch2EntityState.Mode = Ch2TransitMode.DoorStep;
            ch2EntityState.Pos = new Vector3(-1.18f, 0f, 3.22f);
            ch2EntityState.YawDeg = 90f;
        }
        else if (ch2CurrentAct == Ch2Act.RaincoatGuest && ch2ActTimer >= 16.5f)
        {
            // Chuyển sang Act Điều tra: Tú đứng dậy lên đầu xe hỏi bác Ba
            if (isTalking) ForceCloseCh2Dialogue();
            TransitionCh2Act(Ch2Act.Investigation);
            ch2StopIndex = 5; // 23:48: Đường Ven Kênh - Km 09
            ch2InvestigationStep = 0;
            ch2PlayerAisleZ = -2.85f;
            TriggerCh2InnerThought(
                HT("The raincoat passenger hasn't moved an inch... Let me ask Uncle Ba where he's getting off.",
                   "Ông khách áo mưa ngồi im re từ nãy giờ... Lên đầu xe hỏi bác Ba xem ổng xuống trạm nào."),
                4.5f
            );
        }

        // Xử lý di chuyển dọc lối đi trong Act Điều tra
        if (ch2CurrentAct == Ch2Act.Investigation)
        {
            UpdateCh2InvestigationAct(dt, uiBlocking);
        }
        else
        {
            ch2PlayerStandBlend += (0f - ch2PlayerStandBlend) * (1f - MathF.Exp(-6.0f * dt));
        }

        // POV Vịn lưng ghế nghiêng người nhìn xiên ra sau (chỉ kích hoạt khi đã ngồi ghế)
        bool canPeek = !uiBlocking && !ch2IsDrowsySleeping && ch2CurrentAct != Ch2Act.Investigation;
        bool wantsLookBack = canPeek && Raylib.IsMouseButtonDown(MouseButton.Right);
        ch2IsLookingBack = wantsLookBack && !ch2IsExhausted;

        float targetPeek = ch2IsLookingBack ? 1f : 0f;
        float peekSpeed = ch2IsLookingBack ? 7.5f : 6.2f;
        ch2PeekAmount += (targetPeek - ch2PeekAmount) * (1f - MathF.Exp(-peekSpeed * dt));

        Vector2 md = Raylib.GetMouseDelta();
        if (!uiBlocking && !ch2IsDrowsySleeping)
        {
            if (ch2CurrentAct == Ch2Act.Investigation)
            {
                ch2LookYaw = Math.Clamp(ch2LookYaw - md.X * 0.0022f, -3.14f, 3.14f);
            }
            else if (ch2IsLookingBack)
            {
                ch2LookYaw = Math.Clamp(ch2LookYaw - md.X * 0.0020f, -0.55f, 0.55f);
            }
            else
            {
                ch2LookYaw += (0f - ch2LookYaw) * (1f - MathF.Exp(-6.0f * dt));
                ch2LookYaw = Math.Clamp(ch2LookYaw - md.X * 0.0018f, -0.95f, 0.95f);
            }
            ch2LookPitch = Math.Clamp(ch2LookPitch - md.Y * 0.0020f, -0.55f, 0.55f);
        }

        // Kích hoạt ảo giác kéo dãn hành lang ghế khi Tú nghiêng người nhìn ra sau ở mốc 00:00
        if (ch2CurrentAct == Ch2Act.IllusionShift && (ch2PeekAmount > 0.65f || ch2ActTimer >= 9.0f))
        {
            if (isTalking) ForceCloseCh2Dialogue();
            TransitionCh2Act(Ch2Act.SurvivalTiming);
            ch2SurvivalWave = 1;
            ch2SurvivalTimer = 0f;
            ch2EntityZ = -24.0f;
            ch2BusSpeed = 19.5f;
        }

        // Bấm Space (khi không mở UI) để giật chuông xin xuống giữa đường vắng -> Bad Ending 2
        if (!uiBlocking
            && (ch2CurrentAct == Ch2Act.RaincoatGuest || ch2CurrentAct == Ch2Act.Investigation
                || ch2CurrentAct == Ch2Act.IllusionShift || ch2CurrentAct == Ch2Act.SurvivalTiming)
            && Raylib.IsKeyPressed(KeyboardKey.Space))
        {
            StopCh2HorrorBgm();
            ch2Ending = Ch2Ending.PanicJumpOff;
            return;
        }

        UpdateCh2SurvivalMechanic(dt);
        if (ch2JumpscareActive) return;

        // Cập nhật nhạc nền kinh dị trong khúc ảo giác & sinh tồn cầm chân ma
        if (ch2CurrentAct == Ch2Act.IllusionShift || ch2CurrentAct == Ch2Act.SurvivalTiming)
        {
            float threatNorm = ch2CurrentAct == Ch2Act.IllusionShift
                ? 0.25f
                : Math.Clamp((ch2EntityZ - (-24.0f)) / (-3.65f - (-24.0f)), 0f, 1f);
            UpdateCh2HorrorBgm(
                dt: dt,
                threatNorm: threatNorm,
                isLookingBack: ch2PeekAmount > 0.65f,
                lightsOff: ch2LightsFlickerOff,
                fakeCallActive: ch2FakeCallActive,
                isResting: ch2WaveRestTimer > 0f
            );
        }

        // Hiệu ứng co dãn chiều sâu khoang xe buýt
        float targetIllusion = ch2CurrentAct == Ch2Act.SurvivalTiming ? 1f : 0f;
        ch2IllusionBlend += (targetIllusion - ch2IllusionBlend) * (1f - MathF.Exp(-3.2f * dt));
        ch2CurrentBusRearZ = Ch2NormalBusRearZ + (Ch2IllusionBusRearZ - Ch2NormalBusRearZ) * ch2IllusionBlend;

        // Rung xóc theo tốc độ xe
        float speedFactor = Math.Clamp(ch2BusSpeed / 14.5f, 0.15f, 1.4f);
        float shakeAmp = (ch2CurrentAct == Ch2Act.SurvivalTiming ? 0.015f : 0.008f) * speedFactor;
        float bumpY = MathF.Sin(ch2VisualTime * 18f) * shakeAmp + MathF.Sin(ch2VisualTime * 7.5f) * (shakeAmp * 1.3f);
        float bumpX = MathF.Cos(ch2VisualTime * 6.2f) * (shakeAmp * 0.7f);

        // Tính vị trí camera (nội suy mượt giữa ghế ngồi X=0.68 và đứng lối đi X=0.0)
        bool usingGlbBus = homeBusModelLoaded;
        float eyeFloorOffset = usingGlbBus ? Props.Ch2GlbCabinFloorY : 0f;
        float seatEyeHeight = usingGlbBus ? 1.08f : 1.22f;
        float standEyeHeight = usingGlbBus ? 1.38f : 1.56f;
        float baseSeatZ = usingGlbBus ? -2.85f : -3.15f;

        float walkBob = ch2CurrentAct == Ch2Act.Investigation
            ? MathF.Abs(MathF.Sin(ch2PlayerAisleZ * 5.2f)) * 0.025f * ch2PlayerStandBlend
            : 0f;

        float currentBaseX = 0.68f * (1f - ch2PlayerStandBlend);
        float currentBaseY = seatEyeHeight + (standEyeHeight - seatEyeHeight) * ch2PlayerStandBlend + walkBob;
        float currentBaseZ = baseSeatZ + (ch2PlayerAisleZ - baseSeatZ) * ch2PlayerStandBlend;

        float leanShiftX = -0.52f * ch2PeekAmount;
        float leanLiftY = 0.07f * ch2PeekAmount;
        float leanShiftZ = 0.08f * ch2PeekAmount;

        Vector3 eyePos = new(
            currentBaseX + leanShiftX + bumpX,
            currentBaseY + eyeFloorOffset + leanLiftY + bumpY,
            currentBaseZ + leanShiftZ
        );

        float baseYaw = 2.82f * ch2PeekAmount;
        float totalYaw = baseYaw + ch2LookYaw;
        float effectivePitch = Math.Clamp(ch2LookPitch + ch2SleepPitchOffset - 0.04f * ch2PeekAmount, -0.75f, 0.55f);

        Vector3 forward = new(
            MathF.Sin(totalYaw) * MathF.Cos(effectivePitch),
            MathF.Sin(effectivePitch),
            MathF.Cos(totalYaw) * MathF.Cos(effectivePitch)
        );

        float totalRoll = ch2SleepRollOffset - 0.14f * ch2PeekAmount;

        camera.Position = eyePos;
        camera.Target = eyePos + forward;
        camera.Up = new Vector3(MathF.Sin(totalRoll), MathF.Cos(totalRoll), 0f);
        camera.FovY = NormalFov + ch2IllusionBlend * 11f - ch2SleepFade * 6f;

        bool isCity = ch2CurrentAct == Ch2Act.Boarding;

        Raylib.BeginDrawing();
        Raylib.ClearBackground(new Color(5, 7, 11, 255));

        Raylib.BeginMode3D(camera);
        Props.DrawCh2NightEnvironment(ch2RoadScroll, ch2VisualTime, cityArea: isCity, bridgeTileIndex: ch2BridgeTileIndex);
        Props.DrawCh2BusInterior(
            rearZ: ch2CurrentBusRearZ,
            lightsOn: !ch2LightsFlickerOff && ch2FlickerWarning <= 0f,
            time: ch2VisualTime,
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

        if (ch2FlickerWarning > 0f && !ch2LightsFlickerOff)
        {
            int warnAlpha = (int)(55 + 45 * MathF.Abs(MathF.Sin(ch2VisualTime * 38f)));
            Raylib.DrawRectangle(0, 0, ScreenWidth, ScreenHeight, new Color(0, 0, 0, warnAlpha));
        }

        if (ch2LightsFlickerOff)
        {
            Raylib.DrawRectangle(0, 0, ScreenWidth, ScreenHeight, new Color(0, 0, 0, 215));
        }

        int vignetteAlpha = ch2CurrentAct == Ch2Act.SurvivalTiming
            ? (int)(135 + (1f - ch2Breath / Ch2MaxBreath) * 85f)
            : 110;
        DrawVignette(vignetteAlpha);

        DrawCh2SleepEyelidOverlay();
        DrawCh2Hud();
        DrawCh2InnerThoughtBanner();

        if (ch2InspectingTicket) DrawCh2TicketOverlay();
        if (ch2InspectingNewspaper) DrawCh2NewspaperOverlay();

        if (isTalking)
        {
            DrawDialogueBox();
        }
        UpdateAndDrawTopNotificationBanner(dt);

        Raylib.EndDrawing();
    }

    // === ACT ĐIỀU TRA: HỎI BÁC BA & SOI MẨU BÁO 2018 ===
    static void UpdateCh2InvestigationAct(float dt, bool uiBlocking)
    {
        ch2PlayerStandBlend += (1f - ch2PlayerStandBlend) * (1f - MathF.Exp(-5.5f * dt));

        if (uiBlocking) return;

        float moveDir = 0f;
        if (Raylib.IsKeyDown(KeyboardKey.W) || Raylib.IsKeyDown(KeyboardKey.Up)) moveDir += 1f;
        if (Raylib.IsKeyDown(KeyboardKey.S) || Raylib.IsKeyDown(KeyboardKey.Down)) moveDir -= 1f;

        if (MathF.Abs(moveDir) > 0.01f)
        {
            ch2PlayerAisleZ = Math.Clamp(ch2PlayerAisleZ + moveDir * 1.85f * dt, -3.95f, 2.35f);
        }

        // Bước 0: Đứng gần cabin tài xế (Z >= 1.85f) và bấm [E]/[F] hỏi bác Ba
        if (ch2InvestigationStep == 0 && ch2PlayerAisleZ >= 1.85f
            && (Raylib.IsKeyPressed(KeyboardKey.E) || Raylib.IsKeyPressed(KeyboardKey.F)))
        {
            StartDialogue(
                HT("Tu", "Tú"),
                HT("\"Uncle Ba... the man in the dark raincoat who got on at Old Canal Bridge—which stop is he getting off at?\"",
                   "\"Bác Ba ơi... cái ông mặc áo mưa mới lên ở Cầu Kênh Rạch Cũ hồi nãy á, ổng xuống trạm nào vậy bác?\""),
                stage: 2,
                talkingToNpc: false,
                mode: "ch2_inv_ask_driver"
            );
        }
        // Bước 1: Đi ngược xuống băng ghế cuối (Z <= -3.55f) và bấm [E]/[F] nhặt mẩu báo 2018
        else if (ch2InvestigationStep == 1 && ch2PlayerAisleZ <= -3.55f
            && (Raylib.IsKeyPressed(KeyboardKey.E) || Raylib.IsKeyPressed(KeyboardKey.F)))
        {
            ch2ClueNewspaperFound = true;
            ch2InspectingNewspaper = true;
            StartDialogue(
                HT("Tu", "Tú"),
                HT("\"A yellowed newspaper clipping wedged in the back seat... 'Nov 14, 2018: Night bus plunges off Old Canal Bridge; male passenger in raincoat missing...' 2018?!\"",
                   "\"Mẩu báo ố vàng kẹt dưới khe ghế... 'Ngày 14/11/2018: Xe buýt đêm lao xuống Cầu Kênh Rạch Cũ, một hành khách nam mặc áo mưa mất tích...' 2018?!\""),
                stage: 2,
                talkingToNpc: false,
                mode: "ch2_inv_newspaper"
            );
        }
    }

    static void DrawCh2InnerThoughtBanner()
    {
        if (ch2ThoughtTimer <= 0f || string.IsNullOrEmpty(ch2ThoughtText)) return;

        float fade = Math.Clamp(ch2ThoughtTimer / 0.6f, 0f, 1f);
        int alpha = (int)(235 * fade);
        int bgAlpha = (int)(165 * fade);

        float textW = Raylib.MeasureTextEx(viFont, ch2ThoughtText, 21f, 1f).X;
        float boxW = MathF.Min(ScreenWidth - 120f, textW + 48f);
        float boxX = (ScreenWidth - boxW) * 0.5f;
        float boxY = ScreenHeight - 210f;

        Raylib.DrawRectangle((int)boxX, (int)boxY, (int)boxW, 44, new Color(8, 10, 15, bgAlpha));
        Raylib.DrawRectangleLines((int)boxX, (int)boxY, (int)boxW, 44, new Color(140, 165, 190, (int)(120 * fade)));

        float tx = (ScreenWidth - textW) * 0.5f;
        Raylib.DrawTextEx(viFont, ch2ThoughtText, new Vector2(tx, boxY + 11f), 21f, 1f, new Color(225, 232, 242, alpha));
    }

    static void DrawCh2TicketOverlay()
    {
        int w = 460, h = 270;
        int x = (ScreenWidth - w) / 2;
        int y = (ScreenHeight - h) / 2;

        Raylib.DrawRectangle(x, y, w, h, new Color(235, 228, 210, 245));
        Raylib.DrawRectangleLines(x + 8, y + 8, w - 16, h - 16, new Color(70, 62, 52, 220));

        Raylib.DrawTextEx(viFont, HT("ROUTE 09 NIGHT BUS TICKET", "VÉ XE BUÝT TUYẾN SỐ 09 (ĐÊM)"), new Vector2(x + 28, y + 24), 22f, 1f, new Color(35, 30, 25, 255));
        Raylib.DrawTextEx(viFont, HT("Fare: 7,000 VND  •  22:30", "Giá vé: 7.000 VNĐ  •  22:30"), new Vector2(x + 28, y + 54), 18f, 1f, new Color(70, 65, 58, 255));
        Raylib.DrawLine(x + 24, y + 84, x + w - 24, y + 84, new Color(90, 82, 72, 180));

        Raylib.DrawTextEx(viFont, HT("Stops: Ben Thanh -> Hang Xanh -> Binh Trieu -> Depot", "Lộ trình: Bến Thành -> Hàng Xanh -> Bình Triệu -> Bến Cuối"), new Vector2(x + 28, y + 100), 17f, 1f, new Color(40, 38, 35, 255));
        Raylib.DrawTextEx(viFont, HT("[NOTE] Old Canal Bridge stop removed in 2018.", "[GHI CHÚ] Trạm Cầu Kênh Rạch Cũ đã ngưng hoạt động từ 2018."), new Vector2(x + 28, y + 138), 18f, 1f, new Color(175, 32, 32, 255));
        Raylib.DrawTextEx(viFont, HT("Tu: \"Wait... why is Old Canal Bridge crossed out?\"", "Tú: \"Ủa... sao trạm Cầu Kênh Rạch Cũ lại bị gạch bỏ từ 2018?\""), new Vector2(x + 28, y + 182), 18f, 1f, new Color(30, 45, 75, 255));
        Raylib.DrawTextEx(viFont, HT("[T / ESC] Close", "[T / ESC] Đóng vé"), new Vector2(x + w - 150, y + h - 38), 17f, 1f, new Color(80, 75, 68, 220));
    }

    static void DrawCh2NewspaperOverlay()
    {
        int w = 520, h = 290;
        int x = (ScreenWidth - w) / 2;
        int y = (ScreenHeight - h) / 2;

        Raylib.DrawRectangle(x, y, w, h, new Color(214, 202, 176, 248));
        Raylib.DrawRectangleLines(x + 8, y + 8, w - 16, h - 16, new Color(55, 48, 40, 230));

        Raylib.DrawTextEx(viFont, HT("SAIGON NIGHT CHRONICLE — NOV 14, 2018", "TIN ĐÊM SÀI GÒN — NGÀY 14/11/2018"), new Vector2(x + 26, y + 22), 21f, 1f, new Color(35, 28, 22, 255));
        Raylib.DrawLine(x + 24, y + 52, x + w - 24, y + 52, new Color(60, 52, 44, 200));

        DrawCh2WrappedText(
            HT("A late-night Route 09 bus skidded off Old Canal Bridge during heavy rain. Rescue teams recovered the vehicle at dawn, but one male passenger wearing a dark raincoat was never found.",
               "Rạng sáng 14/11/2018, một xe buýt đêm tuyến 09 mất lái lao xuống Cầu Kênh Rạch Cũ giữa mưa lớn. Lực lượng cứu hộ trục vớt được xe nhưng một hành khách nam mặc áo mưa sẫm màu mất tích dưới dòng nước."),
            x + 26, y + 68, w - 52, 19f, new Color(32, 28, 24, 255)
        );

        Raylib.DrawTextEx(viFont, HT("[T / ESC / ENTER] Continue", "[T / ESC / ENTER] Tiếp tục"), new Vector2(x + w - 230, y + h - 38), 17f, 1f, new Color(130, 30, 30, 240));
    }

    static void UpdateCh2DrowsySleep(float dt)
    {
        // Diễn ra từ 10.0s đến 20.5s trong Act CitySuburbs
        const float sleepStart = 10.0f;
        const float deepSleepStart = 14.8f;
        const float wakeStart = 17.8f;
        const float wakeEnd = 20.5f;

        if (ch2ActTimer < sleepStart || ch2ActTimer > wakeEnd)
        {
            ch2SleepFade += (0f - ch2SleepFade) * (1f - MathF.Exp(-6.0f * dt));
            ch2SleepPitchOffset += (0f - ch2SleepPitchOffset) * (1f - MathF.Exp(-5.0f * dt));
            ch2SleepRollOffset += (0f - ch2SleepRollOffset) * (1f - MathF.Exp(-5.0f * dt));
            ch2IsDrowsySleeping = false;
            return;
        }

        if (ch2ActTimer < deepSleepStart)
        {
            float p = (ch2ActTimer - sleepStart) / (deepSleepStart - sleepStart);
            float smooth = p * p * (3f - 2f * p);
            float struggleBlink = MathF.Sin(p * MathF.PI * 2.2f) * 0.14f * (1f - p);
            ch2SleepFade = Math.Clamp(smooth + struggleBlink, 0f, 1f);
            ch2SleepPitchOffset = -0.34f * smooth;
            ch2SleepRollOffset = 0.09f * smooth;
            ch2IsDrowsySleeping = ch2SleepFade > 0.75f;
        }
        else if (ch2ActTimer < wakeStart)
        {
            ch2SleepFade = 1.0f;
            ch2SleepPitchOffset = -0.36f + MathF.Sin(ch2VisualTime * 2.4f) * 0.015f;
            ch2SleepRollOffset = 0.10f;
            ch2IsDrowsySleeping = true;
            ch2RoadScroll += 9.0f * dt;
        }
        else
        {
            float w = (ch2ActTimer - wakeStart) / (wakeEnd - wakeStart);
            float wakeEase = 1f - MathF.Pow(1f - w, 3f);
            ch2SleepFade = Math.Clamp(1f - wakeEase, 0f, 1f);
            ch2SleepPitchOffset = -0.36f * (1f - wakeEase);
            ch2SleepRollOffset = 0.10f * (1f - wakeEase);
            ch2IsDrowsySleeping = w < 0.35f;
        }
    }

    static void DrawCh2SleepEyelidOverlay()
    {
        if (ch2SleepFade <= 0.005f) return;

        int blackAlpha = (int)(Math.Pow(ch2SleepFade, 1.15f) * 255f);
        Raylib.DrawRectangle(0, 0, ScreenWidth, ScreenHeight, new Color(0, 0, 0, Math.Clamp(blackAlpha, 0, 255)));

        int lidHeight = (int)(ScreenHeight * 0.54f * ch2SleepFade);
        int softEdge = 48;

        Raylib.DrawRectangle(0, 0, ScreenWidth, lidHeight, Color.Black);
        for (int i = 0; i < softEdge; i++)
        {
            int a = (int)(220f * (1f - i / (float)softEdge) * ch2SleepFade);
            Raylib.DrawRectangle(0, lidHeight + i, ScreenWidth, 1, new Color(0, 0, 0, Math.Clamp(a, 0, 255)));
        }

        int bottomY = ScreenHeight - lidHeight;
        Raylib.DrawRectangle(0, bottomY, ScreenWidth, lidHeight, Color.Black);
        for (int i = 0; i < softEdge; i++)
        {
            int a = (int)(220f * (1f - i / (float)softEdge) * ch2SleepFade);
            Raylib.DrawRectangle(0, bottomY - i, ScreenWidth, 1, new Color(0, 0, 0, Math.Clamp(a, 0, 255)));
        }
    }

    static void UpdateCh2PassengerAnimations(float dt)
    {
        bool stoppingForWorker = ch2CurrentAct == Ch2Act.Boarding && ch2ActTimer >= 26.5f && ch2ActTimer <= 32.5f;
        bool stoppingForAuntie = ch2CurrentAct == Ch2Act.Boarding && ch2ActTimer >= 48.5f && ch2ActTimer <= 54.5f;
        bool stoppingForLinh = ch2CurrentAct == Ch2Act.Boarding && ch2ActTimer >= 62.5f && ch2ActTimer <= 66.0f;
        bool stoppingForEntity = ch2CurrentAct == Ch2Act.RaincoatGuest && ch2ActTimer <= 7.5f;

        if (ch2CurrentAct != Ch2Act.SurvivalTiming && ch2CurrentAct != Ch2Act.FinalArrival)
        {
            float targetSpeed = (stoppingForWorker || stoppingForAuntie || stoppingForLinh || stoppingForEntity) ? 2.2f : 14.5f;
            ch2BusSpeed += (targetSpeed - ch2BusSpeed) * (1f - MathF.Exp(-2.8f * dt));
        }

        if (ch2WorkerOnBus && ch2CurrentAct == Ch2Act.Boarding && ch2ActTimer >= 27.0f)
        {
            if (StepNpcAlight(ref ch2WorkerState, dt, 1.35f))
            {
                ch2WorkerOnBus = false;
                ch2StopIndex = 1;
            }
        }

        if (ch2AuntieOnBus && ch2CurrentAct == Ch2Act.Boarding && ch2ActTimer >= 49.0f)
        {
            if (StepNpcAlight(ref ch2AuntieState, dt, 1.15f))
            {
                ch2AuntieOnBus = false;
                ch2StopIndex = 2;
            }
        }

        if (ch2LinhOnBus && ch2CurrentAct == Ch2Act.Boarding && ch2ActTimer >= 62.8f)
        {
            if (StepNpcAlight(ref ch2LinhState, dt, 1.35f))
            {
                ch2LinhOnBus = false;
            }
        }

        if (ch2RaincoatBoarded && !ch2EntityWalkFinished && ch2CurrentAct == Ch2Act.RaincoatGuest)
        {
            const float backSeatZ = -4.55f;
            float walkSpeed = 1.08f;

            if (ch2EntityState.Mode == Ch2TransitMode.DoorStep)
            {
                ch2EntityState.YawDeg = 90f;
                ch2EntityState.Pos.X += walkSpeed * 0.85f * dt;
                ch2EntityState.WalkPhase += dt * 6.5f;

                if (ch2EntityState.Pos.X >= 0f)
                {
                    ch2EntityState.Pos.X = 0f;
                    ch2EntityState.Mode = Ch2TransitMode.WalkingAisle;
                    ch2EntityState.YawDeg = 180f;
                }
            }
            else if (ch2EntityState.Mode == Ch2TransitMode.WalkingAisle)
            {
                ch2EntityState.YawDeg = 180f;
                ch2EntityState.Pos.Z -= walkSpeed * dt;
                ch2EntityState.WalkPhase += dt * 6.8f;
                ch2EntityZ = ch2EntityState.Pos.Z;

                if (ch2EntityState.Pos.Z <= backSeatZ)
                {
                    ch2EntityState.Pos = new Vector3(0.0f, 0f, -4.60f);
                    ch2EntityState.Mode = Ch2TransitMode.Seated;
                    ch2EntityState.YawDeg = 0f;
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
            state.Mode = Ch2TransitMode.WalkingAisle;
            state.Pos.X = 0f;
            state.YawDeg = 0f;
        }

        if (state.Mode == Ch2TransitMode.WalkingAisle)
        {
            state.YawDeg = 0f;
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
            state.YawDeg = -90f;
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
        if (isTalking || ch2InspectingTicket || ch2InspectingNewspaper) return;

        for (int i = ch2LastBeatIndex + 1; i < ch2NarrativeBeats.Length; i++)
        {
            var beat = ch2NarrativeBeats[i];
            if (beat.Act != ch2CurrentAct) continue;

            if (ch2ActTimer >= beat.ActTime)
            {
                ch2LastBeatIndex = i;
                string speaker = HT(beat.SpeakerEn, beat.SpeakerVi);
                string line = HT(beat.LineEn, beat.LineVi);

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

                // Cho phép Tú chọn tin nhắn trả lời Mẹ ở beat thứ 2 của Boarding
                if (beat.Act == Ch2Act.Boarding && MathF.Abs(beat.ActTime - 16.5f) < 0.2f && !ch2MomReplyDone)
                {
                    string[] options =
                    [
                        HT("Reply Mom: \"I'm almost at Binh Trieu Bridge, Mom.\"", "Nhắn Mẹ: \"Con sắp qua Cầu Bình Triệu rồi mẹ ơi.\""),
                        HT("Reply Mom: \"Heavy rain tonight, don't wait up by the gate.\"", "Nhắn Mẹ: \"Trời mưa lớn lắm, mẹ đừng đứng chờ cửa nha.\"")
                    ];
                    StartDialogue(speaker, line, stage: 1, options: options, talkingToNpc: false, mode: "ch2_mom_reply");
                }
                else if (beat.Act == Ch2Act.CitySuburbs && !ch2DriverChoiceDone)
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
                ResolveCh2MonologueChain();
            }
        }
    }

    static void ResolveCh2MonologueChain()
    {
        if (subChoiceMode == "ch2_inv_ask_driver")
        {
            subChoiceMode = "ch2_inv_driver_reply";
            StartDialogue(
                HT("Uncle Ba (Driver)", "Bác Ba (Tài xế)"),
                HT("\"What passenger? Since that college girl got off at Binh Trieu, I haven't stopped or opened the doors once!\"",
                   "\"Khách nào? Từ hồi con bé sinh viên xuống ở Bình Triệu tới giờ bác chạy một mạch luôn, có ghé trạm nào mở cửa đâu!\""),
                stage: 2,
                talkingToNpc: false,
                mode: "ch2_inv_driver_reply"
            );
            return;
        }

        if (subChoiceMode == "ch2_inv_driver_reply")
        {
            ForceCloseCh2Dialogue();
            ch2InvestigationStep = 1;
            ch2RaincoatBoarded = false; // Thực thể biến mất khỏi băng ghế cuối sau cú chớp đèn
            ch2LightsFlickerOff = true;
            ch2FlickerDuration = 0.42f;
            TriggerCh2InnerThought(
                HT("The back bench is empty... Wait—there's a trail of canal water and a piece of paper at the back seat!",
                   "Băng ghế cuối trống trơn... Khoan đã, có vệt nước đọng và mẩu giấy gì kẹt ở ghế cuối!"),
                4.8f
            );
            Raylib.GetMouseDelta();
            return;
        }

        if (subChoiceMode == "ch2_inv_newspaper")
        {
            ForceCloseCh2Dialogue();
            ch2InspectingNewspaper = false;
            ch2PlayerAisleZ = -2.85f;
            ch2PlayerStandBlend = 0f;
            ch2RaincoatBoarded = true;
            TransitionCh2Act(Ch2Act.IllusionShift);
            ch2StopIndex = 6; // 00:00: Trạm Không Tên // KM 09
            ch2LightsFlickerOff = true;
            ch2FlickerDuration = 0.55f;
            StartCh2HorrorBgm();
            TriggerCh2InnerThought(
                HT("The radio died! That smell of canal mud is right behind my neck—hold Right-Click!",
                   "Đài FM tắt phụt rồi! Mùi bùn kênh nồng nặc ngay sau gáy—giữ Chuột Phải ngoái lại mau!"),
                4.8f
            );
            Raylib.GetMouseDelta();
            return;
        }

        ForceCloseCh2Dialogue();
        Raylib.GetMouseDelta();
    }

    static void ResolveCh2DialogueChoice()
    {
        if (subChoiceMode == "ch2_mom_reply")
        {
            ch2MomReplyDone = true;
            ch2MomReplyVariant = selectedOption;
            subChoiceMode = "";
            TriggerCh2InnerThought(
                HT("Message sent. Press [T] anytime to check your bus ticket.",
                   "Đã gửi tin nhắn cho Mẹ. Bấm [T] bất cứ lúc nào để xem vé xe."),
                3.6f
            );
            ForceCloseCh2Dialogue();
            Raylib.GetMouseDelta();
            return;
        }

        if (subChoiceMode == "ch2_driver_chat")
        {
            ch2DriverChoiceDone = true;
            subChoiceMode = "";
            string reply = selectedOption == 0
                ? HT("Haha, college deadlines! Watch out past Old Canal Bridge though—the fog jams the radio and makes your ears ring like someone's calling your name.",
                     "Haha, chạy đồ án hả cháu! Qua khúc Kênh Rạch Cũ sương dày hay làm nhiễu sóng đài, tai cứ ù ù như có ai gọi tên mình vậy đó.")
                : HT("Yeah, dead quiet past Old Canal Bridge. The fog there jams the radio and makes your ears ring like someone's calling your name.",
                     "Ừ, qua Kênh Rạch Cũ là vắng tanh à. Sương ở đó làm nhiễu sóng đài, tai cứ ù ù như có ai gọi tên mình vậy đó.");

            StartDialogue(HT("Uncle Ba (Driver)", "Bác Ba (Tài xế)"), reply, stage: 2, talkingToNpc: false);
            return;
        }

        ForceCloseCh2Dialogue();
        Raylib.GetMouseDelta();
    }

    static void UpdateCh2SurvivalMechanic(float dt)
    {
        if (ch2FlickerDuration > 0f)
        {
            ch2FlickerDuration -= dt;
            if (ch2FlickerDuration <= 0f)
            {
                ch2LightsFlickerOff = false;
            }
        }
        else if (ch2FlickerWarning > 0f)
        {
            ch2FlickerWarning -= dt;
            if (ch2FlickerWarning <= 0f)
            {
                ch2LightsFlickerOff = true;
                ch2FlickerDuration = 0.55f + (float)rng.NextDouble() * 0.40f;
                ch2FlickerCooldown = ch2SurvivalWave == 2
                    ? 6.2f + (float)rng.NextDouble() * 3.0f
                    : 7.5f + (float)rng.NextDouble() * 3.5f;

                if (!ch2FirstFlickerHintShown)
                {
                    ch2FirstFlickerHintShown = true;
                    TriggerCh2InnerThought(
                        HT("Lights are out—can't see it! Face forward and catch my breath!",
                           "Đèn tắt rồi, không thấy gì cả... phải quay lên hít thở trước khi đèn sáng lại!"),
                        3.8f
                    );
                }
            }
        }
        else if (ch2CurrentAct == Ch2Act.SurvivalTiming && ch2WaveRestTimer <= 0f)
        {
            ch2FlickerCooldown -= dt;
            if (ch2FlickerCooldown <= 0f)
            {
                ch2FlickerWarning = 0.55f;
            }
        }

        if (ch2CurrentAct != Ch2Act.SurvivalTiming)
        {
            if (ch2CurrentAct == Ch2Act.FinalArrival)
            {
                ch2FinalDepotTimer += dt;
                ch2BusSpeed = MathF.Max(0f, ch2BusSpeed - 1.5f * dt);
                if (ch2FinalDepotTimer >= 4.2f)
                {
                    bool allClues = ch2ClueTicketChecked && ch2ClueNewspaperFound && ch2ClueFakeCallRejected;
                    ch2Ending = allClues ? Ch2Ending.TrueEnding : Ch2Ending.SurvivedToDepot;
                }
            }
            return;
        }

        // Khoảng nghỉ 4.5s giữa Đợt 1 và Đợt 2
        if (ch2WaveRestTimer > 0f)
        {
            ch2WaveRestTimer -= dt;
            ch2Breath = MathF.Min(Ch2MaxBreath, ch2Breath + Ch2BreathRecoverRate * 1.2f * dt);
            ch2IsExhausted = false;
            if (ch2WaveRestTimer <= 0f)
            {
                ch2SurvivalWave = 2;
                ch2SurvivalTimer = 0f;
                TriggerCh2InnerThought(
                    HT("The fog is thickening again—it's coming back faster!",
                       "Sương mù lại ập tới rồi—nó đang tiến lại nhanh hơn!"),
                    3.5f
                );
            }
            return;
        }

        ch2SurvivalTimer += dt;

        // Xử lý cuộc gọi giả giọng Mẹ ở Đợt 2 (tại mốc 11s của Đợt 2)
        if (ch2SurvivalWave == 2 && !ch2FakeCallTriggered && ch2SurvivalTimer >= 11.0f)
        {
            ch2FakeCallTriggered = true;
            ch2FakeCallActive = true;
            ch2FakeCallTimer = 0f;
            Raylib.SetSoundPitch(voiceStaticSound, 0.72f);
            Raylib.PlaySound(voiceStaticSound);
        }

        if (ch2FakeCallActive)
        {
            ch2FakeCallTimer += dt;
            // Bấm [X] dập máy -> an toàn & ghi nhận manh mối
            if (Raylib.IsKeyPressed(KeyboardKey.X))
            {
                ch2FakeCallActive = false;
                ch2ClueFakeCallRejected = true;
                TriggerCh2InnerThought(
                    HT("Hung up! That wasn't Mom's voice—it was repeating my own text!",
                       "Dập máy kịp rồi! Đó không phải giọng Mẹ—nó đang nhại lại tin nhắn của mình!"),
                    3.8f
                );
            }
            // Bấm [C] nghe máy hoặc để reo quá 5.5s -> tụt mạnh nhịp thở & thực thể lao tới
            else if (Raylib.IsKeyPressed(KeyboardKey.C) || ch2FakeCallTimer >= 5.5f)
            {
                ch2FakeCallActive = false;
                ch2Breath = MathF.Max(0f, ch2Breath - 38f);
                ch2EntityZ += 2.6f;
                if (ch2Breath <= 0f) ch2IsExhausted = true;
                TriggerCh2InnerThought(
                    HT("Static screeching from the speaker—\"Tu... almost at Binh Trieu...\" My chest feels crushed!",
                       "Tiếng rè chói tai từ loa thoại—\"Tú ơi... sắp qua Bình Triệu...\" Ngực nghẹt thở quá!"),
                    4.0f
                );
            }
        }

        // Nhịp thở
        if (ch2IsLookingBack)
        {
            float effectiveDrain = ch2LightsFlickerOff ? 1.5f : Ch2BreathDrainRate;
            ch2Breath -= effectiveDrain * dt;
            if (ch2Breath <= 0f)
            {
                ch2Breath = 0f;
                ch2IsExhausted = true;
            }
        }
        else
        {
            ch2Breath = MathF.Min(Ch2MaxBreath, ch2Breath + Ch2BreathRecoverRate * dt);
            if (ch2IsExhausted && ch2Breath >= 20f)
            {
                ch2IsExhausted = false;
            }
        }

        // Khóa chân thực thể khi đã nghiêng người nhìn thấy nó VÀ đèn đang sáng
        bool entityFrozen = ch2PeekAmount > 0.65f && !ch2LightsFlickerOff;
        if (!entityFrozen)
        {
            float waveMult = ch2SurvivalWave == 2 ? 1.24f : 1.0f;
            float duration = ch2SurvivalWave == 2 ? Ch2Wave2Duration : Ch2Wave1Duration;
            float urgency = waveMult + (ch2SurvivalTimer / duration) * 0.25f;
            ch2EntityZ += 1.08f * urgency * dt;
        }

        // Chạm ngưỡng bắt -> Kích hoạt Jumpscare cận cảnh 1.8s
        if (ch2EntityZ >= -3.65f)
        {
            StartCh2Jumpscare();
            return;
        }

        // Hoàn thành Đợt 1 -> Vào khoảng nghỉ 4.5s
        if (ch2SurvivalWave == 1 && ch2SurvivalTimer >= Ch2Wave1Duration)
        {
            ch2WaveRestTimer = Ch2WaveRestDuration;
            ch2LightsFlickerOff = false;
            ch2FlickerWarning = 0f;
            ch2EntityZ = MathF.Min(ch2EntityZ, -18.5f);
            TriggerCh2InnerThought(
                HT("Uncle Ba hit a straight stretch—catch your breath for a second!",
                   "Bác Ba vừa bẻ lái qua đoạn đường thẳng—tranh thủ hít thở sâu!"),
                3.8f
            );
        }
        // Hoàn thành Đợt 2 -> Về tới Bến Xe Ngoại Ô
        else if (ch2SurvivalWave == 2 && ch2SurvivalTimer >= Ch2Wave2Duration)
        {
            StopCh2HorrorBgm();
            TransitionCh2Act(Ch2Act.FinalArrival);
            ch2StopIndex = 7;
            ch2RaincoatBoarded = false;
            ch2FakeCallActive = false;
            ch2LightsFlickerOff = false;
            ch2FlickerWarning = 0f;
            ch2BusSpeed = 5.0f;
            ch2FinalDepotTimer = 0f;
            TriggerCh2InnerThought(
                HT("Yellow depot lights ahead! Mom's waiting by the gate...",
                   "Ánh đèn vàng bến cuối kia rồi! Mẹ đang đứng chờ ngoài cổng..."),
                3.8f
            );
        }
    }

    // === JUMPSCARE CẬN CẢNH 1.8S (TẬN DỤNG JumpscareSystem.cs) ===
    static void StartCh2Jumpscare()
    {
        StopCh2HorrorBgm();
        EnsureJumpscareTarget();
        ch2JumpscareActive = true;
        ch2JumpscareTimer = 0f;
        ch2FakeCallActive = false;
        jumpscareAudioTriggered = false;
    }

    static void UpdateAndDrawCh2Jumpscare(float dt)
    {
        ch2JumpscareTimer += dt;
        float t = ch2JumpscareTimer;
        float tNorm = Math.Clamp(t / Ch2JumpscareDuration, 0f, 1f);

        // 0.3s: Bùng sáng & phát âm thanh thét từ JumpscareSystem.cs
        if (t >= 0.30f && !jumpscareAudioTriggered)
        {
            jumpscareAudioTriggered = true;
            PlayJumpscareAudioBurst();
        }

        bool flashLit = t >= 0.30f && t < 1.15f && (((int)(t * 24f) % 2) == 0 || t < 0.42f);
        float lunge = t < 0.40f ? 0f : JsSm((t - 0.40f) / 0.35f);
        float scream = t < 0.30f ? 0f : JsSm((t - 0.30f) / 0.15f);
        float twitch = 0.45f + 0.85f * lunge;

        bool usingGlbBus = homeBusModelLoaded;
        float floorY = usingGlbBus ? Props.Ch2GlbCabinFloorY : 0f;
        float baseEyeY = (usingGlbBus ? 1.08f : 1.22f) + floorY;
        float seatZ = usingGlbBus ? -2.85f : -3.15f;

        // 0.1s - 0.3s: Cưỡng bức giật camera xoay thẳng ra sau và zoom cận cảnh
        float snapP = JsSm((t - 0.10f) / 0.20f);
        float shakeAmp = t >= 0.35f && t < 1.25f ? 0.032f * MathF.Exp(-(t - 0.35f) * 2.4f) : 0.004f;
        Vector3 shake = new(
            MathF.Sin(t * 58f) * shakeAmp,
            MathF.Cos(t * 67f) * shakeAmp * 0.75f,
            MathF.Sin(t * 49f) * shakeAmp * 0.4f
        );

        Vector3 camPos = new(0.16f + shake.X, baseEyeY + 0.05f + shake.Y, seatZ + shake.Z);
        float ghostZ = seatZ - (0.72f - 0.24f * lunge); // Áp sát cách mặt ~0.48m
        const float entityScale = 0.74f;

        Vector3 ghostWorldPos = new(0.16f, floorY + 0.01f, ghostZ);
        Vector3 forwardLook = new(0f, baseEyeY + 0.04f, seatZ + 1f);
        Vector3 rearFace = new(0.16f, baseEyeY + 0.03f, ghostZ);

        camera.Position = camPos;
        camera.Target = Vector3.Lerp(forwardLook, rearFace, snapP) + shake * 0.25f;
        float roll = t >= 0.35f ? MathF.Sin(t * 36f) * 0.09f * MathF.Exp(-(t - 0.35f) * 3.0f) : 0f;
        camera.Up = Vector3.Normalize(new Vector3(MathF.Sin(roll), MathF.Cos(roll), 0f));
        camera.FovY = NormalFov - 22f * snapP;

        if (jsTargetLoaded && jsTarget.Id > 0)
        {
            Raylib.BeginTextureMode(jsTarget);
            Raylib.ClearBackground(new Color(4, 5, 8, 255));
            Raylib.BeginMode3D(camera);
            Props.DrawCh2BusInterior(
                rearZ: Ch2IllusionBusRearZ,
                lightsOn: flashLit,
                time: ch2VisualTime + t,
                workerState: ch2WorkerState,
                auntieState: ch2AuntieState,
                linhState: ch2LinhState,
                linhPhoneOn: false,
                entityVisible: false,
                entityState: ch2EntityState,
                entityZ: ghostZ,
                isIllusionMode: true
            );

            if (t >= 0.28f)
            {
                Rlgl.PushMatrix();
                Rlgl.Translatef(ghostWorldPos.X, ghostWorldPos.Y, ghostWorldPos.Z);
                Rlgl.Rotatef(t < 0.55f ? 38f : 12f, 0f, 0f, 1f); // Đầu nghiêng gập sang bên
                Rlgl.Scalef(entityScale, entityScale, entityScale);
                GhostModel.Draw(
                    pos: Vector3.Zero,
                    yawDeg: 0f,
                    time: ch2VisualTime + t,
                    lungeProgress: lunge,
                    twitchIntensity: twitch,
                    screamAmount: scream,
                    brightness: flashLit ? 1.0f : 0.18f
                );
                Rlgl.PopMatrix();
            }
            Raylib.EndMode3D();
            Raylib.EndTextureMode();
        }

        Raylib.BeginDrawing();
        Raylib.ClearBackground(Color.Black);

        if (jsTargetLoaded && jsTarget.Id > 0)
        {
            float aber = t >= 0.35f && t < 1.25f ? 14f * MathF.Exp(-(t - 0.35f) * 2.5f) : 1.5f;
            float zoomBlur = t >= 0.35f && t < 1.15f ? 0.85f * MathF.Exp(-(t - 0.35f) * 3.0f) : 0f;
            DrawJumpscareComposite(aber, zoomBlur);
        }

        jsFlash = (t >= 0.30f && t < 0.42f) ? 0.85f : 0f;
        DrawJumpscareScreenEffects(tNorm, ch2VisualTime + t, isActing: true);

        // 1.2s - 1.8s: Tắt lịm màn hình trước khi hiện Ending 1
        if (t >= 1.20f)
        {
            float blackP = Math.Clamp((t - 1.20f) / 0.55f, 0f, 1f);
            Raylib.DrawRectangle(0, 0, ScreenWidth, ScreenHeight, new Color(0, 0, 0, (int)(255 * blackP)));
        }

        Raylib.EndDrawing();

        if (ch2JumpscareTimer >= Ch2JumpscareDuration)
        {
            ch2JumpscareActive = false;
            ch2Ending = Ch2Ending.CaughtInDark;
        }
    }

    static void DrawCh2Hud()
    {
        var stop = ch2Stops[Math.Clamp(ch2StopIndex, 0, ch2Stops.Length - 1)];
        string stopTitle = HT(stop.NameEn, stop.NameVi);

        Raylib.DrawRectangle(24, 20, 510, 68, new Color(8, 10, 14, 195));
        Raylib.DrawRectangleLines(24, 20, 510, 68, stop.IsGlitched ? new Color(220, 50, 50, 220) : new Color(90, 105, 125, 160));

        Color ledCol = stop.IsGlitched ? new Color(255, 65, 65, 255) : new Color(255, 165, 55, 255);
        Raylib.DrawTextEx(viFont, $"{stop.TimeText}  •  {stopTitle}", new Vector2(38, 30), 20f, 1f, ledCol);
        Raylib.DrawTextEx(viFont, GetCh2Objective(), new Vector2(38, 56), 18f, 1f, new Color(205, 212, 224, 220));

        // Hiển thị thông báo cuộc gọi giả giọng Mẹ ở Đợt 2
        if (ch2FakeCallActive)
        {
            int cw = 360, ch = 112;
            int cx = 28, cy = ScreenHeight - ch - 36;
            float pulse = 0.5f + 0.5f * MathF.Sin(ch2VisualTime * 22f);
            Raylib.DrawRectangle(cx, cy, cw, ch, new Color(16, 18, 24, 235));
            Raylib.DrawRectangleLines(cx, cy, cw, ch, new Color(235, 65, 65, (int)(160 + 95 * pulse)));

            string mimicked = ch2MomReplyVariant == 0
                ? HT("\"Tu... almost at Binh Trieu...\"", "\"Tú ơi... sắp qua Bình Triệu...\"")
                : HT("\"Tu... don't wait by the gate...\"", "\"Tú ơi... đừng chờ cửa nha...\"");

            Raylib.DrawTextEx(viFont, HT("INCOMING CALL: MOM (?)", "CUỘC GỌI ĐẾN: MẸ (?)"), new Vector2(cx + 18, cy + 14), 19f, 1f, new Color(255, 95, 95, 255));
            Raylib.DrawTextEx(viFont, mimicked, new Vector2(cx + 18, cy + 44), 17f, 1f, new Color(220, 225, 235, 230));
            Raylib.DrawTextEx(viFont, HT("[X] Hang Up    •    [C] Answer", "[X] Dập máy    •    [C] Nghe máy"), new Vector2(cx + 18, cy + 76), 17f, 1f, new Color(110, 235, 160, 255));
        }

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