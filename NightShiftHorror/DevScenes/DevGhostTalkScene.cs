using System.Numerics;
using System.Text;
using Raylib_cs;

partial class Program
{
    // Đổi thành false khi build bản chính thức để khóa hoàn toàn cảnh Dev này
    const bool EnableDevGhostEncounterShortcut = true;

    static bool devGhostTalkActive = false;
    static bool devSkipInputThisFrame = false;
    static int devPrevGameScene = -2;
    static float devGhostTime = 0f;
    static int devGhostLineIndex = 0;
    static float devGhostVisibleChars = 0f;
    static int devGhostLastSpokenChar = -1;
    static float devGhostYawOffset = 0f;
    static float devGhostPitchOffset = 0f;
    static string devLastError = "";

    // Biến điều khiển cơn co giật đầu kiểu bị dại ở Câu 3
    static float devHeadJerkTimer = 0f;
    static float devHeadTiltCurrent = 0f;
    static float devHeadPitchCurrent = 0f;
    static float devHeadYawCurrent = 0f;

    static Sound[] devWhisperSounds = [];
    static bool devWhisperLoaded = false;

    static readonly (string TextVi, string TextEn, float TypingSpeed)[] devGhostDialogueLines =
    [
        ("Có những điều... mà mày... không nên thấy...",
         "There are things... that you... should never see...",
         13.5f),

        ("Mày nghĩ... đêm hôm đó... ai đang đứng ở ngoài?",
         "Who do you think... was standing outside... that night?",
         14.0f),

        ("Chuyến xe này... từ đó... sẽ theo mày... vào...tận...trong...nhà...",
         "This bus... from that moment on... will follow you... all the way... inside... your... house...",
         13.5f)
    ];

    static void HandleDevGhostEncounterShortcut()
    {
        if (!EnableDevGhostEncounterShortcut) return;

        // Kích hoạt bằng phím F9 sau khi màn hình Boot Loading (-3) đã chạy xong
        if (gameScene >= -2 && !devGhostTalkActive && Raylib.IsKeyPressed(KeyboardKey.F9))
        {
            EnterDevGhostTalkScene();
        }
    }

    static void EnterDevGhostTalkScene()
    {
        try
        {
            if (homeBgmLoaded && Raylib.IsMusicStreamPlaying(homeBgm))
            {
                Raylib.StopMusicStream(homeBgm);
            }
            StopCh2HorrorBgm();

            devPrevGameScene = gameScene;
            devGhostTalkActive = true;
            devSkipInputThisFrame = true;
            isPaused = false;
            isTalking = false;
            devLastError = "";

            devGhostTime = 0f;
            devGhostLineIndex = 0;
            devGhostVisibleChars = 0f;
            devGhostLastSpokenChar = -1;
            devGhostYawOffset = 0f;
            devGhostPitchOffset = 0f;
            devHeadJerkTimer = 0f;
            devHeadTiltCurrent = 0f;
            devHeadPitchCurrent = 0f;
            devHeadYawCurrent = 0f;

            EnsureDevWhisperAudioLoaded();
            PlayDevWhisperLine(0);

            Raylib.HideCursor();
            Raylib.GetMouseDelta();
        }
        catch (Exception ex)
        {
            devLastError = ex.ToString();
            File.WriteAllText("dev_crash.txt", devLastError);
        }
    }

    static void ExitDevGhostTalkScene()
    {
        StopAllDevWhispers();
        devGhostTalkActive = false;
        gameScene = devPrevGameScene;

        if (gameScene == -2)
        {
            Raylib.ShowCursor();
        }
        else
        {
            Raylib.GetMouseDelta();
        }
    }

