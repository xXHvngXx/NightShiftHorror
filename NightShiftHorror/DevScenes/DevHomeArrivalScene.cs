using System.Numerics;
using Raylib_cs;

partial class Program
{
    static readonly bool EnableDevHomeArrivalShortcut = true;

    static bool devHomeArrivalActive = false;
    static bool devHomeSkipInputThisFrame = false;
    static int devHomePrevGameScene = -2;

    // 0: Chạy từ trạm xe về nhà | 1: Thoại với mẹ | 2: Quay đầu nhìn đầu hẻm
    // 3: Quay lại thoải mái -> lộ mặt thực thể + tiếng rít trầm | 4: Vụt tắt đen kịt
    static int devHomePhase = 0;
    static float devHomeTime = 0f;
    static float devHomePhaseTime = 0f;
    static int devHomeDialogueIdx = 0;
    static float devHomeVisibleChars = 0f;
    static int devHomeLastSpokenChar = -1;

    static Vector3 devHomeCamPos = Vector3.Zero;
    static float devHomeCamYaw = 0f;   // 0 = nhìn thẳng vào nhà (+Z), ~2.45 = quay lại đầu hẻm
    static float devHomeCamPitch = 0f;
    static float devHomeCamRoll = 0f;
    static float devHomeCamFov = 56f;
    static float devHomeBlackAlpha = 1f;
    static bool devHomeScreechPlayed = false;

    static Sound devLowScreechSound;
    static bool devLowScreechLoaded = false;

    static readonly (string SpeakerEn, string SpeakerVi, string TextEn, string TextVi, bool IsGhostHint)[] devHomeDialogueLines =
    [
        ("MOM", "MẸ",
         "Why is the bus so late tonight, Tu? I've been waiting out here for so long...",
         "Sao hôm nay xe về trễ dữ vậy con? Mẹ đứng đợi ngoài này nãy giờ...",
         false),

        ("TU", "TÚ",
         "The bus ran into some trouble on the way, Mom. I'm home now, let's go inside.",
         "Dạ nãy xe gặp chút chuyện giữa đường nên chạy chậm á mẹ. Con về tới rồi, mình vô nhà đi mẹ.",
         false),

        ("MOM", "MẸ",
         "Yeah... hey Tu... did anyone get off the bus with you just now? Why do I see... someone standing at the alley entrance staring in...",
         "Ừ... mà này Tú... lúc nãy có ai bước xuống xe chung với con không? Sao mẹ thấy... có người đang đứng ngoài đầu hẻm nhìn vô...",
         true)
    ];

    static void HandleDevHomeArrivalShortcut()
    {
        if (!EnableDevHomeArrivalShortcut) return;

        if (gameScene >= -2 && !devHomeArrivalActive && !devGhostTalkActive && Raylib.IsKeyPressed(KeyboardKey.F8))
        {
            EnterDevHomeArrivalScene();
        }
    }

    static void EnterDevHomeArrivalScene()
    {
        if (homeBgmLoaded && Raylib.IsMusicStreamPlaying(homeBgm))
        {
            Raylib.StopMusicStream(homeBgm);
        }
        StopCh2HorrorBgm();

        devHomePrevGameScene = gameScene;
        devHomeArrivalActive = true;
        devHomeSkipInputThisFrame = true;
        isPaused = false;
        isTalking = false;

        EnsureDevLowScreechLoaded();
        ResetDevHomeArrivalState();

        Raylib.HideCursor();
        Raylib.GetMouseDelta();
    }

    static void ResetDevHomeArrivalState()
    {
        devHomePhase = 0;
        devHomeTime = 0f;
        devHomePhaseTime = 0f;
        devHomeDialogueIdx = 0;
        devHomeVisibleChars = 0f;
        devHomeLastSpokenChar = -1;

        devHomeCamPos = new Vector3(0.0f, 1.50f, 1.5f);
        devHomeCamYaw = 0f;
        devHomeCamPitch = -0.02f;
        devHomeCamRoll = 0f;
        devHomeCamFov = 56.0f;
        devHomeBlackAlpha = 1f;
        devHomeScreechPlayed = false;

        if (devLowScreechLoaded && devLowScreechSound.FrameCount > 0 && Raylib.IsSoundPlaying(devLowScreechSound))
        {
            Raylib.StopSound(devLowScreechSound);
        }
    }

