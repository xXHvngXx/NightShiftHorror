using System.Diagnostics;
using System.Numerics;
using Raylib_cs;

partial class Program
{
    sealed class LoadingTask(string code, string labelEn, string labelVi, Action execute)
    {
        public string Code { get; } = code;
        public string LabelEn { get; } = labelEn;
        public string LabelVi { get; } = labelVi;
        public Action Execute { get; } = execute;
        public double ElapsedMs { get; set; }
        public bool Done { get; set; }
    }

    static readonly List<LoadingTask> bootTasks = [];
    static int bootTaskIndex = 0;
    static bool bootQueueInitialized = false;
    static bool bootAllCompleted = false;

    static float bootVisualProgress = 0f;
    static float bootTime = 0f;
    static float bootFadeIn = 0f;
    static float bootStepTimer = 0f;
    static float bootCompleteHold = 0f;
    static float bootFadeOut = 0f;
    static float bootReelAngle = 0f;
    static double bootTotalMs = 0.0;
    static readonly Random bootRng = new(909);

    static void InitBootLoadingQueue()
    {
        if (bootQueueInitialized) return;
        bootQueueInitialized = true;
        bootTasks.Clear();

        string viChars =
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~•" +
            "ÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚÝàáâãèéêìíòóôõùúýĂăĐđĨĩŨũƠơƯư" +
            "ẠạẢảẤấẦầẨẩẪẫẬậẮắẰằẲẳẴẵẶặẸẹẺẻẼẽẾếỀềỂểỄễỆệỈỉỊịỌọỎỏỐốỒồỔổỖỗỘộỚớỜờỞởỠỡỢợỤụỦủỨứỪừỬửỮữỰựỲỳỴỵỶỷỸỹ";

        int[] codepoints = viChars.Select(c => (int)c).Distinct().ToArray();
        viFont = Raylib.LoadFontEx(@"C:\Windows\Fonts\segoeui.ttf", 26, codepoints, codepoints.Length);
        Raylib.SetTextureFilter(viFont.Texture, TextureFilter.Bilinear);
        EnsureHomeFonts();

        bootTasks.Add(new LoadingTask(
            "SYS.FB0",
            "Allocating HDR & VHS Render Buffers",
            "Khởi tạo bộ đệm khung hình VHS & RenderTarget",
            () =>
            {
                sceneTarget = Raylib.LoadRenderTexture(ScreenWidth, ScreenHeight);
                Raylib.SetTextureFilter(sceneTarget.Texture, TextureFilter.Bilinear);

                homeSceneTarget = Raylib.LoadRenderTexture(ScreenWidth, ScreenHeight);
                Raylib.SetTextureFilter(homeSceneTarget.Texture, TextureFilter.Bilinear);
                homeTargetLoaded = true;
            }
        ));

        bootTasks.Add(new LoadingTask(
            "FNT.VI",
            "Verifying Unicode & Vietnamese Glyph Atlas",
            "Kiểm tra bộ mã font chữ Việt hóa & tiêu đề VHS",
            () =>
            {
                Raylib.SetTextureFilter(homeTitleFont.Texture, TextureFilter.Bilinear);
                Raylib.SetTextureFilter(homeHeadingFont.Texture, TextureFilter.Bilinear);
                Raylib.SetTextureFilter(homeBodyFont.Texture, TextureFilter.Bilinear);
                Raylib.SetTextureFilter(homeMenuFont.Texture, TextureFilter.Bilinear);
            }
        ));

        bootTasks.Add(new LoadingTask(
            "AUD.DSP",
            "Synthesizing Foley & Streaming Piano BGM",
            "Khởi tạo bộ tổng hợp âm thanh & nhạc nền Piano",
            () =>
            {
                InitAudio();
                EnsureHomeBgm();
                if (homeBgmLoaded)
                {
                    Raylib.SetMusicVolume(homeBgm, 0f);
                }
            }
        ));

        bootTasks.Add(new LoadingTask(
            "GEO.PRP",
            "Loading Convenience Store & Street 9 Models",
            "Nạp mô hình vật thể cửa hàng tiện lợi & phố đêm",
            () =>
            {
                LoadCustomModels();
            }
        ));

        bootTasks.Add(new LoadingTask(
            "RIG.ENT",
            "Rigging Entity Skeleton & Jumpscare Shaders",
            "Nạp khung xương thực thể 3D & hiệu ứng Jumpscare",
            () =>
            {
                GhostModel.EnsureLoaded();
                EnsureJumpscareTarget();
            }
        ));

        bootTasks.Add(new LoadingTask(
            "TEX.FAC",
            "Caching Cast Facial Expressions & Atlas",
            "Nạp biểu cảm khuôn mặt dàn nhân vật",
            () =>
            {
                Props.LoadFaceTextures();
            }
        ));

        bootTasks.Add(new LoadingTask(
            "TEX.WLD",
            "Streaming Environment & Asphalt Textures",
            "Nạp vân bề mặt môi trường & mặt đường ướt",
            () =>
            {
                Props.LoadWorldTextures();
            }
        ));

        bootTasks.Add(new LoadingTask(
            "VEH.09",
            "Preloading Route 09 Night Bus Mesh (.GLB)",
            "Nạp trước mô hình xe buýt đêm tuyến 09 (.GLB)",
            () =>
            {
                EnsureHomeBusModel();
            }
        ));

        bootTasks.Add(new LoadingTask(
            "SCN.RDY",
            "Calibrating First-Person Camera & Tape Deck",
            "Đồng bộ góc nhìn thứ nhất & hệ thống băng từ",
            () =>
            {
                UpdateFirstPersonLook(cafeSeatPos);
                Raylib.GetMouseDelta();
            }
        ));
    }