    static bool IsValidWhisperAudioFile(string path)
    {
        try
        {
            FileInfo info = new(path);
            if (!info.Exists || info.Length < 1024) return false;

            using FileStream fs = File.OpenRead(path);
            Span<byte> header = stackalloc byte[4];
            if (fs.Read(header) < 4) return false;

            bool isId3 = header[0] == 'I' && header[1] == 'D' && header[2] == '3';
            bool isMp3Sync = header[0] == 0xFF && (header[1] & 0xE0) == 0xE0;
            bool isRiff = header[0] == 'R' && header[1] == 'I' && header[2] == 'F' && header[3] == 'F';
            bool isOgg = header[0] == 'O' && header[1] == 'g' && header[2] == 'g' && header[3] == 'S';

            return isId3 || isMp3Sync || isRiff || isOgg;
        }
        catch
        {
            return false;
        }
    }

    static void EnsureDevWhisperAudioLoaded()
    {
        if (devWhisperLoaded) return;

        devWhisperSounds = new Sound[devGhostDialogueLines.Length];
        for (int i = 0; i < devGhostDialogueLines.Length; i++)
        {
            string fileName = $"whisper_{i + 1}.mp3";
            string path = Path.Combine("Assets", "Audio", fileName);
            if (!File.Exists(path))
            {
                path = Path.Combine(AppContext.BaseDirectory, "Assets", "Audio", fileName);
            }

            if (IsValidWhisperAudioFile(path))
            {
                devWhisperSounds[i] = Raylib.LoadSound(path);
                Raylib.SetSoundVolume(devWhisperSounds[i], 1.0f);
                Raylib.SetSoundPitch(devWhisperSounds[i], 1.0f);
            }
        }

        devWhisperLoaded = true;
    }

    static void PlayDevWhisperLine(int index)
    {
        StopAllDevWhispers();
        devGhostVisibleChars = 0f;
        devGhostLastSpokenChar = -1;

        // Kích hoạt cơn co giật đầu khi bước sang Câu 3 (index == 2)
        if (index == 2)
        {
            devHeadJerkTimer = 0.75f;
        }
        else
        {
            devHeadJerkTimer = 0f;
            devHeadTiltCurrent = 0f;
            devHeadPitchCurrent = 0f;
            devHeadYawCurrent = 0f;
        }

        if (devWhisperLoaded && index >= 0 && index < devWhisperSounds.Length && devWhisperSounds[index].FrameCount > 0)
        {
            Raylib.PlaySound(devWhisperSounds[index]);
        }
    }

    static void StopAllDevWhispers()
    {
        if (!devWhisperLoaded) return;
        for (int i = 0; i < devWhisperSounds.Length; i++)
        {
            if (devWhisperSounds[i].FrameCount > 0 && Raylib.IsSoundPlaying(devWhisperSounds[i]))
            {
                Raylib.StopSound(devWhisperSounds[i]);
            }
        }
    }

    static void UnloadDevGhostTalkResources()
    {
        if (!devWhisperLoaded) return;
        StopAllDevWhispers();
        for (int i = 0; i < devWhisperSounds.Length; i++)
        {
            if (devWhisperSounds[i].FrameCount > 0)
            {
                Raylib.UnloadSound(devWhisperSounds[i]);
            }
        }
        devWhisperSounds = [];
        devWhisperLoaded = false;
    }

    static float DevHash01(int n)
    {
        float v = MathF.Sin(n * 127.1f + 311.7f) * 43758.5453123f;
        return v - MathF.Floor(v);
    }