    static void ExitDevHomeArrivalScene()
    {
        if (devLowScreechLoaded && devLowScreechSound.FrameCount > 0 && Raylib.IsSoundPlaying(devLowScreechSound))
        {
            Raylib.StopSound(devLowScreechSound);
        }

        devHomeArrivalActive = false;
        gameScene = devHomePrevGameScene;
        Raylib.ShowCursor();
    }

    static string FindScreechAudioPath()
    {
        string[] searchDirs =
        [
            Path.Combine("Assets", "Audio"),
            Path.Combine("Assets", "audio"),
            Path.Combine(AppContext.BaseDirectory, "Assets", "Audio"),
            Path.Combine(AppContext.BaseDirectory, "Assets", "audio")
        ];

        string[] preferredNames =
        [
            "quickJS.mp3",
            "quickjs.mp3",
            "screech.mp3",
            "low_screech.mp3"
        ];

        foreach (string dir in searchDirs)
        {
            if (!Directory.Exists(dir)) continue;

            foreach (string name in preferredNames)
            {
                string full = Path.Combine(dir, name);
                if (File.Exists(full)) return full;
            }
        }

        return "";
    }

    static void EnsureDevLowScreechLoaded()
    {
        if (devLowScreechLoaded) return;

        string customAudioPath = FindScreechAudioPath();
        if (!string.IsNullOrEmpty(customAudioPath))
        {
            devLowScreechSound = Raylib.LoadSound(customAudioPath);
            if (devLowScreechSound.FrameCount > 0)
            {
                Raylib.SetSoundVolume(devLowScreechSound, 1.0f);
                devLowScreechLoaded = true;
                return;
            }
        }

        try
        {
            const int sampleRate = 22050;
            const float duration = 1.45f;
            int sampleCount = (int)(sampleRate * duration);
            short[] pcm = new short[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleRate;
                float env = MathF.Min(1f, t / 0.04f) * MathF.Exp(-t * 1.35f);
                float sub = MathF.Sin(2f * MathF.PI * (52f - t * 14f) * t) * 0.55f
                          + MathF.Sin(2f * MathF.PI * (79f - t * 18f) * t) * 0.35f;
                float screechFreq = 215f + MathF.Sin(t * 28f) * 14f - t * 45f;
                float screech = MathF.Tanh(MathF.Sin(2f * MathF.PI * screechFreq * t) * 2.8f) * 0.32f;
                pcm[i] = (short)(Math.Clamp((sub + screech) * env * 0.85f, -1f, 1f) * 32000f);
            }

            string tempWav = Path.Combine(Path.GetTempPath(), "nightshift_low_screech.wav");
            using (FileStream fs = File.Create(tempWav))
            using (BinaryWriter bw = new(fs))
            {
                int dataBytes = pcm.Length * 2;
                bw.Write("RIFF"u8);
                bw.Write(36 + dataBytes);
                bw.Write("WAVE"u8);
                bw.Write("fmt "u8);
                bw.Write(16);
                bw.Write((short)1);
                bw.Write((short)1);
                bw.Write(sampleRate);
                bw.Write(sampleRate * 2);
                bw.Write((short)2);
                bw.Write((short)16);
                bw.Write("data"u8);
                bw.Write(dataBytes);
                for (int i = 0; i < pcm.Length; i++) bw.Write(pcm[i]);
            }

            devLowScreechSound = Raylib.LoadSound(tempWav);
            Raylib.SetSoundVolume(devLowScreechSound, 0.95f);
        }
        catch { }

        devLowScreechLoaded = true;
    }

    static float SmootherStep01(float x)
    {
        x = Math.Clamp(x, 0f, 1f);
        return x * x * x * (x * (x * 6f - 15f) + 10f);
    }