    static bool UpdateAndDrawBootLoadingScreen(float dt)
    {
        InitBootLoadingQueue();

        float clampedDt = Math.Clamp(dt, 0.001f, 0.05f);
        bootTime += clampedDt;
        bootFadeIn = MathF.Min(1f, bootFadeIn + clampedDt * 1.9f);

        if (homeBgmLoaded && Raylib.IsMusicStreamPlaying(homeBgm))
        {
            Raylib.UpdateMusicStream(homeBgm);
        }

        if (!bootAllCompleted && bootTime >= 0.50f)
        {
            bootStepTimer += clampedDt;
            if (bootStepTimer >= 0.24f && bootTaskIndex < bootTasks.Count)
            {
                bootStepTimer = 0f;
                var task = bootTasks[bootTaskIndex];

                long startTs = Stopwatch.GetTimestamp();
                task.Execute();
                double elapsedMs = Stopwatch.GetElapsedTime(startTs).TotalMilliseconds;

                task.ElapsedMs = elapsedMs;
                task.Done = true;
                bootTotalMs += elapsedMs;
                bootTaskIndex++;

                if (bootTaskIndex >= bootTasks.Count)
                {
                    bootAllCompleted = true;
                }
            }
        }

        float rawTarget = bootTasks.Count == 0
            ? 1f
            : (float)bootTaskIndex / bootTasks.Count;

        const float maxWaveSpeed = 0.44f;
        float diff = rawTarget - bootVisualProgress;
        if (diff > 0f)
        {
            float smoothStep = diff * (1f - MathF.Exp(-5.2f * clampedDt));
            float cappedStep = MathF.Min(smoothStep, maxWaveSpeed * clampedDt);
            bootVisualProgress = MathF.Min(rawTarget, bootVisualProgress + MathF.Max(cappedStep, MathF.Min(diff, 0.16f * clampedDt)));
        }

        bool visualFinished = bootAllCompleted && bootVisualProgress >= 0.996f;
        if (visualFinished)
        {
            bootVisualProgress = 1f;
        }

        float targetReelSpeed = visualFinished ? 0.65f : (3.2f + (1f - bootVisualProgress) * 2.0f);
        bootReelAngle += clampedDt * targetReelSpeed;

        if (homeBgmLoaded && bootVisualProgress > 0.65f)
        {
            float musicRamp = Math.Clamp((bootVisualProgress - 0.65f) / 0.35f, 0f, 1f);
            Raylib.SetMusicVolume(homeBgm, homeMusicVolume * SmoothStep01(musicRamp));
        }

        if (visualFinished)
        {
            bootCompleteHold += clampedDt;
            if (bootCompleteHold >= 0.85f)
            {
                bootFadeOut = MathF.Min(1f, bootFadeOut + clampedDt * 1.15f);
                if (bootFadeOut >= 1f)
                {
                    if (homeBgmLoaded) ApplyAudioVolumes();
                    homeIntro = 0f;
                    gameScene = -2;
                    return false;
                }
            }
        }

        DrawBootLoadingVisuals(visualFinished);
        return false;
    }