    static void UpdateAndDrawDevGhostTalkScene(float dt)
    {
        if (devSkipInputThisFrame)
        {
            devSkipInputThisFrame = false;
        }
        else if (Raylib.IsKeyPressed(KeyboardKey.Escape) || Raylib.IsKeyPressed(KeyboardKey.F9))
        {
            ExitDevGhostTalkScene();
            return;
        }

        try
        {
            devGhostTime += dt;

            // Liếc mắt cực nhẹ nhưng luôn kéo tâm nhìn về thẳng mặt thực thể
            Vector2 md = Raylib.GetMouseDelta();
            devGhostYawOffset = Math.Clamp(devGhostYawOffset - md.X * 0.0010f, -0.10f, 0.10f);
            devGhostPitchOffset = Math.Clamp(devGhostPitchOffset - md.Y * 0.0010f, -0.08f, 0.08f);
            devGhostYawOffset += (0f - devGhostYawOffset) * (1f - MathF.Exp(-5.0f * dt));
            devGhostPitchOffset += (0f - devGhostPitchOffset) * (1f - MathF.Exp(-5.0f * dt));

            // Hiệu ứng đầu co giật thần kinh kiểu bị dại ở Câu 3 (không lắc qua lại đều nhịp)
            if (devGhostLineIndex == 2)
            {
                if (devHeadJerkTimer > 0f)
                {
                    devHeadJerkTimer = MathF.Max(0f, devHeadJerkTimer - dt);
                }

                // Khóa tư thế cổ vặn lệch cố định sang một bên (-13 độ) và hơi cúi gằm (+5 độ)
                const float baseCockedTilt = -13.0f;
                const float baseCockedPitch = 5.0f;

                // Xung co thắt bất quy tắc ở tần số cao (~26Hz)
                int tick = (int)(devGhostTime * 26f);
                float r1 = DevHash01(tick * 3 + 1);
                float r2 = DevHash01(tick * 7 + 5);
                float r3 = DevHash01(tick * 11 + 9);

                // Chỉ bùng phát co giật mạnh ngẫu nhiên (~32% số nhịp), còn lại rung bần bật liên tục
                bool spasmSpike = r1 > 0.68f || devHeadJerkTimer > 0.45f;
                float spikeAmp = spasmSpike ? (5.5f + r2 * 7.5f) : 0f;
                float spikeDir = r3 > 0.5f ? 1f : -1f;

                // Rung cơ liên tục tần số cao quanh khớp cổ (biên độ nhỏ để không kéo vai)
                float tremorTilt = (MathF.Sin(devGhostTime * 68f) + MathF.Cos(devGhostTime * 97f)) * 1.45f;
                float tremorPitch = MathF.Sin(devGhostTime * 83f) * 1.35f;
                float tremorYaw = MathF.Cos(devGhostTime * 74f) * 1.65f;

                float targetTilt = baseCockedTilt + spikeDir * spikeAmp + tremorTilt;
                float targetPitch = baseCockedPitch + (r2 - 0.35f) * (spasmSpike ? 8.5f : 1.5f) + tremorPitch;
                float targetYaw = -spikeDir * (spasmSpike ? (3.5f + r3 * 5.0f) : 0f) + tremorYaw;

                // Tốc độ phản hồi cực gắt để tạo cảm giác giật điện/co cơ đột ngột
                float spasmLerp = 1f - MathF.Exp(-65f * dt);
                devHeadTiltCurrent += (targetTilt - devHeadTiltCurrent) * spasmLerp;
                devHeadPitchCurrent += (targetPitch - devHeadPitchCurrent) * spasmLerp;
                devHeadYawCurrent += (targetYaw - devHeadYawCurrent) * spasmLerp;
            }
            else
            {
                float resetLerp = 1f - MathF.Exp(-14f * dt);
                devHeadTiltCurrent += (0f - devHeadTiltCurrent) * resetLerp;
                devHeadPitchCurrent += (0f - devHeadPitchCurrent) * resetLerp;
                devHeadYawCurrent += (0f - devHeadYawCurrent) * resetLerp;
            }

            var currentLine = devGhostDialogueLines[devGhostLineIndex];
            string textToShow = HT(currentLine.TextEn, currentLine.TextVi);
            bool hasExternalVoice = devWhisperLoaded
                && devGhostLineIndex < devWhisperSounds.Length
                && devWhisperSounds[devGhostLineIndex].FrameCount > 0;

            if (devGhostVisibleChars < textToShow.Length)
            {
                devGhostVisibleChars = MathF.Min(textToShow.Length, devGhostVisibleChars + currentLine.TypingSpeed * dt);
                int curIdx = (int)devGhostVisibleChars;

                if (!hasExternalVoice && curIdx > devGhostLastSpokenChar && curIdx < textToShow.Length)
                {
                    devGhostLastSpokenChar = curIdx;
                    char c = textToShow[curIdx];
                    if (!char.IsWhiteSpace(c) && curIdx % 3 == 0 && voiceStaticSound.FrameCount > 0)
                    {
                        float pitch = 0.56f + ((curIdx * 13) % 7) * 0.025f;
                        Raylib.SetSoundPitch(voiceStaticSound, pitch);
                        Raylib.SetSoundVolume(voiceStaticSound, 0.28f);
                        Raylib.PlaySound(voiceStaticSound);
                    }
                }
            }

            bool advancePressed = Raylib.IsKeyPressed(KeyboardKey.Space)
                || Raylib.IsKeyPressed(KeyboardKey.Enter)
                || Raylib.IsMouseButtonPressed(MouseButton.Left);

            if (advancePressed)
            {
                if ((int)devGhostVisibleChars < textToShow.Length)
                {
                    devGhostVisibleChars = textToShow.Length;
                }
                else
                {
                    devGhostLineIndex = (devGhostLineIndex + 1) % devGhostDialogueLines.Length;
                    PlayDevWhisperLine(devGhostLineIndex);
                }
            }

            if (Raylib.IsKeyPressed(KeyboardKey.R))
            {
                PlayDevWhisperLine(devGhostLineIndex);
            }

            // Camera cố định, đối diện trực diện khuôn mặt thực thể ở cự ly 0.76m
            Vector3 eyePos = new(0.0f, 1.32f, 0.0f);
            Vector3 ghostPos = new(0.0f, 0.0f, 0.76f);

            Vector3 lookDir = new(
                MathF.Sin(devGhostYawOffset) * MathF.Cos(devGhostPitchOffset),
                MathF.Sin(devGhostPitchOffset),
                MathF.Cos(devGhostYawOffset) * MathF.Cos(devGhostPitchOffset)
            );

            camera.Position = eyePos;
            camera.Target = eyePos + lookDir;
            camera.Up = new Vector3(0.0f, 1.0f, 0.0f);
            camera.FovY = 48.0f;

            Raylib.BeginDrawing();
            Raylib.ClearBackground(Color.Black);

            Raylib.BeginMode3D(camera);

            const float entityScale = 0.78f;

            Rlgl.PushMatrix();
            Rlgl.Translatef(ghostPos.X, ghostPos.Y, ghostPos.Z);
            Rlgl.Scalef(entityScale, entityScale, entityScale);

            // Thân và vai đứng im tuyệt đối (twitchIntensity = 0f), chỉ co giật riêng phần đầu
            GhostModel.Draw(
                pos: Vector3.Zero,
                yawDeg: 180f,
                time: 0f,
                lungeProgress: 0f,
                twitchIntensity: 0f,
                screamAmount: 0f,
                brightness: 0.42f,
                headTiltDeg: devHeadTiltCurrent,
                headPitchDeg: devHeadPitchCurrent,
                headYawDeg: devHeadYawCurrent
            );
            Rlgl.PopMatrix();

            Raylib.EndMode3D();

            DrawVignette(245);

            Raylib.DrawRectangle(20, 18, 460, 56, new Color(10, 12, 16, 200));
            Raylib.DrawRectangleLines(20, 18, 460, 56, new Color(220, 75, 75, 210));
            Raylib.DrawTextEx(viFont, "[DEV SCENE] GHOST WHISPER ENCOUNTER", new Vector2(32, 25), 18f, 1f, new Color(255, 95, 95, 255));
            Raylib.DrawTextEx(viFont, "[SPACE] Tiếp  •  [R] Nghe lại  •  [ESC/F9] Thoát", new Vector2(32, 48), 16f, 1f, new Color(195, 205, 218, 220));

            // Vẽ chữ thoại đỏ nhiễu liên tục ngay phía dưới thực thể (không dùng box)
            DrawDevGlitchRedDialogue(textToShow, (int)devGhostVisibleChars);

            if (!string.IsNullOrEmpty(devLastError))
            {
                Raylib.DrawText(devLastError, 20, 90, 16, Color.Red);
            }

            Raylib.EndDrawing();
        }
        catch (Exception ex)
        {
            devLastError = ex.ToString();
            File.WriteAllText("dev_crash.txt", devLastError);
        }
    }

