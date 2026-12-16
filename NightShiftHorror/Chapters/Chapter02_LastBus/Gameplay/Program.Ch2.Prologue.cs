using System.Numerics;
using Raylib_cs;

partial class Program
{
    static bool ch2PrologueActive = false;

    // Quãng đường đại lộ ven sông dài 1620m: chạy chill ~1.3km đầu rồi mới xì bánh ở 1350m
    const float Ch2PrologueStartZ = 40.0f;
    const float Ch2FlatTireStartZ = 1350.0f;
    const float Ch2TargetBusStopZ = 1620.0f;

    // 0: Chạy xe chill nghe nhạc | 1: Cán đinh xì bánh, xe khựng dần | 2: Nhìn xuống bánh xe + thoại "vạ miệng"
    // 3: Mưa đổ -> nhìn lên trời -> nhìn sang lề đường + thoại gửi xe | 4: Fade đen chuyển sang cảnh xe buýt
    static int ch2ProloguePhase = 0;
    static float ch2PrologueTimer = 0f;
    static float ch2RainIntensity = 0f;
    static bool ch2FlatTireSoundPlayed = false;
    static bool ch2ThunderPlayed = false;
    static bool ch2FlatDialogueShown = false;
    static bool ch2RainDialogueShown = false;
    static float ch2FovOffset = 0f;

    // === BIẾN VẬT LÝ LÁI MÔ TÔ NÂNG CAO (DÙNG CHUNG CHO CÁC CHƯƠNG SAU) ===
    static float bikeSuspensionPitch = 0f;   // Nhún phuộc trước/sau khi ga & phanh
    static float bikeCornerLookYaw = 0f;     // Tự liếc mắt vào đỉnh cua khi ôm cua
    static float bikeMouseIdleTimer = 0f;    // Bộ đếm tự trả camera về giữa khi buông chuột
    static int bikeVirtualGear = 1;          // Hộp số ảo 3 cấp (Số 1, 2, 3)
    static float bikeShiftKick = 0f;         // Độ giật nhẹ khi sang số

    static Sound ch2RainLoopSound;
    static bool ch2RainAudioLoaded = false;

    struct Ch2RainDrop
    {
        public float X;
        public float Y;
        public float Speed;
        public float Length;
    }
    static Ch2RainDrop[] ch2RainDrops = [];

    static void EnsureCh2RainSystem()
    {
        if (ch2RainDrops.Length == 0)
        {
            Random rng = new(20262);
            ch2RainDrops = new Ch2RainDrop[260];
            for (int i = 0; i < ch2RainDrops.Length; i++)
            {
                ch2RainDrops[i] = new Ch2RainDrop
                {
                    X = rng.Next(0, Math.Max(1280, ScreenWidth)),
                    Y = rng.Next(0, Math.Max(720, ScreenHeight)),
                    Speed = 950f + rng.Next(0, 550),
                    Length = 16f + rng.Next(0, 18)
                };
            }
        }

        if (ch2RainAudioLoaded) return;

        try
        {
            const int sampleRate = 22050;
            const float duration = 2.0f;
            int sampleCount = (int)(sampleRate * duration);
            short[] pcm = new short[sampleCount];
            Random rng = new(99123);
            float lp = 0f;

            for (int i = 0; i < sampleCount; i++)
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.82f + white * 0.18f;
                float patter = (rng.NextDouble() > 0.996) ? (float)(rng.NextDouble() * 0.45 - 0.22) : 0f;
                pcm[i] = (short)(Math.Clamp((lp * 0.55f + patter) * 0.65f, -1f, 1f) * 32000f);
            }

            string tempWav = Path.Combine(Path.GetTempPath(), "nightshift_ch2_rain.wav");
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

            ch2RainLoopSound = Raylib.LoadSound(tempWav);
            Raylib.SetSoundVolume(ch2RainLoopSound, 0.55f);
        }
        catch { }