    static void DrawBootLoadingVisuals(bool visualFinished)
    {
        int W = ScreenWidth;
        int H = ScreenHeight;

        Font titleFont = homeFontsLoaded ? homeTitleFont : Raylib.GetFontDefault();
        Font headFont = homeFontsLoaded ? homeHeadingFont : Raylib.GetFontDefault();
        Font bodyFont = homeFontsLoaded ? homeBodyFont : Raylib.GetFontDefault();

        Raylib.BeginDrawing();
        Raylib.ClearBackground(HC(4, 6, 12));

        Raylib.DrawRectangleGradientV(0, 0, W, H, HC(7, 11, 24, 255), HC(3, 4, 8, 255));
        int gridStep = 48;
        Color gridCol = HC(120, 145, 195, 11);
        for (int gx = 0; gx < W; gx += gridStep) Raylib.DrawLine(gx, 0, gx, H, gridCol);
        for (int gy = 0; gy < H; gy += gridStep) Raylib.DrawLine(0, gy, W, gy, gridCol);

        float pad = MathF.Max(26f, W * 0.032f);
        float bracket = 26f;
        Color frameCol = HC(195, 210, 240, 125);
        Raylib.DrawLineEx(new Vector2(pad, pad), new Vector2(pad + bracket, pad), 2f, frameCol);
        Raylib.DrawLineEx(new Vector2(pad, pad), new Vector2(pad, pad + bracket), 2f, frameCol);
        Raylib.DrawLineEx(new Vector2(W - pad - bracket, pad), new Vector2(W - pad, pad), 2f, frameCol);
        Raylib.DrawLineEx(new Vector2(W - pad, pad), new Vector2(W - pad, pad + bracket), 2f, frameCol);
        Raylib.DrawLineEx(new Vector2(pad, H - pad - bracket), new Vector2(pad, H - pad), 2f, frameCol);
        Raylib.DrawLineEx(new Vector2(pad, H - pad), new Vector2(pad + bracket, H - pad), 2f, frameCol);
        Raylib.DrawLineEx(new Vector2(W - pad - bracket, H - pad), new Vector2(W - pad, H - pad), 2f, frameCol);
        Raylib.DrawLineEx(new Vector2(W - pad, H - pad - bracket), new Vector2(W - pad, H - pad), 2f, frameCol);

        bool recBlink = ((int)(bootTime * 2.6f) % 2) == 0;
        Raylib.DrawCircle((int)(pad + 18f), (int)(pad + 18f), 5.5f, recBlink ? HC(255, 42, 68, 245) : HC(110, 20, 32, 160));
        DrawVhsText(headFont, "VHS-DECK // BOOT SEQUENCE", pad + 34f, pad + 9f, 16f, 1.8f, HC(215, 224, 242, 210), 1.2f);

        string memStr = $"{bootTotalMs:0.0} ms  •  {bootTaskIndex}/{bootTasks.Count} MODULES";
        float memW = Raylib.MeasureTextEx(headFont, memStr, 15f, 1.4f).X;
        DrawVhsText(headFont, memStr, W - pad - memW - 10f, pad + 9f, 15f, 1.4f, HC(165, 182, 212, 185), 1.0f);

        float centerX = W * 0.5f;
        float centerY = H * 0.45f;

        DrawVhsCassetteEmblem(centerX, centerY - 128f, bootVisualProgress, bootReelAngle);

        string studioTag = "MINH HƯNG & TIẾN DŨNG PRESENTS";
        float stW = Raylib.MeasureTextEx(headFont, studioTag, 15f, 2.6f).X;
        DrawVhsText(headFont, studioTag, centerX - stW * 0.5f, centerY - 56f, 15f, 2.6f, HC(255, 238, 64, 225), 1.3f);

        string brandTitle = "DREAD TO DWELL";
        float btSize = Math.Clamp(W * 0.044f, 38f, 64f);
        float btW = Raylib.MeasureTextEx(titleFont, brandTitle, btSize, 2.0f).X;
        float flick = 0.94f + 0.06f * MathF.Sin(bootTime * 29f);
        DrawVhsText(titleFont, brandTitle, centerX - btW * 0.5f, centerY - 30f, btSize, 2.0f,
            HC(255, 38, 56, 255f * flick), 2.4f);

        float barW = Math.Clamp(W * 0.54f, 440f, 760f);
        float barH = 44f;
        float barX = centerX - barW * 0.5f;
        float barY = centerY + 62f;

        DrawOscilloscopeProgressBar(barX, barY, barW, barH, bootVisualProgress, bootTime, visualFinished);

        LoadingTask activeTask = bootTaskIndex < bootTasks.Count
            ? bootTasks[bootTaskIndex]
            : bootTasks[^1];

        string statusLeft = visualFinished
            ? "[READY] ALL ASSETS VERIFIED IN MEMORY"
            : $"[{activeTask.Code}] {activeTask.LabelEn}";
        string statusSub = visualFinished
            ? "Đang chuyển vào màn hình chính..."
            : activeTask.LabelVi;

        int pctInt = (int)MathF.Round(bootVisualProgress * 100f);
        string pctText = $"{pctInt:000}%";

        DrawVhsText(headFont, statusLeft, barX, barY + barH + 14f, 16f, 1.3f,
            visualFinished ? HC(110, 240, 175, 245) : HC(238, 242, 250, 235), 1.2f);

        float pctW = Raylib.MeasureTextEx(headFont, pctText, 20f, 1.6f).X;
        DrawVhsText(headFont, pctText, barX + barW - pctW, barY + barH + 11f, 20f, 1.6f,
            HC(255, 238, 64, 255), 1.5f);

        DrawVhsText(bodyFont, statusSub, barX, barY + barH + 38f, 17f, 0.6f,
            HC(165, 178, 204, 195), 0.9f);

        DrawHomeVhsOverlay(bootTime);
        DrawVignette(95);

        float blackMask = MathF.Max(1f - SmoothStep01(bootFadeIn), SmoothStep01(bootFadeOut));
        if (blackMask > 0.001f)
        {
            Raylib.DrawRectangle(0, 0, W, H, HC(0, 0, 0, 255f * blackMask));
        }

        Raylib.EndDrawing();
    }

