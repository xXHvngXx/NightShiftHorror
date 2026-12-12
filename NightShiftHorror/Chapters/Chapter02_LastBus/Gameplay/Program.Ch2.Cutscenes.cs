using System.Numerics;
using Raylib_cs;

partial class Program
{
    static float ch2EndingFade = 0f;

    static void UpdateAndDrawCh2EndingScreen(float dt)
    {
        ch2EndingFade = MathF.Min(1f, ch2EndingFade + dt * 1.4f);
        var (title, body) = GetCh2EndingText(ch2Ending);

        if (Raylib.IsKeyPressed(KeyboardKey.R))
        {
            StartChapter2FromHome();
            return;
        }

        if (Raylib.IsKeyPressed(KeyboardKey.Escape))
        {
            ReturnToHome();
            return;
        }

        Raylib.BeginDrawing();
        Raylib.ClearBackground(new Color(5, 6, 9, 255));

        byte alpha = (byte)(255 * ch2EndingFade);
        Color titleCol = ch2Ending switch
        {
            Ch2Ending.TrueEnding => new Color((byte)95, (byte)235, (byte)195, alpha),
            Ch2Ending.SurvivedToDepot => new Color((byte)255, (byte)238, (byte)64, alpha),
            _ => new Color((byte)255, (byte)52, (byte)110, alpha)
        };

        float titleW = Raylib.MeasureTextEx(viFont, title, 36f, 1.2f).X;
        Raylib.DrawTextEx(viFont, title, new Vector2((ScreenWidth - titleW) * 0.5f, ScreenHeight * 0.28f), 36f, 1.2f, titleCol);

        DrawCh2WrappedText(body, ScreenWidth * 0.22f, ScreenHeight * 0.40f, ScreenWidth * 0.56f, 24f, new Color((byte)230, (byte)235, (byte)242, alpha));

        int cluesFound = (ch2ClueTicketChecked ? 1 : 0) + (ch2ClueNewspaperFound ? 1 : 0) + (ch2ClueFakeCallRejected ? 1 : 0);
        string clueSummary = HT($"Clues uncovered: {cluesFound}/3  (Ticket  •  2018 Clipping  •  Mimic Call)",
                                $"Manh mối thu thập: {cluesFound}/3  (Vé xe  •  Báo 2018  •  Cuộc gọi giả)");
        float clueW = Raylib.MeasureTextEx(viFont, clueSummary, 19f, 1f).X;
        Raylib.DrawTextEx(viFont, clueSummary, new Vector2((ScreenWidth - clueW) * 0.5f, ScreenHeight * 0.62f), 19f, 1f, new Color((byte)150, (byte)185, (byte)215, alpha));

        string prompt = HT("[R] Replay Chapter 2    •    [ESC] Return to Main Menu", "[R] Chơi lại Tập 2    •    [ESC] Về màn hình chính");
        float promptW = Raylib.MeasureTextEx(viFont, prompt, 20f, 1f).X;
        Raylib.DrawTextEx(viFont, prompt, new Vector2((ScreenWidth - promptW) * 0.5f, ScreenHeight * 0.72f), 20f, 1f, new Color((byte)160, (byte)170, (byte)185, alpha));

        Raylib.EndDrawing();
    }

    static void DrawCh2WrappedText(string text, float x, float y, float maxWidth, float fontSize, Color color)
    {
        string[] words = text.Split(' ');
        string line = "";
        float cursorY = y;

        for (int i = 0; i < words.Length; i++)
        {
            string testLine = line.Length == 0 ? words[i] : $"{line} {words[i]}";
            if (Raylib.MeasureTextEx(viFont, testLine, fontSize, 1f).X > maxWidth && line.Length > 0)
            {
                Raylib.DrawTextEx(viFont, line, new Vector2(x, cursorY), fontSize, 1f, color);
                cursorY += fontSize + 10f;
                line = words[i];
            }
            else
            {
                line = testLine;
            }
        }

        if (line.Length > 0)
        {
            Raylib.DrawTextEx(viFont, line, new Vector2(x, cursorY), fontSize, 1f, color);
        }
    }