    static void DrawDevGlitchRedDialogue(string fullLine, int visibleCount)
    {
        string rawSub = fullLine[..Math.Clamp(visibleCount, 0, fullLine.Length)];
        if (string.IsNullOrEmpty(rawSub)) return;

        // Tạo hiệu ứng nhiễu ký tự liên tục (đổi ngẫu nhiên 1-2 ký tự mỗi vài khung hình)
        int glitchFrame = (int)(devGhostTime * 28f);
        const string glitchChars = "#@%&*!?/\\~^";
        StringBuilder sb = new(rawSub.Length);
        for (int i = 0; i < rawSub.Length; i++)
        {
            char c = rawSub[i];
            if (!char.IsWhiteSpace(c) && c != '.')
            {
                float h = DevHash01(glitchFrame * 31 + i * 17);
                if (h > 0.945f)
                {
                    int gIdx = (int)(DevHash01(glitchFrame + i * 13) * glitchChars.Length) % glitchChars.Length;
                    sb.Append(glitchChars[gIdx]);
                    continue;
                }
            }
            sb.Append(c);
        }
        string glitchedText = sb.ToString();

        const float fontSize = 27f;
        const float spacing = 1.5f;
        Vector2 textSize = Raylib.MeasureTextEx(viFont, rawSub, fontSize, spacing);

        // Đặt chữ ngay phía dưới thực thể ở vùng tối phía dưới màn hình
        float baseX = (ScreenWidth - textSize.X) * 0.5f;
        float baseY = ScreenHeight - 135f;

        // Rung giật tọa độ liên tục
        float n1 = DevHash01(glitchFrame * 5 + 1) - 0.5f;
        float n2 = DevHash01(glitchFrame * 5 + 2) - 0.5f;
        float intensity = devGhostLineIndex == 2 ? 1.45f : 1.0f;

        float jitterX = n1 * 4.2f * intensity;
        float jitterY = n2 * 2.6f * intensity;

        // Nhấp nháy độ sáng kiểu tín hiệu chập chờn
        byte mainAlpha = (byte)(DevHash01(glitchFrame * 9) > 0.14f ? 245 : 155);

        // Lớp bóng tách quang sai (Chromatic Aberration) lệch hai bên
        float splitOffset = (2.2f + DevHash01(glitchFrame * 13) * 3.5f) * intensity;
        Raylib.DrawTextEx(
            viFont,
            glitchedText,
            new Vector2(baseX + jitterX - splitOffset, baseY + jitterY + 1.0f),
            fontSize,
            spacing,
            new Color((byte)110, (byte)8, (byte)16, (byte)150)
        );
        Raylib.DrawTextEx(
            viFont,
            glitchedText,
            new Vector2(baseX + jitterX + splitOffset, baseY - jitterY - 1.0f),
            fontSize,
            spacing,
            new Color((byte)255, (byte)55, (byte)55, (byte)115)
        );

        // Lớp chữ đỏ máu chính ở trung tâm
        Raylib.DrawTextEx(
            viFont,
            glitchedText,
            new Vector2(baseX + jitterX, baseY + jitterY),
            fontSize,
            spacing,
            new Color((byte)228, (byte)22, (byte)32, mainAlpha)
        );

        // Thỉnh thoảng vẽ thêm một dải chữ bị xé ngang (horizontal tear)
        if (DevHash01(glitchFrame * 19) > 0.72f)
        {
            float tearShift = (DevHash01(glitchFrame * 23) - 0.5f) * 18f * intensity;
            Raylib.DrawTextEx(
                viFont,
                glitchedText,
                new Vector2(baseX + tearShift, baseY + jitterY),
                fontSize,
                spacing,
                new Color((byte)255, (byte)30, (byte)40, (byte)85)
            );
        }
    }
}