    static void DrawVhsCassetteEmblem(float cx, float cy, float progress, float reelAngle)
    {
        const float shellW = 148f;
        const float shellH = 54f;
        Rectangle shell = new(cx - shellW * 0.5f, cy - shellH * 0.5f, shellW, shellH);

        Raylib.DrawRectangleRec(shell, HC(10, 14, 28, 210));
        Raylib.DrawRectangleLinesEx(shell, 1.6f, HC(190, 208, 240, 190));

        Rectangle win = new(cx - 24f, cy - 11f, 48f, 22f);
        Raylib.DrawRectangleRec(win, HC(6, 8, 16, 235));
        Raylib.DrawRectangleLinesEx(win, 1.2f, HC(255, 52, 128, 175));

        float leftX = cx - 44f;
        float rightX = cx + 44f;
        float leftTapeR = 17f - 6.5f * progress;
        float rightTapeR = 10.5f + 6.5f * progress;

        DrawTapeReel(leftX, cy, leftTapeR, reelAngle);
        DrawTapeReel(rightX, cy, rightTapeR, reelAngle * 1.15f);
    }

    static void DrawTapeReel(float x, float y, float tapeRadius, float angle)
    {
        Raylib.DrawCircleV(new Vector2(x, y), tapeRadius, HC(36, 26, 34, 220));
        Raylib.DrawCircleLines((int)x, (int)y, tapeRadius, HC(170, 185, 215, 160));
        Raylib.DrawCircleV(new Vector2(x, y), 7.5f, HC(12, 16, 28, 255));
        Raylib.DrawCircleLines((int)x, (int)y, 7.5f, HC(255, 238, 64, 210));

        for (int s = 0; s < 3; s++)
        {
            float a = angle + s * (MathF.PI * 2f / 3f);
            Vector2 p0 = new(x + MathF.Cos(a) * 3f, y + MathF.Sin(a) * 3f);
            Vector2 p1 = new(x + MathF.Cos(a) * 7.2f, y + MathF.Sin(a) * 7.2f);
            Raylib.DrawLineEx(p0, p1, 1.6f, HC(255, 255, 255, 220));
        }
    }