    static int ch2IntroLineIndex = 0;
    static float ch2BoardingCutsceneTimer = 0f;
    static float ch2IntroFadeAlpha = 1f;

    static void StartChapter2IntroSequence()
    {
        ch2IntroLineIndex = 0;
        ch2BoardingCutsceneTimer = 0f;
        ch2IntroFadeAlpha = 1f;
        TransitionCh2Act(Ch2Act.IntroMonologue);
        StartDialogue(
            HT("Tu", "Tú"),
            HT(ch2IntroMonologue[0].LineEn, ch2IntroMonologue[0].LineVi),
            stage: 2,
            talkingToNpc: false
        );
    }

    static void UpdateAndDrawCh2IntroMonologue(float dt)
    {
        UpdateTypewriter(dt, GetSpeakerPitch("Tú"));
        bool textFinished = (int)visibleChars >= fullText.Length;

        if (!textFinished && (Raylib.IsKeyPressed(KeyboardKey.Space) || Raylib.IsKeyPressed(KeyboardKey.F) || IsConfirmKeyPressed()))
        {
            visibleChars = fullText.Length;
        }
        else if (textFinished && (IsConfirmKeyPressed() || Raylib.IsKeyPressed(KeyboardKey.Space) || Raylib.IsKeyPressed(KeyboardKey.F)))
        {
            ch2IntroLineIndex++;
            if (ch2IntroLineIndex < ch2IntroMonologue.Length)
            {
                StartDialogue(
                    HT("Tu", "Tú"),
                    HT(ch2IntroMonologue[ch2IntroLineIndex].LineEn, ch2IntroMonologue[ch2IntroLineIndex].LineVi),
                    stage: 2,
                    talkingToNpc: false
                );
            }
            else
            {
                isTalking = false;
                StopDialogueVoice();
                dialogueStage = 0;
                TransitionCh2Act(Ch2Act.BoardingCutscene);
                ch2BoardingCutsceneTimer = 0f;
                ch2IntroFadeAlpha = 1f;
                Raylib.GetMouseDelta();
            }
        }

        Raylib.BeginDrawing();
        Raylib.ClearBackground(new Color(4, 5, 8, 255));
        DrawVignette(145);

        string header = HT("22:25  •  CENTRAL BUS STATION (RAINY NIGHT)", "22:25  •  TRẠM TRUNG TÂM BẾN THÀNH (ĐÊM MƯA)");
        Raylib.DrawTextEx(viFont, header, new Vector2(36, 28), 18f, 1f, new Color(130, 145, 165, 200));

        DrawDialogueBox();
        Raylib.EndDrawing();
    }