    static void TriggerDevScreechOnce()
    {
        if (devHomeScreechPlayed) return;
        devHomeScreechPlayed = true;
        if (devLowScreechLoaded && devLowScreechSound.FrameCount > 0)
        {
            Raylib.PlaySound(devLowScreechSound);
        }
    }

    static void UpdateAndDrawDevHomeArrivalScene(float dt)
    {
        if (devHomeSkipInputThisFrame)
        {
            devHomeSkipInputThisFrame = false;
        }
        else if (Raylib.IsKeyPressed(KeyboardKey.Escape) || Raylib.IsKeyPressed(KeyboardKey.F8))
        {
            ExitDevHomeArrivalScene();
            return;
        }

        if (Raylib.IsKeyPressed(KeyboardKey.R))
        {
            ResetDevHomeArrivalState();
            return;
        }

        devHomeTime += dt;
        devHomePhaseTime += dt;

        bool advancePressed = Raylib.IsKeyPressed(KeyboardKey.Space)
            || Raylib.IsKeyPressed(KeyboardKey.Enter)
            || Raylib.IsMouseButtonPressed(MouseButton.Left);

        const float porchStopZ = 13.05f;
        const float figureZ = 14.35f;
        const float alleyLookYaw = 2.45f; // ~140 độ ngoái nhìn ra đầu hẻm tự nhiên

        if (devHomePhase == 0)
        {
            // Nhịp 0: Tú bước xuống khỏi xe buýt và chạy hối hả về phía hiên nhà
            const float runDuration = 4.2f;
            float p = Math.Clamp(devHomePhaseTime / runDuration, 0f, 1f);
            float ease = 1f - MathF.Pow(1f - p, 2.2f);

            float z = 1.5f + (porchStopZ - 1.5f) * ease;
            float stepFreq = 11.5f * (1f - p * 0.45f);
            float bobY = MathF.Abs(MathF.Sin(devHomePhaseTime * stepFreq)) * 0.055f * (1f - p * 0.7f);
            float swayX = MathF.Cos(devHomePhaseTime * stepFreq * 0.5f) * 0.035f * (1f - p * 0.7f);

            devHomeCamPos = new Vector3(swayX, 1.50f + bobY, z);
            devHomeCamYaw = 0f;
            devHomeCamPitch = -0.02f + MathF.Sin(devHomePhaseTime * stepFreq) * 0.008f * (1f - p);
            devHomeCamRoll = 0f;
            devHomeCamFov = 56.0f;
            devHomeBlackAlpha = MathF.Max(0f, 1f - devHomePhaseTime * 1.4f);

            if (p >= 1f || advancePressed)
            {
                devHomeCamPos = new Vector3(0f, 1.50f, porchStopZ);
                devHomeCamYaw = 0f;
                devHomeCamPitch = -0.02f;
                devHomeBlackAlpha = 0f;
                devHomePhase = 1;
                devHomePhaseTime = 0f;
                devHomeDialogueIdx = 0;
                devHomeVisibleChars = 0f;
                devHomeLastSpokenChar = -1;
            }
        }
        else if (devHomePhase == 1)
        {
            // Nhịp 1: Đối thoại trước hiên nhà với Mẹ
            float breathe = MathF.Sin(devHomeTime * 2.4f) * 0.005f;
            devHomeCamPos = new Vector3(0f, 1.50f + breathe, porchStopZ);
            devHomeCamFov = 56.0f;

            var line = devHomeDialogueLines[devHomeDialogueIdx];
            string fullLine = HT(line.TextEn, line.TextVi);

            if (devHomeVisibleChars < fullLine.Length)
            {
                devHomeVisibleChars = MathF.Min(fullLine.Length, devHomeVisibleChars + 22f * dt);
                int curIdx = (int)devHomeVisibleChars;
                if (curIdx > devHomeLastSpokenChar && curIdx < fullLine.Length)
                {
                    devHomeLastSpokenChar = curIdx;
                    char c = fullLine[curIdx];
                    if (!char.IsWhiteSpace(c) && curIdx % 3 == 0 && voiceStaticSound.FrameCount > 0)
                    {
                        float basePitch = line.SpeakerVi == "TÚ" ? 0.92f : (line.IsGhostHint ? 0.68f : 1.08f);
                        Raylib.SetSoundPitch(voiceStaticSound, basePitch + ((curIdx * 7) % 5) * 0.02f);
                        Raylib.SetSoundVolume(voiceStaticSound, 0.22f);
                        Raylib.PlaySound(voiceStaticSound);
                    }
                }
            }

            if (advancePressed)
            {
                if ((int)devHomeVisibleChars < fullLine.Length)
                {
                    devHomeVisibleChars = fullLine.Length;
                }
                else
                {
                    devHomeDialogueIdx++;
                    if (devHomeDialogueIdx < devHomeDialogueLines.Length)
                    {
                        devHomeVisibleChars = 0f;
                        devHomeLastSpokenChar = -1;
                    }
                    else
                    {
                        devHomePhase = 2;
                        devHomePhaseTime = 0f;
                        devHomeVisibleChars = 0f;
                    }
                }
            }
        }
        else if (devHomePhase == 2)
        {
            // Nhịp 2: Tú bình thản ngoái đầu nhìn ra phía đầu hẻm (mượt, không phòng vệ)
            const float lookAwayDuration = 3.6f;
            float turnT = SmootherStep01(devHomePhaseTime / 0.95f);
            devHomeCamYaw = alleyLookYaw * turnT;
            devHomeCamPitch = -0.02f - 0.015f * MathF.Sin(turnT * MathF.PI); // Hơi cúi nhẹ tự nhiên khi xoay cổ
            devHomeCamRoll = 0.018f * MathF.Sin(turnT * MathF.PI);           // Nghiêng đầu nhẹ theo quán tính
            devHomeCamFov = 56.0f;

            float breathe = MathF.Sin(devHomeTime * 2.2f) * 0.005f;
            devHomeCamPos = new Vector3(0.03f * turnT, 1.50f + breathe, porchStopZ);

            string alleyThought = HT("There's nobody out there, Mom... the bus already left...",
                                     "Đâu có ai đâu mẹ... xe chạy đi mất rồi mà...");
            if (devHomePhaseTime > 0.65f)
            {
                devHomeVisibleChars = MathF.Min(alleyThought.Length, devHomeVisibleChars + 24f * dt);
            }

            // Nhích sớm âm thanh quickJS.mp3 trước lúc quay lại ~0.35s để bù độ trễ đoạn nổ nốt trầm
            if (devHomePhaseTime >= lookAwayDuration - 0.35f)
            {
                TriggerDevScreechOnce();
            }

            if (devHomePhaseTime >= lookAwayDuration || (devHomePhaseTime > 1.3f && advancePressed))
            {
                TriggerDevScreechOnce();
                devHomePhase = 3;
                devHomePhaseTime = 0f;
                devHomeVisibleChars = 0f;
            }
        }
        else if (devHomePhase == 3)
        {
            // Nhịp 3: Quay mặt lại một cách thoải mái, thư giãn -> ánh mắt chạm phải thực thể -> vụt tắt
            const float turnBackDuration = 0.85f;
            float backT = SmootherStep01(devHomePhaseTime / turnBackDuration);

            devHomeCamYaw = alleyLookYaw * (1f - backT);
            devHomeCamPitch = -0.02f + 0.012f * MathF.Sin(backT * MathF.PI);
            devHomeCamRoll = -0.015f * MathF.Sin(backT * MathF.PI);

            float breathe = MathF.Sin(devHomeTime * 2.2f) * 0.005f;
            devHomeCamPos = new Vector3(0.03f * (1f - backT), 1.50f + breathe, porchStopZ);

            // Nửa đầu giữ FOV thoải mái (56°), nửa sau khi thực thể lọt vào tầm mắt mới siết nhẹ tiêu cự
            float gazeFocusT = SmoothStep01((devHomePhaseTime - 0.38f) / 0.55f);
            devHomeCamFov = 56.0f - 8.5f * gazeFocusT;

            TriggerDevScreechOnce();

            // Vụt tắt đột ngột sau khi quay thẳng mặt và nốt trầm vang lên trọn vẹn
            if (devHomePhaseTime >= 1.48f)
            {
                devHomeBlackAlpha = Math.Clamp((devHomePhaseTime - 1.48f) / 0.16f, 0f, 1f);
            }

            if (devHomePhaseTime >= 1.72f)
            {
                devHomeBlackAlpha = 1f;
                devHomePhase = 4;
                devHomePhaseTime = 0f;
            }
        }
        else if (devHomePhase == 4)
        {
            devHomeBlackAlpha = 1f;
        }

        Vector3 lookDir = new(
            MathF.Sin(devHomeCamYaw) * MathF.Cos(devHomeCamPitch),
            MathF.Sin(devHomeCamPitch),
            MathF.Cos(devHomeCamYaw) * MathF.Cos(devHomeCamPitch)
        );
        Vector3 rightAxis = Vector3.Normalize(Vector3.Cross(lookDir, Vector3.UnitY));
        Vector3 rolledUp = Vector3.Normalize(Vector3.UnitY * MathF.Cos(devHomeCamRoll) + rightAxis * MathF.Sin(devHomeCamRoll));

        camera.Position = devHomeCamPos;
        camera.Target = devHomeCamPos + lookDir;
        camera.Up = rolledUp;
        camera.FovY = devHomeCamFov;

        Raylib.BeginDrawing();
        Raylib.ClearBackground(new Color(4, 5, 8, 255));

        if (devHomePhase < 4)
        {
            Raylib.BeginMode3D(camera);

            bool isGhostRevealed = devHomePhase >= 3;
            DrawDevAlleyAndHouse(devHomeTime, isGhostRevealed, devHomePhase == 0 ? devHomePhaseTime : 99f);

            if (!isGhostRevealed)
            {
                DrawDevMotherFigure(new Vector3(0.0f, 0.16f, figureZ), devHomeCamPos, devHomeTime);
            }
            else
            {
                float revealZoomZ = MathF.Max(13.82f, figureZ - 0.48f);
                float headTilt = -12f + MathF.Sin(devHomeTime * 58f) * 2.2f;
                float headPitch = 4f + MathF.Cos(devHomeTime * 47f) * 1.5f;

                Rlgl.PushMatrix();
                Rlgl.Translatef(0.0f, 0.16f, revealZoomZ);
                Rlgl.Scalef(0.79f, 0.79f, 0.79f);
                GhostModel.Draw(
                    pos: Vector3.Zero,
                    yawDeg: 180f,
                    time: 0f,
                    lungeProgress: 0f,
                    twitchIntensity: 0f,
                    screamAmount: 0f,
                    brightness: 0.45f,
                    headTiltDeg: headTilt,
                    headPitchDeg: headPitch,
                    headYawDeg: MathF.Sin(devHomeTime * 41f) * 2.0f
                );
                Rlgl.PopMatrix();
            }

            Raylib.EndMode3D();
        }

        int vigAlpha = devHomePhase == 3
            ? (int)(155 + 90 * SmoothStep01((devHomePhaseTime - 0.35f) / 0.55f))
            : 155;
        DrawVignette(vigAlpha);

        int barH = 68;
        Raylib.DrawRectangle(0, 0, ScreenWidth, barH, Color.Black);
        Raylib.DrawRectangle(0, ScreenHeight - barH, ScreenWidth, barH, Color.Black);

        if (devHomePhase == 1)
        {
            var line = devHomeDialogueLines[devHomeDialogueIdx];
            string speaker = HT(line.SpeakerEn, line.SpeakerVi);
            string fullLine = HT(line.TextEn, line.TextVi);
            string sub = fullLine[..Math.Clamp((int)devHomeVisibleChars, 0, fullLine.Length)];
            DrawDevHomeSubtitle(speaker, sub, line.IsGhostHint);
        }
        else if (devHomePhase == 2 && devHomeVisibleChars > 0f)
        {
            string speaker = HT("TU", "TÚ");
            string fullLine = HT("There's nobody out there, Mom... the bus already left...",
                                 "Đâu có ai đâu mẹ... xe chạy đi mất rồi mà...");
            string sub = fullLine[..Math.Clamp((int)devHomeVisibleChars, 0, fullLine.Length)];
            DrawDevHomeSubtitle(speaker, sub, isEerie: false);
        }

        if (devHomeBlackAlpha > 0f)
        {
            Raylib.DrawRectangle(0, 0, ScreenWidth, ScreenHeight, new Color((byte)0, (byte)0, (byte)0, (byte)(devHomeBlackAlpha * 255f)));
        }

        if (devHomePhase < 4)
        {
            Raylib.DrawTextEx(viFont, "[DEV CUTSCENE: HOME ARRIVAL]  •  [SPACE] Tiếp  •  [R] Chạy lại  •  [F8/ESC] Thoát",
                new Vector2(24, 22), 16f, 1f, new Color(175, 185, 200, 190));
        }
        else if (devHomePhaseTime > 1.2f)
        {
            string endHint = HT("[R] Replay Cutscene    •    [F8 / ESC] Exit Preview", "[R] Xem lại Cutscene    •    [F8 / ESC] Thoát");
            float hw = Raylib.MeasureTextEx(viFont, endHint, 20f, 1f).X;
            Raylib.DrawTextEx(viFont, endHint, new Vector2((ScreenWidth - hw) * 0.5f, ScreenHeight * 0.52f), 20f, 1f, new Color(165, 175, 190, 210));
        }

        Raylib.EndDrawing();
    }