    static void DrawOscilloscopeProgressBar(float x, float y, float w, float h, float progress, float time, bool completed)
    {
        Rectangle box = new(x, y, w, h);
        Raylib.DrawRectangleRec(box, HC(8, 12, 24, 215));
        Raylib.DrawRectangleLinesEx(box, 1.5f, completed ? HC(110, 240, 175, 210) : HC(180, 198, 230, 155));

        for (int t = 1; t < 10; t++)
        {
            float tx = x + (w * t) / 10f;
            Raylib.DrawLineEx(new Vector2(tx, y + 3f), new Vector2(tx, y + 8f), 1f, HC(160, 180, 215, 80));
            Raylib.DrawLineEx(new Vector2(tx, y + h - 8f), new Vector2(tx, y + h - 3f), 1f, HC(160, 180, 215, 80));
        }

        float midY = y + h * 0.5f;
        float fillX = x + w * Math.Clamp(progress, 0f, 1f);

        if (fillX < x + w - 2f)
        {
            Raylib.DrawLineEx(new Vector2(fillX, midY), new Vector2(x + w - 4f, midY), 1.2f, HC(120, 138, 170, 75));
        }

        const int segments = 120;
        float span = MathF.Max(0f, fillX - (x + 4f));
        if (span > 2f)
        {
            Vector2 prev = new(x + 4f, midY);
            float calmFactor = completed ? MathF.Max(0.08f, 1f - bootCompleteHold * 1.4f) : 1f;

            for (int i = 1; i <= segments; i++)
            {
                float u = i / (float)segments;
                float px = x + 4f + span * u;

                float headBoost = 0.25f + 0.75f * MathF.Pow(u, 1.5f);
                float wave1 = MathF.Sin(u * 28f - time * 18f);
                float wave2 = MathF.Sin(u * 63f + time * 31f) * 0.45f;
                float spike = (u > 0.88f && !completed)
                    ? ((bootRng.Next(0, 100) < 22) ? ((bootRng.Next(0, 2) == 0 ? 1f : -1f) * 0.55f) : 0f)
                    : 0f;

                float amp = (h * 0.36f) * headBoost * calmFactor;
                float py = Math.Clamp(midY + (wave1 + wave2 + spike) * amp, y + 4f, y + h - 4f);
                Vector2 curr = new(px, py);

                Raylib.DrawLineEx(prev + new Vector2(0f, -1.2f), curr + new Vector2(0f, -1.2f), 1.4f, HC(60, 195, 255, 85));
                Color waveCol = completed ? HC(110, 245, 180, 245) : HC(255, 48, 86, 245);
                Raylib.DrawLineEx(prev, curr, 2.2f, waveCol);

                prev = curr;
            }

            Raylib.DrawLineEx(new Vector2(fillX, y + 4f), new Vector2(fillX, y + h - 4f), 2f, HC(255, 238, 64, 235));
            Raylib.DrawCircleV(prev, 3.6f, HC(255, 255, 255, 255));
        }
    }
}