        ch2RainAudioLoaded = true;
    }

    static void StartCh2PrologueScene()
    {
        EnsureMirrorTextures();
        InitBikePlaylist();
        EnsureCh2RainSystem();

        ch2PrologueActive = true;
        // X = -5.6f: Chạy đúng làn xe máy sát lề bên PHẢI của đường Việt Nam
        bikePos = new Vector3(-5.6f, 0f, Ch2PrologueStartZ);
        bikeYaw = 0f;
        bikeSpeed = 0f;
        bikeLean = 0f;
        bikeSteerAngle = 0f;
        bikeThrottleAnim = 0f;
        bikeBrakeAnim = 0f;
        bikeHeadlightOn = true;
        bikeFadingToNext = false;

        // Reset vật lý lái mô tô nâng cao
        bikeSuspensionPitch = 0f;
        bikeCornerLookYaw = 0f;
        bikeMouseIdleTimer = 0f;
        bikeVirtualGear = 1;
        bikeShiftKick = 0f;

        ch2ProloguePhase = 0;
        ch2PrologueTimer = 0f;
        ch2RainIntensity = 0f;
        ch2FlatTireSoundPlayed = false;
        ch2ThunderPlayed = false;
        ch2FlatDialogueShown = false;
        ch2RainDialogueShown = false;
        ch2FovOffset = 0f;

        camYaw = 0f;
        camPitch = -0.04f;
        fadeAlpha = 1.0f;

        StartDialogue(
            HT("Tu", "Tú"),
            HT("The riverside boulevard breeze feels great... Let's ride straight home and get some sleep. ([W] Throttle, [Shift] Boost, [S] Brake, [A/D] Steer, [1/2/3] Music)",
               "Gió đại lộ ven sông mát thật... Chạy thẳng một mạch về nhà ngủ cho đã. ([W] Ga, [Shift] Bứt tốc, [S] Phanh, [A/D] Lái, [1/2/3] Đổi nhạc)"),
            2
        );
    }

    static void StopCh2PrologueAudio()
    {
        if (Raylib.IsSoundPlaying(motorbikeEngineSound)) Raylib.StopSound(motorbikeEngineSound);
        if (ch2RainAudioLoaded && ch2RainLoopSound.FrameCount > 0 && Raylib.IsSoundPlaying(ch2RainLoopSound))
        {
            Raylib.StopSound(ch2RainLoopSound);
        }
        StopAndUnloadBikeMusic();
    }

    static void UpdateAndDrawCh2PrologueScene(float dt)
    {
        EnsureMirrorTextures();
        EnsureCh2RainSystem();
        UpdateBikeMusic(dt);

        ch2PrologueTimer += dt;

        // Âm thanh động cơ xe máy
        if (ch2ProloguePhase <= 1)
        {
            if (!Raylib.IsSoundPlaying(motorbikeEngineSound))
            {
                Raylib.PlaySound(motorbikeEngineSound);
            }
            float speedRatioEngine = Math.Clamp(bikeSpeed / BikeMaxSpeed, 0f, 1f);
            Raylib.SetSoundVolume(motorbikeEngineSound, 0.28f + speedRatioEngine * 0.25f);
        }
        else if (Raylib.IsSoundPlaying(motorbikeEngineSound))
        {
            Raylib.StopSound(motorbikeEngineSound);
        }

        // Âm thanh mưa nền
        if (ch2RainIntensity > 0.05f && ch2RainAudioLoaded && ch2RainLoopSound.FrameCount > 0)
        {
            if (!Raylib.IsSoundPlaying(ch2RainLoopSound))
            {
                Raylib.PlaySound(ch2RainLoopSound);
            }
            Raylib.SetSoundVolume(ch2RainLoopSound, Math.Clamp(ch2RainIntensity * 0.65f, 0f, 0.75f));
        }

        // Điều khiển playlist nhạc [1] [2] [3]
        if (bikePlaylist.Count > 0)
        {
            if (Raylib.IsKeyPressed(KeyboardKey.One))
            {
                bikeMusicEnabled = true;
                LoadAndPlayBikeTrack(bikeTrackIndex - 1);
            }
            else if (Raylib.IsKeyPressed(KeyboardKey.Two))
            {
                bikeMusicEnabled = !bikeMusicEnabled;
                if (bikeMusicLoaded)
                {
                    if (bikeMusicEnabled) Raylib.ResumeMusicStream(bikeCurrentMusic);
                    else Raylib.PauseMusicStream(bikeCurrentMusic);
                }
            }
            else if (Raylib.IsKeyPressed(KeyboardKey.Three))
            {
                bikeMusicEnabled = true;
                LoadAndPlayBikeTrack(bikeTrackIndex + 1);
            }
        }

        if (fadeAlpha > 0f && ch2ProloguePhase < 4)
        {
            fadeAlpha = Math.Max(0f, fadeAlpha - dt * 0.8f);
        }

        float throttleTarget = 0f;
        float brakeTarget = 0f;
        bool shiftHeld = false;
        bool boost = false;

        // Cờ & mục tiêu chuyển động góc nhìn + FOV mượt cho các nhịp kịch bản
        bool scriptedCameraActive = false;
        float targetCamYaw = camYaw;
        float targetCamPitch = camPitch;
        float targetFovOffset = 0f;
        float camSmoothRate = 4.2f;

        if (ch2ProloguePhase == 4)
        {
            scriptedCameraActive = true;
            targetCamYaw = -0.68f;
            targetCamPitch = 0.02f;
            targetFovOffset = 0f;

            fadeAlpha = Math.Min(1.0f, fadeAlpha + dt * 0.75f);
            if (fadeAlpha >= 1.0f)
            {
                StopCh2PrologueAudio();
                ch2PrologueActive = false;
                fadeAlpha = 0f;
                camera.FovY = NormalFov;
                camera.Up = Vector3.UnitY;
                Raylib.GetMouseDelta();

                StartChapter2IntroSequence();
                return;
            }
        }
        else if (isTalking)
        {
            Raylib.GetMouseDelta();
            UpdateTypewriter(dt, GetSpeakerPitch(currentSpeaker));
            bool textFinished = (int)visibleChars >= fullText.Length;

            // Giữ góc nhìn ổn định và mượt khi đang hiện hộp thoại
            if (ch2ProloguePhase == 2)
            {
                scriptedCameraActive = true;
                targetCamYaw = 0f;
                targetCamPitch = -0.04f;
                targetFovOffset = 0f;
                camSmoothRate = 4.5f;
            }
            else if (ch2ProloguePhase == 3)
            {
                scriptedCameraActive = true;
                targetCamYaw = -0.68f;
                targetCamPitch = 0.02f;
                targetFovOffset = 0f;
                camSmoothRate = 4.0f;
            }

            if (!textFinished && (Raylib.IsKeyPressed(KeyboardKey.Space) || Raylib.IsKeyPressed(KeyboardKey.F)))
            {
                visibleChars = fullText.Length;
            }
            else if (textFinished && Raylib.IsKeyPressed(KeyboardKey.Enter))
            {
                isTalking = false;
                StopDialogueVoice();
                dialogueStage = 0;
                Raylib.GetMouseDelta();

                if (ch2ProloguePhase == 2)
                {
                    ch2ProloguePhase = 3;
                    ch2PrologueTimer = 0f;
                }
                else if (ch2ProloguePhase == 3)
                {
                    ch2ProloguePhase = 4;
                    ch2PrologueTimer = 0f;
                }
            }
        }
        else if (ch2ProloguePhase <= 1)
        {
            if (ch2ProloguePhase == 0 && bikePos.Z >= Ch2FlatTireStartZ)
            {
                ch2ProloguePhase = 1;
                ch2PrologueTimer = 0f;
                if (!ch2FlatTireSoundPlayed)
                {
                    ch2FlatTireSoundPlayed = true;
                    Raylib.SetSoundPitch(voiceStaticSound, 0.55f);
                    Raylib.SetSoundVolume(voiceStaticSound, 0.65f);
                    Raylib.PlaySound(voiceStaticSound);
                }
            }

            float flatFactor = 1f;
            if (ch2ProloguePhase == 1)
            {
                float p = Math.Clamp((bikePos.Z - Ch2FlatTireStartZ) / (Ch2TargetBusStopZ - 10f - Ch2FlatTireStartZ), 0f, 1f);
                flatFactor = Math.Max(0.16f, 1f - p * 0.84f);
            }

            bool throttle = Raylib.IsKeyDown(KeyboardKey.W) || Raylib.IsKeyDown(KeyboardKey.Up);
            bool brake = Raylib.IsKeyDown(KeyboardKey.S) || Raylib.IsKeyDown(KeyboardKey.Down);
            shiftHeld = Raylib.IsKeyDown(KeyboardKey.LeftShift) || Raylib.IsKeyDown(KeyboardKey.RightShift);
            boost = throttle && shiftHeld && ch2ProloguePhase == 0;

            throttleTarget = throttle ? (boost ? 1.0f : 0.65f) : 0f;
            brakeTarget = brake ? 1f : 0f;

            // 1. Tính tốc độ & Hộp số ảo 3 cấp tạo nhịp tăng tốc phấn khích
            float cruiseCap = BikeMaxSpeed * 0.68f;
            float targetTopSpeed = (boost ? BikeMaxSpeed : cruiseCap) * flatFactor;

            if (throttle)
            {
                float accel = (boost ? 21.5f : 13.5f) * flatFactor;
                if (bikeSpeed < targetTopSpeed)
                    bikeSpeed = Math.Min(targetTopSpeed, bikeSpeed + accel * dt);
                else
                    bikeSpeed = Math.Max(targetTopSpeed, bikeSpeed - 8.5f * dt);
            }
            else if (brake)
            {
                bikeSpeed = Math.Max(0f, bikeSpeed - 25.0f * dt);
            }
            else
            {
                bikeSpeed = Math.Max(0f, bikeSpeed - (ch2ProloguePhase == 1 ? 9.5f : 4.2f) * dt);
            }

            if (bikeSpeed > BikeMaxSpeed * flatFactor)
            {
                bikeSpeed = Math.Max(BikeMaxSpeed * flatFactor, bikeSpeed - 18.0f * dt);
            }

            // Sang số ảo 1 -> 2 -> 3 theo dải tốc độ
            int newGear = bikeSpeed < 8.5f ? 1 : (bikeSpeed < 16.5f ? 2 : 3);
            if (newGear != bikeVirtualGear)
            {
                if (newGear > bikeVirtualGear && throttle) bikeShiftKick = 1.0f;
                bikeVirtualGear = newGear;
            }
            bikeShiftKick = Math.Max(0f, bikeShiftKick - dt * 3.8f);

            // Điều chỉnh tiếng động cơ theo vòng tua từng cấp số
            if (Raylib.IsSoundPlaying(motorbikeEngineSound))
            {
                float gearMin = bikeVirtualGear == 1 ? 0f : (bikeVirtualGear == 2 ? 8.0f : 16.0f);
                float gearMax = bikeVirtualGear == 1 ? 9.0f : (bikeVirtualGear == 2 ? 17.0f : BikeMaxSpeed);
                float gearRpm = Math.Clamp((bikeSpeed - gearMin) / Math.Max(1f, gearMax - gearMin), 0f, 1f);
                float basePitch = 0.72f + (bikeVirtualGear - 1) * 0.14f;
                Raylib.SetSoundPitch(motorbikeEngineSound, basePitch + gearRpm * 0.95f);
            }

            // 2. Nhún phuộc (Suspension Pitch): ngóc đầu khi thốc ga, chúi mũi khi bóp phanh
            float targetSuspPitch = 0f;
            if (brake && bikeSpeed > 0.5f)
                targetSuspPitch = -0.055f * Math.Clamp(bikeSpeed / 12f, 0.3f, 1f);
            else if (throttle)
                targetSuspPitch = (boost ? 0.042f : 0.020f) * (1f - bikeSpeed / (BikeMaxSpeed * 1.1f)) + bikeShiftKick * 0.018f;
            bikeSuspensionPitch += (targetSuspPitch - bikeSuspensionPitch) * (1f - MathF.Exp(-11f * dt));

            // 3. Đánh lái, nghiêng thân xe sâu & tự liếc mắt vào đỉnh cua
            float steerInput = 0f;
            if (Raylib.IsKeyDown(KeyboardKey.A) || Raylib.IsKeyDown(KeyboardKey.Left)) steerInput += 1f;
            if (Raylib.IsKeyDown(KeyboardKey.D) || Raylib.IsKeyDown(KeyboardKey.Right)) steerInput -= 1f;

            float wobble = (ch2ProloguePhase == 1 && bikeSpeed > 1.0f)
                ? MathF.Sin((float)Raylib.GetTime() * 14f) * 0.22f
                : 0f;

            bikeSteerAngle += ((steerInput + wobble) - bikeSteerAngle) * (1f - MathF.Exp(-9.5f * dt));

            if (bikeSpeed > 0.25f)
            {
                float turnRate = 1.42f * Math.Clamp(bikeSpeed / 8.0f, 0.35f, 1.0f);
                bikeYaw += bikeSteerAngle * turnRate * dt;
                bikeYaw = Math.Clamp(bikeYaw, -0.68f, 0.68f);
            }

            // Nghiêng thân xe sâu tới ~0.34 rad (~20 độ) khi chạy nhanh ôm cua
            float speedLeanFactor = Math.Clamp(bikeSpeed / 13.0f, 0.15f, 1.0f);
            float targetLean = -bikeSteerAngle * speedLeanFactor * 0.34f;
            bikeLean += (targetLean - bikeLean) * (1f - MathF.Exp(-8.5f * dt));

            // Mắt người lái tự liếc nhẹ (~11 độ) theo hướng cua
            float targetCornerLook = bikeSteerAngle * speedLeanFactor * 0.19f;
            bikeCornerLookYaw += (targetCornerLook - bikeCornerLookYaw) * (1f - MathF.Exp(-6.5f * dt));

            if (Raylib.IsKeyPressed(KeyboardKey.L))
            {
                bikeHeadlightOn = !bikeHeadlightOn;
                Raylib.SetSoundPitch(voiceStaticSound, 1.4f);
                Raylib.PlaySound(voiceStaticSound);
            }
            if (Raylib.IsKeyPressed(KeyboardKey.Space))
            {
                Raylib.PlaySound(motorbikeHornSound);
            }

            Vector3 forward = new(MathF.Sin(bikeYaw), 0f, MathF.Cos(bikeYaw));
            bikePos += forward * bikeSpeed * dt;
            // Giữ xe trong phần đường bên PHẢI (làn xe máy sát lề phải -6.65f đến -2.2f)
            bikePos.X = Math.Clamp(bikePos.X, -6.65f, -2.2f);
            bikePos.Z = Math.Max(10.0f, bikePos.Z);

            // Tới vịnh trạm xe buýt (1610m) -> Tấp sát vào lề phải và dừng xe
            if (ch2ProloguePhase == 1 && bikePos.Z >= Ch2TargetBusStopZ - 10f)
            {
                ch2ProloguePhase = 2;
                ch2PrologueTimer = 0f;
                ch2FlatDialogueShown = false;
                bikeSpeed = 0f;
                bikePos.X = -6.55f;
                bikeYaw = -0.14f;
                bikeLean = 0.08f;
                bikeSuspensionPitch = 0f;
                bikeCornerLookYaw = 0f;
            }
        }
        else if (ch2ProloguePhase == 2)
        {
            // Nhịp 1 (0.0s -> 1.55s): Cúi góc nhìn & thu FOV mượt xuống kiểm tra bánh xe
            // Nhịp 2 (1.55s -> 2.25s): Ngẩng lại bình thường rồi mới thốt câu thoại "vạ miệng"
            scriptedCameraActive = true;
            if (ch2PrologueTimer < 1.55f)
            {
                targetCamYaw = -0.12f;
                targetCamPitch = -0.58f;
                targetFovOffset = -7.5f;
                camSmoothRate = 4.6f;
            }
            else
            {
                targetCamYaw = 0f;
                targetCamPitch = -0.04f;
                targetFovOffset = 0f;
                camSmoothRate = 4.2f;
            }

            if (ch2PrologueTimer >= 2.25f && !ch2FlatDialogueShown)
            {
                ch2FlatDialogueShown = true;
                StartDialogue(
                    HT("Tu", "Tú"),
                    HT("What the hell? I literally just pumped both tires! Great, could tonight possibly get any worse?",
                       "Cái gì chứ? Mới bơm cả hai bánh xe mà! Tuyệt, còn cái gì tồi tệ hơn chuyện này nữa không?"),
                    2
                );
            }
        }
        else if (ch2ProloguePhase == 3)
        {
            scriptedCameraActive = true;

            // Mưa đổ ập xuống sau 0.45s kể từ khi dứt câu thoại vạ miệng
            if (ch2PrologueTimer > 0.45f)
            {
                ch2RainIntensity = Math.Min(1.0f, ch2RainIntensity + dt * 1.35f);
                if (!ch2ThunderPlayed)
                {
                    ch2ThunderPlayed = true;
                    Raylib.SetSoundPitch(voiceStaticSound, 0.35f);
                    Raylib.SetSoundVolume(voiceStaticSound, 0.75f);
                    Raylib.PlaySound(voiceStaticSound);
                }
            }

            // Nhịp 1 (0.4s -> 2.15s): Tú ngước mượt lên trời mưa + mở rộng nhẹ FOV
            // Nhịp 2 (2.15s -> 3.25s): Tú xoay mượt sang nhìn lề đường bên phải (trạm buýt & chốt giữ xe)
            if (ch2PrologueTimer < 0.4f)
            {
                targetCamYaw = 0f;
                targetCamPitch = -0.04f;
                targetFovOffset = 0f;
                camSmoothRate = 4.0f;
            }
            else if (ch2PrologueTimer < 2.15f)
            {
                targetCamYaw = -0.15f;
                targetCamPitch = 0.46f;
                targetFovOffset = 6.5f;
                camSmoothRate = 3.4f;
            }
            else
            {
                targetCamYaw = -0.68f;
                targetCamPitch = 0.02f;
                targetFovOffset = 0f;
                camSmoothRate = 3.2f;
            }

            if (ch2PrologueTimer >= 3.25f && !ch2RainDialogueShown)
            {
                ch2RainDialogueShown = true;
                StartDialogue(
                    HT("Tu", "Tú"),
                    HT("I knew it... Good thing there's a bus stop with a 24/7 bike lot right here. I'll park the bike and text Mom that I'm taking the last bus home.",
                       "Biết ngay mà... May mà ngay đây có trạm xe buýt với chốt giữ xe 24/24. Gửi tạm xe rồi nhắn mẹ bắt chuyến buýt cuối về vậy."),
                    2
                );
            }
        }

        // Trả mượt nhún phuộc & liếc cua về 0 khi xe dừng hoặc đang chạy kịch bản
        if (ch2ProloguePhase > 1)
        {
            bikeSuspensionPitch += (0f - bikeSuspensionPitch) * (1f - MathF.Exp(-8f * dt));
            bikeCornerLookYaw += (0f - bikeCornerLookYaw) * (1f - MathF.Exp(-8f * dt));
        }

        if (ch2RainIntensity > 0.01f)
        {
            for (int i = 0; i < ch2RainDrops.Length; i++)
            {
                ch2RainDrops[i].Y += ch2RainDrops[i].Speed * dt;
                ch2RainDrops[i].X -= 140f * dt;
                if (ch2RainDrops[i].Y > ScreenHeight)
                {
                    ch2RainDrops[i].Y = -20f;
                    ch2RainDrops[i].X = (ch2RainDrops[i].X + ScreenWidth + 140f) % ScreenWidth;
                }
            }
        }

        bikeThrottleAnim += (throttleTarget - bikeThrottleAnim) * (1f - MathF.Exp(-10f * dt));
        bikeBrakeAnim += (brakeTarget - bikeBrakeAnim) * (1f - MathF.Exp(-14f * dt));

        GetMirrorWorldPositions(bikePos, bikeYaw, bikeSteerAngle, out Vector3 leftMirrorPos, out Vector3 rightMirrorPos);

        Color nightBoulevardFog = new(10, 14, 24, 255);
        RenderCh2PrologueMirror(leftMirrorTarget, leftMirrorPos, bikeYaw + MathF.PI - 0.22f, bikeLean, nightBoulevardFog);
        RenderCh2PrologueMirror(rightMirrorTarget, rightMirrorPos, bikeYaw + MathF.PI + 0.22f, bikeLean, nightBoulevardFog);

        Vector2 mouseDelta = Raylib.GetMouseDelta();
        if (scriptedCameraActive)
        {
            float blend = 1f - MathF.Exp(-camSmoothRate * dt);
            camYaw += (targetCamYaw - camYaw) * blend;
            camPitch += (targetCamPitch - camPitch) * blend;
            ch2FovOffset += (targetFovOffset - ch2FovOffset) * blend;
            bikeMouseIdleTimer = 0f;
        }
        else
        {
            if (MathF.Abs(mouseDelta.X) > 0.35f || MathF.Abs(mouseDelta.Y) > 0.35f)
            {
                camYaw = Math.Clamp(camYaw - mouseDelta.X * 0.0018f, -0.95f, 0.95f);
                camPitch = Math.Clamp(camPitch - mouseDelta.Y * 0.0018f, -0.58f, 0.48f);
                bikeMouseIdleTimer = 0f;
            }
            else if (bikeSpeed > 2.5f)
            {
                // Buông chuột khi xe đang chạy -> sau 1.1s tự động trả góc nhìn êm về chính diện
                bikeMouseIdleTimer += dt;
                if (bikeMouseIdleTimer > 1.1f)
                {
                    float recenter = 1f - MathF.Exp(-3.2f * dt);
                    camYaw += (0f - camYaw) * recenter;
                    camPitch += (-0.04f - camPitch) * recenter;
                }
            }
            ch2FovOffset += (0f - ch2FovOffset) * (1f - MathF.Exp(-5.5f * dt));
        }

        float speedRatio = Math.Clamp(bikeSpeed / BikeMaxSpeed, 0f, 1f);
        float flatBump = (ch2ProloguePhase == 1 && bikeSpeed > 0.5f)
            ? MathF.Abs(MathF.Sin((float)Raylib.GetTime() * 18f)) * 0.022f
            : 0f;
        float engineVib = (ch2ProloguePhase <= 1)
            ? MathF.Sin((float)Raylib.GetTime() * (28f + bikeSpeed * 2.5f)) * (0.0025f + speedRatio * 0.0075f) + flatBump
            : 0f;

        // Hạ trọng tâm & dịch ngang đầu người lái theo góc nghiêng thân xe (tạo cảm giác ôm cua thật)
        float leanDropY = MathF.Abs(bikeLean) * 0.24f;
        float leanShiftSide = MathF.Sin(bikeLean) * 0.28f;
        Vector3 rightVec = new(MathF.Cos(bikeYaw), 0f, -MathF.Sin(bikeYaw));

        Vector3 eyePos = new Vector3(bikePos.X, BikeEyeHeight - leanDropY + engineVib, bikePos.Z) + rightVec * leanShiftSide;
        float totalYaw = bikeYaw + camYaw + (scriptedCameraActive ? 0f : bikeCornerLookYaw);
        float totalPitch = Math.Clamp(camPitch + bikeSuspensionPitch, -0.75f, 0.65f);

        camera.Position = eyePos;
        camera.Target = eyePos + new Vector3(
            MathF.Sin(totalYaw) * MathF.Cos(totalPitch),
            MathF.Sin(totalPitch),
            MathF.Cos(totalYaw) * MathF.Cos(totalPitch)
        );
        camera.Up = new Vector3(MathF.Sin(bikeLean), MathF.Cos(bikeLean), 0f);

        float shiftFovAdjust = (boost ? 14.0f : 0f) + bikeShiftKick * 2.2f;
        float targetFov = Math.Clamp(NormalFov + speedRatio * 11.0f + shiftFovAdjust + ch2FovOffset, 42.0f, 108.0f);
        camera.FovY += (targetFov - camera.FovY) * (1f - MathF.Exp(-6.5f * dt));

        Raylib.BeginDrawing();

        RenderFoggyScene(() =>
        {
            DrawCh2BoulevardMap(bikePos, bikeYaw, bikeSteerAngle, bikeHeadlightOn, drawBikeHandlebar: true, eyePos: camera.Position);
        }, nightBoulevardFog, 1.85f + ch2RainIntensity * 0.85f);

        DrawMirrorOverlay(leftMirrorTarget, leftMirrorPos, isLeft: true);
        DrawMirrorOverlay(rightMirrorTarget, rightMirrorPos, isLeft: false);

        if (ch2RainIntensity > 0.01f)
        {
            int activeDrops = (int)(ch2RainDrops.Length * ch2RainIntensity);
            int rainAlpha = (int)(135 * ch2RainIntensity);
            Color rainCol = new(185, 205, 235, rainAlpha);
            for (int i = 0; i < activeDrops; i++)
            {
                var d = ch2RainDrops[i];
                Raylib.DrawLineEx(new Vector2(d.X, d.Y), new Vector2(d.X - 3.5f, d.Y + d.Length), 1.4f, rainCol);
            }
        }

        int boostVignette = (boost && ch2ProloguePhase == 0) ? (int)(speedRatio * 22f) : 0;
        DrawVignette((bikeHeadlightOn ? 15 : 65) + boostVignette);

        int kmh = (int)(bikeSpeed * 3.6f);
        float distToBusStop = Math.Max(0f, Ch2TargetBusStopZ - bikePos.Z);
        Raylib.DrawRectangle(18, 18, 435, 68, new Color(8, 10, 15, 190));
        Raylib.DrawRectangleLines(18, 18, 435, 68, new Color(75, 85, 105, 255));
        DrawViText(
            HT($"Speed: {kmh} km/h (Gear {bikeVirtualGear})  |  Light: {(bikeHeadlightOn ? "ON" : "OFF")}",
               $"Tốc độ: {kmh} km/h (Số {bikeVirtualGear})  |  Đèn: {(bikeHeadlightOn ? "BẬT" : "TẮT")}"),
            32, 26, 19, bikeHeadlightOn ? Color.Yellow : Color.Gray
        );

        string statusSub = ch2ProloguePhase == 0
            ? HT($"Riverside Blvd • Binh Trieu Stop: {distToBusStop:F0} m", $"Đại lộ ven sông • Cách trạm Bình Triệu: {distToBusStop:F0} m")
            : (ch2ProloguePhase == 1
                ? HT("WARNING: Rear tire losing pressure!", "CẢNH BÁO: Bánh sau đang xì hơi!")
                : HT("Route 09 Bus Stop Bay", "Vịnh trạm xe buýt tuyến 09"));
        DrawViText(statusSub, 32, 52, 18, ch2ProloguePhase == 1 ? Color.Orange : Color.RayWhite);

        DrawTopCenterMusicBar();

        if (isTalking)
        {
            DrawDialogueBox();
        }

        if (fadeAlpha > 0f)
        {
            Raylib.DrawRectangle(0, 0, ScreenWidth, ScreenHeight, new Color(0, 0, 0, (int)(fadeAlpha * 255)));
        }

        Raylib.EndDrawing();
    }

    static void RenderCh2PrologueMirror(RenderTexture2D target, Vector3 mirrorPos, float lookBackYaw, float lean, Color fogTint)
    {
        Camera3D mirrorCam = new()
        {
            Position = mirrorPos,
            Target = mirrorPos + new Vector3(MathF.Sin(lookBackYaw), -0.05f, MathF.Cos(lookBackYaw)),
            Up = new Vector3(MathF.Sin(-lean * 0.5f), MathF.Cos(-lean * 0.5f), 0f),
            FovY = 64.0f,
            Projection = CameraProjection.Perspective
        };

        Raylib.BeginTextureMode(target);
        Raylib.ClearBackground(fogTint);
        Raylib.BeginMode3D(mirrorCam);
        DrawCh2BoulevardMap(bikePos, bikeYaw, bikeSteerAngle, bikeHeadlightOn, drawBikeHandlebar: false, eyePos: mirrorPos);
        Raylib.EndMode3D();
        Raylib.EndTextureMode();
    }

    // =====================================================================
    //  MAP RIÊNG CHO CHAPTER 2: ĐẠI LỘ VEN SÔNG & KHU ĐÔ THỊ ĐÊM
    //  (-X = bên PHẢI chiều xe chạy | +X = bên TRÁI qua dải phân cách & bờ sông)
    // =====================================================================
    static void DrawCh2BoulevardMap(Vector3 riderPos, float yaw, float steer, bool headlightOn, bool drawBikeHandlebar, Vector3? eyePos = null)
    {
        bool rearView = !drawBikeHandlebar;
        Vector3 eye = eyePos ?? new Vector3(riderPos.X, BikeEyeHeight, riderPos.Z);
        float time = (float)Raylib.GetTime();

        DrawNightSky(eye);

        float roadLength = Ch2TargetBusStopZ + 120f;
        float minVisibleZ = rearView ? Math.Max(0f, riderPos.Z - 140f) : Math.Max(0f, riderPos.Z - 35f);
        float maxVisibleZ = Math.Min(roadLength, rearView ? riderPos.Z + 25f : riderPos.Z + 185f);
        float visLen = Math.Max(1f, maxVisibleZ - minVisibleZ);
        float visMid = (minVisibleZ + maxVisibleZ) * 0.5f;

        // 1. Mặt nhựa đại lộ 4 làn (X từ -7.4f đến +7.4f)
        Raylib.DrawCube(new Vector3(0f, -0.05f, roadLength * 0.5f), 14.8f, 0.1f, roadLength, new Color(24, 27, 33, 255));

        // Vỉa hè bên PHẢI (X từ -7.4f đến -12.6f)
        Raylib.DrawCube(new Vector3(-10.0f, 0.06f, roadLength * 0.5f), 5.2f, 0.22f, roadLength, new Color(64, 66, 72, 255));
        // Lối đi bộ ven sông bên TRÁI (X từ +7.4f đến +10.8f)
        Raylib.DrawCube(new Vector3(9.1f, 0.06f, roadLength * 0.5f), 3.4f, 0.22f, roadLength, new Color(58, 62, 68, 255));

        // 2. Dòng sông đêm bên TRÁI (+X > 10.8f) & ánh đèn phản chiếu trên mặt nước
        Raylib.DrawCube(new Vector3(36.0f, -0.35f, visMid), 50.0f, 0.08f, visLen, new Color(10, 18, 30, 255));
        float waterStartZ = MathF.Floor(minVisibleZ / 18f) * 18f;
        for (float wz = waterStartZ; wz < maxVisibleZ; wz += 18f)
        {
            if (wz < minVisibleZ) continue;
            int wi = (int)(wz / 18f);
            float shimmer = 0.7f + 0.3f * MathF.Sin(time * 2.4f + wi * 1.7f);
            float rx = 14f + (StreetHash(wi, 3) % 24);
            Color refCol = (wi % 3 == 0)
                ? new Color(235, 185, 95, (int)(38 * shimmer))
                : new Color(110, 175, 235, (int)(32 * shimmer));
            Raylib.DrawCube(new Vector3(rx, -0.30f, wz), 5.5f + (wi % 4) * 1.5f, 0.01f, 0.45f, refCol);
        }

        // Lan can bờ kè ven sông bên trái (X = 10.65f)
        Raylib.DrawCube(new Vector3(10.65f, 0.52f, visMid), 0.12f, 0.08f, visLen, new Color(130, 138, 148, 255));
        Raylib.DrawCube(new Vector3(10.65f, 0.28f, visMid), 0.08f, 0.05f, visLen, new Color(95, 102, 112, 255));
        float railPostStart = MathF.Floor(minVisibleZ / 4f) * 4f;
        for (float rz = railPostStart; rz < maxVisibleZ; rz += 4f)
        {
            if (rz < minVisibleZ) continue;
            Raylib.DrawCube(new Vector3(10.65f, 0.32f, rz), 0.14f, 0.55f, 0.14f, new Color(110, 116, 125, 255));
        }

        // 3. Dải phân cách giữa đại lộ (X = 0, rộng 1.2m) + Vạch phân làn 2 bên
        Raylib.DrawCube(new Vector3(0f, 0.08f, visMid), 1.2f, 0.24f, visLen, new Color(75, 78, 84, 255));
        Raylib.DrawCube(new Vector3(0f, 0.21f, visMid), 0.85f, 0.04f, visLen, new Color(24, 58, 36, 255));

        Color solidYellow = new(220, 185, 65, 215);
        Color whiteLine = new(215, 220, 225, 200);
        Raylib.DrawCube(new Vector3(-0.75f, 0.006f, visMid), 0.12f, 0.01f, visLen, solidYellow);
        Raylib.DrawCube(new Vector3(0.75f, 0.006f, visMid), 0.12f, 0.01f, visLen, solidYellow);
        Raylib.DrawCube(new Vector3(-7.05f, 0.006f, visMid), 0.12f, 0.01f, visLen, whiteLine);
        Raylib.DrawCube(new Vector3(7.05f, 0.006f, visMid), 0.12f, 0.01f, visLen, whiteLine);

        float dashStartZ = MathF.Floor(minVisibleZ / 6f) * 6f;
        for (float z = dashStartZ; z < maxVisibleZ; z += 6f)
        {
            if (z < minVisibleZ) continue;
            Raylib.DrawCube(new Vector3(-3.9f, 0.006f, z + 1.8f), 0.14f, 0.01f, 2.8f, whiteLine);
            Raylib.DrawCube(new Vector3(3.9f, 0.006f, z + 1.8f), 0.14f, 0.01f, 2.8f, whiteLine);

            bool alt = ((int)(z / 6f) % 2) == 0;
            Color curbCol = alt ? new Color(220, 220, 220, 255) : new Color(45, 48, 54, 255);
            Raylib.DrawCube(new Vector3(-7.38f, 0.08f, z + 3f), 0.22f, 0.24f, 5.95f, curbCol);
            Raylib.DrawCube(new Vector3(7.38f, 0.08f, z + 3f), 0.22f, 0.24f, 5.95f, curbCol);
        }

        // 4. Cột đèn cao áp cần đôi trên dải phân cách giữa (cách nhau 32m)
        float poleStart = Math.Max(16f, MathF.Floor(minVisibleZ / 32f) * 32f);
        for (float pz = poleStart; pz < maxVisibleZ && pz < roadLength - 15f; pz += 32f)
        {
            Raylib.DrawCylinder(new Vector3(0f, 0.2f, pz), 0.13f, 0.17f, 7.6f, 8, new Color(120, 126, 134, 255));
            Raylib.DrawCylinderEx(new Vector3(0f, 7.2f, pz), new Vector3(-2.1f, 7.6f, pz), 0.05f, 0.04f, 6, new Color(95, 100, 108, 255));
            Raylib.DrawCylinderEx(new Vector3(0f, 7.2f, pz), new Vector3(2.1f, 7.6f, pz), 0.05f, 0.04f, 6, new Color(95, 100, 108, 255));

            Color ledLamp = new(215, 235, 255, 255);
            Color ledHalo = new(190, 220, 255, 24);
            Raylib.DrawCube(new Vector3(-2.15f, 7.58f, pz), 0.42f, 0.08f, 0.22f, ledLamp);
            Raylib.DrawCube(new Vector3(2.15f, 7.58f, pz), 0.42f, 0.08f, 0.22f, ledLamp);
            Raylib.DrawSphere(new Vector3(-2.15f, 7.5f, pz), 0.55f, ledHalo);
            Raylib.DrawSphere(new Vector3(2.15f, 7.5f, pz), 0.55f, ledHalo);
            Raylib.DrawCylinder(new Vector3(-3.6f, 0.005f, pz), 3.2f, 3.2f, 0.005f, 16, new Color(195, 220, 255, 20));
            Raylib.DrawCylinder(new Vector3(3.6f, 0.005f, pz), 3.2f, 3.2f, 0.005f, 16, new Color(195, 220, 255, 20));
        }

        // 5. Cầu vượt bộ hành bắc ngang đại lộ (mỗi 450m)
        for (float bz = 320f; bz < roadLength - 60f; bz += 450f)
        {
            if (bz < minVisibleZ - 12f || bz > maxVisibleZ + 12f) continue;

            Color steelCol = new(48, 68, 92, 255);
            Color trimLight = new(95, 185, 235, 220);
            Raylib.DrawCube(new Vector3(-8.2f, 2.7f, bz), 0.55f, 5.4f, 0.55f, steelCol);
            Raylib.DrawCube(new Vector3(8.2f, 2.7f, bz), 0.55f, 5.4f, 0.55f, steelCol);
            Raylib.DrawCube(new Vector3(0f, 2.7f, bz), 0.45f, 5.4f, 0.45f, steelCol);
            Raylib.DrawCube(new Vector3(0f, 5.35f, bz), 17.6f, 0.45f, 2.4f, steelCol);
            Raylib.DrawCube(new Vector3(0f, 6.15f, bz - 1.15f), 17.6f, 1.15f, 0.08f, new Color(130, 175, 210, 110));
            Raylib.DrawCube(new Vector3(0f, 6.15f, bz + 1.15f), 17.6f, 1.15f, 0.08f, new Color(130, 175, 210, 110));
            Raylib.DrawCube(new Vector3(0f, 5.10f, bz), 16.8f, 0.08f, 0.14f, trimLight);
        }

        // 6. Dãy nhà phố, cửa hàng 24H & quán cà phê bên PHẢI (X = -15.3f, mặt tiền X = -12.6f)
        Color[] wallPalette =
        [
            new(132, 138, 148, 255),
            new(146, 136, 124, 255),
            new(122, 134, 142, 255),
            new(140, 142, 134, 255)
        ];

        int startHouseIdx = Math.Max(0, (int)((minVisibleZ - 8f) / 7.5f));
        for (int idx = startHouseIdx; ; idx++)
        {
            float z = 8f + idx * 7.5f;
            if (z > maxVisibleZ || z > roadLength - 10f) break;

            int hv = StreetHash(idx, 19);
            float h = 7.0f + (hv % 4) * 2.8f;
            Color wallCol = wallPalette[hv % wallPalette.Length];

            Raylib.DrawCube(new Vector3(-15.3f, h * 0.5f, z), 5.4f, h, 7.3f, wallCol);
            Raylib.DrawCube(new Vector3(-15.3f, h + 0.15f, z), 5.6f, 0.3f, 7.4f, Dim(wallCol, 0.72f));

            Raylib.DrawCube(new Vector3(-12.58f, 4.8f, z), 0.10f, 1.45f, 2.4f, PickWindowColor(hv >> 2));
            if (h > 9.0f)
                Raylib.DrawCube(new Vector3(-12.58f, 7.8f, z), 0.10f, 1.40f, 2.4f, PickWindowColor(hv >> 5));

            int variant = hv % 5;
            bool isOpen = variant <= 2;
            var shop = vnShopSigns[(hv >> 3) % vnShopSigns.Length];

            Color signBg = isOpen ? shop.SignBg : Dim(shop.SignBg, 0.32f);
            Color signTx = isOpen ? shop.TextCol : Dim(shop.TextCol, 0.32f);
            Raylib.DrawCube(new Vector3(-12.35f, 3.25f, z), 0.25f, 0.78f, 5.2f, signBg);
            for (int li = 0; li < 7; li++)
            {
                float lw = 0.18f + ((hv >> (li + 2)) & 3) * 0.08f;
                float lz = z - 2.0f + li * 0.65f;
                Raylib.DrawCube(new Vector3(-12.20f, 3.25f, lz), 0.03f, 0.26f, lw, signTx);
            }

            if (isOpen)
            {
                Color glow = variant switch
                {
                    0 => new Color(205, 235, 255, 255),
                    1 => new Color(255, 210, 145, 255),
                    _ => new Color(190, 240, 215, 255)
                };
                Raylib.DrawCube(new Vector3(-12.55f, 1.40f, z), 0.05f, 2.55f, 4.2f, glow);
                Raylib.DrawCube(new Vector3(-10.8f, 0.176f, z), 3.2f, 0.006f, 4.6f, new Color(glow.R, glow.G, glow.B, (byte)28));
            }
            else
            {
                Raylib.DrawCube(new Vector3(-12.55f, 1.45f, z), 0.07f, 2.9f, 4.4f, new Color(115, 120, 128, 255));
            }

            if ((hv >> 9) % 3 == 0)
            {
                DrawParkedScooter(new Vector3(-9.6f, 0.17f, z - 0.8f), 90f, parkedBikeColors[(hv >> 12) % parkedBikeColors.Length]);
            }
            if (isOpen && (hv >> 15) % 7 == 0)
            {
                DrawStreetFoodCart(-9.2f, z + 2.2f, hv);
            }
        }

        // 7. Hàng cây xanh bên phải & Tòa nhà cao tầng phía xa bên kia sông (+X)
        float treeStart = MathF.Floor(minVisibleZ / 26f) * 26f;
        for (float tz = treeStart; tz < maxVisibleZ && tz < roadLength - 12f; tz += 26f)
        {
            if (tz < 12f || tz < minVisibleZ) continue;
            if (MathF.Abs(tz - Ch2TargetBusStopZ) < 14f) continue;
            DrawStreetTree(-8.3f, tz, StreetHash((int)(tz / 26f), 7));
        }

        int skyBlockFirst = Math.Max(0, (int)((minVisibleZ - 40f) / 65f));
        for (int sb = skyBlockFirst; ; sb++)
        {
            float sz = sb * 65f + 30f;
            if (sz > maxVisibleZ + 80f || sz > roadLength + 60f) break;
            int sh = StreetHash(sb, 31);
            if (sh % 3 == 0) continue;

            float bh = 28f + (sh % 5) * 9f;
            float bw = 14f + ((sh >> 3) % 3) * 4f;
            Raylib.DrawCube(new Vector3(58f, bh * 0.5f - 1f, sz), 12f, bh, bw, new Color(18, 24, 36, 255));
            for (float wy = 5f; wy < bh - 3f; wy += 4.2f)
            {
                if (((sh + (int)wy) % 3) == 0) continue;
                Raylib.DrawCube(new Vector3(51.9f, wy, sz), 0.15f, 1.1f, bw * 0.72f, new Color(240, 205, 130, 175));
            }
        }

        // 8. VỊNH TRẠM XE BUÝT ĐỊNH MỆNH TẠI MỐC 1620m (bên PHẢI đường)
        if (Ch2TargetBusStopZ >= minVisibleZ - 16f && Ch2TargetBusStopZ <= maxVisibleZ + 16f)
        {
            DrawCh2BusStopBay(Ch2TargetBusStopZ);
        }

        // 9. Cabin xe máy, bánh trước (để nhìn thấy khi cúi xuống) & chùm đèn pha
        if (drawBikeHandlebar)
        {
            DrawBikeCockpit(riderPos, yaw, steer, headlightOn);
            DrawCh2FrontWheelPeek(riderPos, yaw, steer);
        }

        if (headlightOn && !rearView)
        {
            DrawHeadlightBeam(riderPos, yaw, steer);
        }
    }

    static void DrawCh2FrontWheelPeek(Vector3 riderPos, float yaw, float steer)
    {
        float totalAngle = yaw + steer * 0.45f;
        Vector3 fwd = new(MathF.Sin(totalAngle), 0f, MathF.Cos(totalAngle));
        Vector3 right = new(MathF.Cos(totalAngle), 0f, -MathF.Sin(totalAngle));

        Vector3 wheelCenter = riderPos + fwd * 0.72f + new Vector3(0f, 0.24f, 0f);
        // Lốp trước & dè chắn bùn đỏ đồng màu xe để khi cúi xuống thấy rõ bánh xe trên mặt nhựa
        Raylib.DrawCylinderEx(wheelCenter - right * 0.055f, wheelCenter + right * 0.055f, 0.24f, 0.24f, 16, new Color(26, 28, 32, 255));
        Raylib.DrawCylinderEx(wheelCenter - right * 0.060f, wheelCenter + right * 0.060f, 0.14f, 0.14f, 12, new Color(145, 152, 162, 255));
        Vector3 fenderPos = wheelCenter + new Vector3(0f, 0.24f, 0f);
        Raylib.DrawCube(fenderPos, 0.15f, 0.07f, 0.36f, new Color(175, 34, 38, 255));
    }

    static void DrawCh2BusStopBay(float z)
    {
        const float shelterX = -9.2f;
        Color metal = new(70, 78, 90, 255);

        // Vạch kẻ vịnh dừng xe buýt màu vàng dưới lòng đường bên phải
        Raylib.DrawCube(new Vector3(-6.1f, 0.009f, z), 2.3f, 0.01f, 12.0f, new Color(225, 180, 45, 165));
        Raylib.DrawCube(new Vector3(-6.1f, 0.011f, z), 1.9f, 0.01f, 11.4f, new Color(24, 27, 33, 255));

        // Nhà chờ xe buýt có mái che & bảng đèn sáng
        Raylib.DrawCube(new Vector3(shelterX - 1.1f, 1.45f, z - 2.1f), 0.09f, 2.6f, 0.09f, metal);
        Raylib.DrawCube(new Vector3(shelterX - 1.1f, 1.45f, z + 2.1f), 0.09f, 2.6f, 0.09f, metal);
        Raylib.DrawCube(new Vector3(shelterX + 1.1f, 1.45f, z - 2.1f), 0.09f, 2.6f, 0.09f, metal);
        Raylib.DrawCube(new Vector3(shelterX + 1.1f, 1.45f, z + 2.1f), 0.09f, 2.6f, 0.09f, metal);
        Raylib.DrawCube(new Vector3(shelterX, 2.80f, z), 2.7f, 0.10f, 4.6f, new Color(45, 65, 95, 255));

        // Hộp đèn tuyến số 09 phát sáng ấm áp giữa đêm
        Raylib.DrawCube(new Vector3(shelterX - 1.22f, 1.45f, z), 0.08f, 1.8f, 2.8f, new Color(215, 238, 255, 255));
        Raylib.DrawCube(new Vector3(shelterX - 0.72f, 0.68f, z), 0.44f, 0.08f, 2.6f, new Color(135, 100, 65, 255));
        Raylib.DrawCube(new Vector3(shelterX, 0.176f, z), 3.0f, 0.006f, 4.6f, new Color(200, 230, 255, 42));

        // Chốt bảo vệ bãi giữ xe 24/24 ngay cạnh trạm (để Tú gửi tạm xe máy)
        Raylib.DrawCube(new Vector3(-10.4f, 1.25f, z + 4.8f), 1.8f, 2.2f, 1.8f, new Color(42, 68, 92, 255));
        Raylib.DrawCube(new Vector3(-10.4f, 2.42f, z + 4.8f), 2.1f, 0.14f, 2.1f, new Color(28, 42, 58, 255));
        Raylib.DrawCube(new Vector3(-9.48f, 1.45f, z + 4.8f), 0.05f, 0.85f, 1.1f, new Color(255, 225, 150, 255));

        // Cột biển trạm xe buýt
        Raylib.DrawCylinder(new Vector3(-7.75f, 0.17f, z - 3.2f), 0.045f, 0.045f, 2.6f, 6, metal);
        Raylib.DrawCube(new Vector3(-7.75f, 2.90f, z - 3.2f), 0.52f, 0.52f, 0.05f, new Color(22, 105, 185, 255));
        Raylib.DrawCube(new Vector3(-7.75f, 2.90f, z - 3.23f), 0.30f, 0.24f, 0.02f, Color.White);
    }
}