    static void DrawDevAlleyAndHouse(float time, bool porchLightDead, float busDepartTime)
    {
        Raylib.DrawCube(new Vector3(0f, -0.05f, 6f), 4.4f, 0.1f, 26f, new Color(16, 18, 22, 255));
        Raylib.DrawCube(new Vector3(-2.35f, 1.3f, 6f), 0.3f, 2.6f, 22f, new Color(22, 24, 29, 255));
        Raylib.DrawCube(new Vector3(2.35f, 1.3f, 6f), 0.3f, 2.6f, 22f, new Color(22, 24, 29, 255));

        float streetFlicker = (MathF.Sin(time * 29f) * MathF.Cos(time * 17f)) > -0.65f ? 1f : 0.25f;
        Raylib.DrawCylinder(new Vector3(-1.85f, 0f, -2.5f), 0.06f, 0.08f, 3.6f, 8, new Color(30, 34, 40, 255));
        Raylib.DrawSphere(new Vector3(-1.65f, 3.55f, -2.5f), 0.12f,
            new Color((byte)(210 * streetFlicker), (byte)(195 * streetFlicker), (byte)(150 * streetFlicker), (byte)255));

        if (busDepartTime < 2.6f)
        {
            float busZ = -1.5f - busDepartTime * 5.5f;
            byte tailAlpha = (byte)Math.Clamp((int)((1f - busDepartTime / 2.6f) * 230f), 0, 255);
            Raylib.DrawCube(new Vector3(-0.9f, 0.85f, busZ), 0.35f, 0.16f, 0.1f, new Color((byte)235, (byte)30, (byte)35, tailAlpha));
            Raylib.DrawCube(new Vector3(0.9f, 0.85f, busZ), 0.35f, 0.16f, 0.1f, new Color((byte)235, (byte)30, (byte)35, tailAlpha));
        }

        Color wallCol = porchLightDead ? new Color(26, 28, 34, 255) : new Color(92, 84, 68, 255);
        Color trimCol = porchLightDead ? new Color(18, 20, 24, 255) : new Color(54, 46, 38, 255);
        Color doorCol = porchLightDead ? new Color(22, 18, 16, 255) : new Color(88, 52, 32, 255);

        Raylib.DrawCube(new Vector3(0f, 0.08f, 14.3f), 4.4f, 0.16f, 2.2f, porchLightDead ? new Color(20, 22, 26, 255) : new Color(68, 66, 62, 255));
        Raylib.DrawCube(new Vector3(0f, 1.85f, 15.4f), 4.6f, 3.7f, 0.4f, wallCol);
        Raylib.DrawCube(new Vector3(0f, 2.75f, 14.35f), 4.6f, 0.14f, 2.1f, trimCol);
        Raylib.DrawCube(new Vector3(-1.95f, 1.45f, 13.55f), 0.18f, 2.6f, 0.18f, trimCol);
        Raylib.DrawCube(new Vector3(1.95f, 1.45f, 13.55f), 0.18f, 2.6f, 0.18f, trimCol);

        Raylib.DrawCube(new Vector3(0f, 1.25f, 15.18f), 1.32f, 2.25f, 0.08f, trimCol);
        Color innerRoomCol = porchLightDead ? new Color(6, 7, 10, 255) : new Color(235, 190, 115, 255);
        Raylib.DrawCube(new Vector3(0f, 1.22f, 15.21f), 1.12f, 2.10f, 0.04f, innerRoomCol);

        Rlgl.PushMatrix();
        Rlgl.Translatef(-0.56f, 1.22f, 15.16f);
        Rlgl.Rotatef(-68f, 0f, 1f, 0f);
        Raylib.DrawCube(new Vector3(0.28f, 0f, 0f), 0.56f, 2.08f, 0.06f, doorCol);
        Rlgl.PopMatrix();

        Color bulbCol = porchLightDead ? new Color(28, 30, 35, 255) : new Color(255, 224, 155, 255);
        Raylib.DrawSphere(new Vector3(0f, 2.62f, 14.25f), 0.09f, bulbCol);

        if (!porchLightDead)
        {
            Raylib.BeginBlendMode(BlendMode.Additive);
            Raylib.DrawCylinder(new Vector3(0f, 0.17f, 14.25f), 1.55f, 1.55f, 0.01f, 24, new Color(255, 200, 110, 38));
            Raylib.EndBlendMode();
        }
    }