    static void UpdateAndDrawCh2BoardingCutscene(float dt)
    {
        const float TotalDuration = 7.5f;
        ch2BoardingCutsceneTimer += dt;
        ch2IntroFadeAlpha = MathF.Max(0f, ch2IntroFadeAlpha - dt * 0.85f);

        bool usingGlbBus = homeBusModelLoaded;
        float floorY = usingGlbBus ? Props.Ch2GlbCabinFloorY : 0f;
        float baseEyeHeight = usingGlbBus ? 1.08f : 1.22f;
        float seatZ = usingGlbBus ? -2.85f : -3.15f;
        Vector3 finalSeatEye = new(0.68f, baseEyeHeight + floorY, seatZ);

        Vector3 camPos;
        Vector3 camLook;

        if (ch2BoardingCutsceneTimer < 2.8f)
        {
            float p = Math.Clamp(ch2BoardingCutsceneTimer / 2.8f, 0f, 1f);
            float s = p * p * (3f - 2f * p);
            camPos = Vector3.Lerp(new Vector3(3.1f, floorY + 1.65f, 7.6f), new Vector3(2.15f, floorY + 1.48f, 4.3f), s);
            camLook = Vector3.Lerp(new Vector3(0.0f, floorY + 1.15f, 3.2f), new Vector3(-0.45f, floorY + 1.15f, 3.3f), s);
        }
        else if (ch2BoardingCutsceneTimer < 5.4f)
        {
            float p = Math.Clamp((ch2BoardingCutsceneTimer - 2.8f) / 2.6f, 0f, 1f);
            float s = p * p * (3f - 2f * p);
            camPos = Vector3.Lerp(new Vector3(0.05f, floorY + 1.52f, 2.6f), new Vector3(0.15f, floorY + 1.45f, -0.8f), s);
            camLook = Vector3.Lerp(new Vector3(-0.55f, floorY + 1.08f, 1.1f), new Vector3(0.55f, floorY + 1.05f, -2.5f), s);
        }
        else
        {
            float p = Math.Clamp((ch2BoardingCutsceneTimer - 5.4f) / 2.1f, 0f, 1f);
            float s = p * p * (3f - 2f * p);
            camPos = Vector3.Lerp(new Vector3(0.15f, floorY + 1.45f, -0.8f), finalSeatEye, s);
            camLook = Vector3.Lerp(new Vector3(0.55f, floorY + 1.05f, -2.5f), finalSeatEye + new Vector3(0f, -0.04f, 1f), s);
        }

        camera.Position = camPos;
        camera.Target = camLook;
        camera.Up = Vector3.UnitY;
        camera.FovY += (62.0f - camera.FovY) * (1f - MathF.Exp(-5.0f * dt));

        Raylib.BeginDrawing();
        Raylib.ClearBackground(new Color(5, 7, 11, 255));

        Raylib.BeginMode3D(camera);
        Props.DrawCh2NightEnvironment(0f, ch2BoardingCutsceneTimer, cityArea: true);
        Props.DrawCh2BusInterior(
            rearZ: Ch2NormalBusRearZ,
            lightsOn: true,
            time: ch2BoardingCutsceneTimer,
            workerState: ch2WorkerState,
            auntieState: ch2AuntieState,
            linhState: ch2LinhState,
            linhPhoneOn: false,
            entityVisible: false,
            entityState: ch2EntityState,
            entityZ: -4.6f,
            isIllusionMode: false
        );
        Raylib.EndMode3D();

        DrawVignette(115);

        int barH = 74;
        Raylib.DrawRectangle(0, 0, ScreenWidth, barH, Color.Black);
        Raylib.DrawRectangle(0, ScreenHeight - barH, ScreenWidth, barH, Color.Black);

        string caption = ch2BoardingCutsceneTimer < 2.8f
            ? HT("22:30 - Last Route 09 bus idling at Central Station in the rain", "22:30 - Chuyến xe buýt số 09 cuối cùng chờ khách giữa đêm mưa")
            : (ch2BoardingCutsceneTimer < 5.4f
                ? HT("Warm yellow cabin lights and a handful of late commuters", "Khoang xe ấm ánh đèn vàng cùng vài hành khách về khuya")
                : HT("Taking the window seat near the back as the engine rumbles to life", "Ngồi vào hàng ghế bên cửa kính khi tiếng máy xe bắt đầu nổ giòn"));

        float capW = Raylib.MeasureTextEx(viFont, caption, 22f, 1f).X;
        DrawViText(caption, (int)((ScreenWidth - capW) * 0.5f), ScreenHeight - 50, 22, Color.RayWhite);

        if (ch2IntroFadeAlpha > 0f)
        {
            Raylib.DrawRectangle(0, 0, ScreenWidth, ScreenHeight, new Color(0, 0, 0, (int)(ch2IntroFadeAlpha * 255)));
        }

        Raylib.EndDrawing();

        if (ch2BoardingCutsceneTimer >= TotalDuration || Raylib.IsKeyPressed(KeyboardKey.Space) || Raylib.IsKeyPressed(KeyboardKey.Enter))
        {
            TransitionCh2Act(Ch2Act.Boarding);
            ch2LookYaw = 0f;
            ch2LookPitch = -0.04f;
            camera.FovY = NormalFov;
            Raylib.GetMouseDelta();
        }
    }
}