    static void DrawDevMotherFigure(Vector3 pos, Vector3 viewerPos, float time)
    {
        FearsBodySpec momSpec = new(
            HeightScale: 0.94f,
            ShoulderWidth: 0.27f,
            ChestRadius: 0.21f,
            BellyRadius: 0.19f,
            LimbThickness: 0.92f,
            HunchAngle: 1.5f,
            IsFemale: true,
            Outfit: FearsOutfitStyle.PlainFabric
        );

        const float bodyYaw = 180f;
        Vector3 headWorldPos = pos + new Vector3(0f, 1.44f, 0f);
        var gaze = Props.ComputeGazeTarget(headWorldPos, bodyYaw, viewerPos, weight: 0.88f);

        Color momShirtCol = new(118, 134, 152, 255);
        Color momHairCol = new(34, 28, 26, 255);

        Props.DrawFearsCharacter(
            pos: pos,
            yawDeg: bodyYaw,
            shirtColor: momShirtCol,
            hairColor: momHairCol,
            spec: momSpec,
            phase: time * 2.1f,
            swing: 0.45f,
            headYaw: gaze.HeadYaw,
            headPitch: gaze.HeadPitch,
            headRoll: gaze.HeadRoll,
            eyeGaze: gaze.EyeGaze,
            faceId: FaceId.None
        );
    }

    static void DrawDevHomeSubtitle(string speaker, string text, bool isEerie)
    {
        int boxW = Math.Min(920, ScreenWidth - 140);
        int boxH = 118;
        int boxX = (ScreenWidth - boxW) / 2;
        int boxY = ScreenHeight - boxH - 82;

        Raylib.DrawRectangle(boxX, boxY, boxW, boxH, new Color(8, 10, 14, 215));
        Raylib.DrawRectangleLines(boxX, boxY, boxW, boxH,
            isEerie ? new Color(175, 65, 65, 200) : new Color(110, 130, 155, 180));

        Color spkCol = speaker == "TÚ" || speaker == "TU"
            ? new Color(125, 195, 245, 255)
            : (isEerie ? new Color(235, 95, 95, 255) : new Color(245, 205, 125, 255));

        Raylib.DrawTextEx(viFont, speaker, new Vector2(boxX + 22, boxY + 14), 19f, 1f, spkCol);
        DrawCh2WrappedText(text, boxX + 22, boxY + 44, boxW - 44, 21f, new Color(232, 236, 242, 245));
    }
}