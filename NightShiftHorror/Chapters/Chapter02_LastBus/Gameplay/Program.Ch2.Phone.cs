using System.Numerics;
using Raylib_cs;

partial class Program
{
    static bool ch2PhoneOpen = false;
    static float ch2PhoneSlide = 0f; // 0 = cất túi, 1 = cầm trước mặt

    // 0: Màn hình chính (Home) | 1: Tin nhắn với Mẹ | 2: Game 8-bit Star Defender
    static int ch2PhoneApp = 0;
    static int ch2PhoneMenuCursor = 0;
    static bool ch2MomTextReplied = false;
    static int ch2PhoneUnreadCount = 0;
    static int ch2PhoneReplyCursor = 0;
    static bool ch2PhoneAwaitingReplyChoice = false;

    // Thanh thông báo trượt xuống bên trong màn hình điện thoại
    static float ch2PhoneBannerTimer = 0f;
    static string ch2PhoneBannerTitleEn = "";
    static string ch2PhoneBannerTitleVi = "";
    static string ch2PhoneBannerPreviewEn = "";
    static string ch2PhoneBannerPreviewVi = "";

    struct Ch2PhoneChatMsg
    {
        public bool FromTu;
        public string TextEn;
        public string TextVi;
        public string TimeText;
    }

    static readonly List<Ch2PhoneChatMsg> ch2PhoneMessages = [];
    static string[] ch2PhoneReplyOptionsEn = [];
    static string[] ch2PhoneReplyOptionsVi = [];

    static RenderTexture2D ch2PhoneScreenTarget;
    static bool ch2PhoneTargetLoaded = false;

    const int PhoneTexW = 240;
    const int PhoneTexH = 420;

    // === MINI-GAME 8-BIT: STAR DEFENDER (NÂNG CẤP NÒNG BẮN & POWER-UP) ===
    static bool sdGameOver = false;
    static float sdPlayerX = 110f;
    static int sdPlayerHp = 3;
    const int SdMaxPlayerHp = 4;
    static int sdWeaponLevel = 1;         // 1 -> 4 nòng bắn
    static float sdOverdriveTimer = 0f;   // Bắn siêu tốc khi ăn thêm [W] ở cấp tối đa
    static bool sdHasShield = false;
    static float sdFireCooldown = 0f;
    static int sdScore = 0;
    static int sdHighScore = 0;
    static int sdCombo = 0;
    static float sdSpawnTimer = 0f;
    static float sdScreenShake = 0f;
    static float sdEmpFlashTimer = 0f;
    static string sdPickupBannerEn = "";
    static string sdPickupBannerVi = "";
    static float sdPickupBannerTimer = 0f;

    struct SdBullet
    {
        public bool Active;
        public float X;
        public float Y;
        public float Vx;
        public float Vy;
        public bool IsEnemy;
        public Color Col;
    }

    struct SdEnemy
    {
        public bool Active;
        public int Type; // 0: Scout, 1: Raider (zig-zag), 2: Cruiser (giáp dày)
        public float X;
        public float Y;
        public float Vx;
        public float Vy;
        public int Hp;
        public int MaxHp;
        public float ShootTimer;
    }

    struct SdPowerUp
    {
        public bool Active;
        public int Kind; // 0: [W] Nâng nòng bắn, 1: [S] Khiên, 2: [B] Bom EMP, 3: [H] Hồi máu
        public float X;
        public float Y;
    }

    struct SdParticle
    {
        public bool Active;
        public float X;
        public float Y;
        public float Vx;
        public float Vy;
        public float Life;
        public Color Col;
    }

    static readonly SdBullet[] sdBullets = new SdBullet[84];
    static readonly SdEnemy[] sdEnemies = new SdEnemy[22];
    static readonly SdPowerUp[] sdPowerUps = new SdPowerUp[8];
    static readonly SdParticle[] sdParticles = new SdParticle[56];
    static readonly Vector2[] sdStars = new Vector2[36];
    static bool sdStarsInit = false;

    static void ResetCh2PhoneState()
    {
        ch2PhoneOpen = false;
        ch2PhoneSlide = 0f;
        ch2PhoneApp = 0;
        ch2PhoneMenuCursor = 0;
        ch2MomTextReplied = false;
        ch2PhoneUnreadCount = 0;
        ch2PhoneReplyCursor = 0;
        ch2PhoneAwaitingReplyChoice = false;
        ch2PhoneReplyOptionsEn = [];
        ch2PhoneReplyOptionsVi = [];
        ch2PhoneBannerTimer = 0f;

        ch2PhoneMessages.Clear();
        ch2PhoneMessages.Add(new Ch2PhoneChatMsg
        {
            FromTu = false,
            TextEn = "Raining hard outside. Where are you, son?",
            TextVi = "Trời mưa lớn quá. Con về tới đâu rồi?",
            TimeText = "23:12"
        });
        ch2PhoneUnreadCount = 1;
    }

    static void ReceiveCh2PhoneMomMessage(string textEn, string textVi, bool requiresReplyChoice = false)
    {
        string clock = ch2Stops[Math.Clamp(ch2StopIndex, 0, ch2Stops.Length - 1)].TimeText;
        ch2PhoneMessages.Add(new Ch2PhoneChatMsg
        {
            FromTu = false,
            TextEn = textEn,
            TextVi = textVi,
            TimeText = clock
        });

        if (requiresReplyChoice && !ch2MomReplyDone)
        {
            ch2PhoneAwaitingReplyChoice = true;
            ch2PhoneReplyCursor = 0;
            ch2PhoneReplyOptionsEn =
            [
                "Almost at Binh Trieu Bridge, Mom.",
                "Heavy rain, don't wait by the gate."
            ];
            ch2PhoneReplyOptionsVi =
            [
                "Con sắp qua Cầu Bình Triệu rồi mẹ ơi.",
                "Mưa lớn lắm, mẹ đừng đứng chờ cửa nha."
            ];
        }

        if (!ch2PhoneOpen || ch2PhoneApp != 1)
        {
            ch2PhoneUnreadCount++;
        }

        // Kích hoạt thanh thông báo trượt bên trong màn hình điện thoại + tiếng chuông tin nhắn
        ch2PhoneBannerTitleEn = "SMS • Mom";
        ch2PhoneBannerTitleVi = "Tin nhắn • Mẹ";
        ch2PhoneBannerPreviewEn = textEn;
        ch2PhoneBannerPreviewVi = textVi;
        ch2PhoneBannerTimer = 5.5f;

        PlayPhoneNotificationChime();
    }

    static void PlayPhoneNotificationChime()
    {
        Raylib.SetSoundPitch(voiceStaticSound, 1.95f);
        Raylib.SetSoundVolume(voiceStaticSound, 0.45f);
        Raylib.PlaySound(voiceStaticSound);
    }

    static void EnsureCh2PhoneResources()
    {
        if (!ch2PhoneTargetLoaded)
        {
            ch2PhoneScreenTarget = Raylib.LoadRenderTexture(PhoneTexW, PhoneTexH);
            Raylib.SetTextureFilter(ch2PhoneScreenTarget.Texture, TextureFilter.Bilinear);
            ch2PhoneTargetLoaded = true;
            ResetStarDefenderGame();
        }

        if (!sdStarsInit)
        {
            Random r = new(8842);
            for (int i = 0; i < sdStars.Length; i++)
            {
                sdStars[i] = new Vector2(r.Next(6, PhoneTexW - 6), r.Next(24, PhoneTexH - 12));
            }
            sdStarsInit = true;
        }
    }

    static void ResetStarDefenderGame()
    {
        sdGameOver = false;
        sdPlayerX = PhoneTexW * 0.5f - 10f;
        sdPlayerHp = 3;
        sdWeaponLevel = 1;
        sdOverdriveTimer = 0f;
        sdHasShield = false;
        sdFireCooldown = 0f;
        sdScore = 0;
        sdCombo = 0;
        sdSpawnTimer = 0.5f;
        sdScreenShake = 0f;
        sdEmpFlashTimer = 0f;
        sdPickupBannerTimer = 0f;

        for (int i = 0; i < sdBullets.Length; i++) sdBullets[i].Active = false;
        for (int i = 0; i < sdEnemies.Length; i++) sdEnemies[i].Active = false;
        for (int i = 0; i < sdPowerUps.Length; i++) sdPowerUps[i].Active = false;
        for (int i = 0; i < sdParticles.Length; i++) sdParticles[i].Active = false;
    }

    static void ForceCloseCh2Phone()
    {
        ch2PhoneOpen = false;
    }

    static void UpdateAndDrawCh2PhoneSystem(float dt, bool allowToggle)
    {
        EnsureCh2PhoneResources();

        if (ch2PhoneBannerTimer > 0f)
        {
            ch2PhoneBannerTimer = MathF.Max(0f, ch2PhoneBannerTimer - dt);
        }

        if (allowToggle && !isTalking && (Raylib.IsKeyPressed(KeyboardKey.Tab) || Raylib.IsKeyPressed(KeyboardKey.P)))
        {
            ch2PhoneOpen = !ch2PhoneOpen;
            if (ch2PhoneOpen)
            {
                PlayPhoneBeep(1.65f);
                if (ch2PhoneApp == 1) ch2PhoneUnreadCount = 0;
            }
        }

        float targetSlide = ch2PhoneOpen ? 1f : 0f;
        ch2PhoneSlide += (targetSlide - ch2PhoneSlide) * (1f - MathF.Exp(-12f * dt));

        // Chỉ hiện nút nhỏ gọn ở góc dưới phải khi cất điện thoại (không hiện banner ở đầu màn hình FOV)
        if (allowToggle && !isTalking && ch2PhoneSlide < 0.05f)
        {
            bool hasUnread = ch2PhoneUnreadCount > 0;
            float pulse = hasUnread ? (0.5f + 0.5f * MathF.Sin((float)Raylib.GetTime() * 9f)) : 0f;

            string hint = hasUnread
                ? HT($"[TAB] New SMS ({ch2PhoneUnreadCount})", $"[TAB] Tin nhắn mới ({ch2PhoneUnreadCount})")
                : HT("[TAB] Open Phone", "[TAB] Mở điện thoại");

            int boxW = hasUnread ? 245 : 215;
            int bx = ScreenWidth - boxW - 22;
            int by = ScreenHeight - 56;

            Color bg = hasUnread
                ? new Color(18, 48, 36, (int)(210 + 40 * pulse))
                : new Color(10, 14, 22, 185);
            Color border = hasUnread
                ? new Color(80, 240, 150, (int)(180 + 75 * pulse))
                : new Color(80, 100, 130, 220);

            Raylib.DrawRectangleRounded(new Rectangle(bx, by, boxW, 38), 0.25f, 6, bg);
            Raylib.DrawRectangleRoundedLinesEx(new Rectangle(bx, by, boxW, 38), 0.25f, 6, 1.5f, border);

            if (hasUnread)
            {
                Raylib.DrawCircle(bx + 16, by + 19, 5f, new Color(85, 255, 155, 255));
                DrawViText(hint, bx + 28, by + 9, 18, new Color(225, 255, 235, 255));
            }
            else
            {
                DrawViText(hint, bx + 16, by + 9, 18, new Color(210, 225, 245, 255));
            }
        }

        if (ch2PhoneSlide <= 0.01f) return;

        // Xử lý điều khiển bên trong điện thoại
        if (ch2PhoneOpen && ch2PhoneSlide > 0.72f)
        {
            // Bấm [Q] hoặc [Backspace] luôn thoát về màn hình chính điện thoại (hoặc cất máy nếu đang ở Home)
            if (Raylib.IsKeyPressed(KeyboardKey.Q) || Raylib.IsKeyPressed(KeyboardKey.Backspace))
            {
                if (ch2PhoneApp != 0)
                {
                    ch2PhoneApp = 0;
                    PlayPhoneBeep(1.3f);
                }
                else
                {
                    ch2PhoneOpen = false;
                }
            }
            else if (ch2PhoneApp == 0)
            {
                if (Raylib.IsKeyPressed(KeyboardKey.W) || Raylib.IsKeyPressed(KeyboardKey.Up) ||
                    Raylib.IsKeyPressed(KeyboardKey.S) || Raylib.IsKeyPressed(KeyboardKey.Down))
                {
                    ch2PhoneMenuCursor = 1 - ch2PhoneMenuCursor;
                    PlayPhoneBeep(1.5f);
                }

                if (Raylib.IsKeyPressed(KeyboardKey.Enter) || Raylib.IsKeyPressed(KeyboardKey.Space))
                {
                    ch2PhoneApp = ch2PhoneMenuCursor == 0 ? 1 : 2;
                    if (ch2PhoneApp == 1)
                    {
                        ch2PhoneUnreadCount = 0;
                        ch2PhoneBannerTimer = 0f;
                    }
                    else if (ch2PhoneApp == 2 && sdGameOver)
                    {
                        ResetStarDefenderGame();
                    }
                    PlayPhoneBeep(1.8f);
                }
            }
            else if (ch2PhoneApp == 1)
            {
                ch2PhoneUnreadCount = 0;

                // Chọn dòng tin nhắn và gửi cho Mẹ ngay trong màn hình ứng dụng Tin nhắn
                if (ch2PhoneAwaitingReplyChoice && !ch2MomReplyDone && ch2PhoneReplyOptionsEn.Length > 0)
                {
                    if (Raylib.IsKeyPressed(KeyboardKey.W) || Raylib.IsKeyPressed(KeyboardKey.Up))
                    {
                        ch2PhoneReplyCursor = (ch2PhoneReplyCursor - 1 + ch2PhoneReplyOptionsEn.Length) % ch2PhoneReplyOptionsEn.Length;
                        PlayPhoneBeep(1.45f);
                    }
                    else if (Raylib.IsKeyPressed(KeyboardKey.S) || Raylib.IsKeyPressed(KeyboardKey.Down))
                    {
                        ch2PhoneReplyCursor = (ch2PhoneReplyCursor + 1) % ch2PhoneReplyOptionsEn.Length;
                        PlayPhoneBeep(1.45f);
                    }
                    else if (Raylib.IsKeyPressed(KeyboardKey.Enter) || Raylib.IsKeyPressed(KeyboardKey.Space))
                    {
                        string clock = ch2Stops[Math.Clamp(ch2StopIndex, 0, ch2Stops.Length - 1)].TimeText;
                        ch2PhoneMessages.Add(new Ch2PhoneChatMsg
                        {
                            FromTu = true,
                            TextEn = ch2PhoneReplyOptionsEn[ch2PhoneReplyCursor],
                            TextVi = ch2PhoneReplyOptionsVi[ch2PhoneReplyCursor],
                            TimeText = clock
                        });
                        ch2MomReplyDone = true;
                        ch2MomTextReplied = true;
                        ch2MomReplyVariant = ch2PhoneReplyCursor;
                        ch2PhoneAwaitingReplyChoice = false;
                        PlayPhoneBeep(2.05f);
                    }
                }
                else if (!ch2MomTextReplied && (Raylib.IsKeyPressed(KeyboardKey.Enter) || Raylib.IsKeyPressed(KeyboardKey.Space)))
                {
                    ch2PhoneMessages.Add(new Ch2PhoneChatMsg
                    {
                        FromTu = true,
                        TextEn = "Bike got a flat. Taking the last bus 09 home.",
                        TextVi = "Xe bị bể bánh. Con đang đi chuyến buýt 09 về.",
                        TimeText = "23:14"
                    });
                    ch2MomTextReplied = true;
                    PlayPhoneBeep(2.05f);
                }
            }
            else if (ch2PhoneApp == 2)
            {
                UpdateStarDefenderGame(dt);
            }
        }

        // 1. Vẽ toàn bộ màn hình điện thoại bằng viFont chuẩn dấu tiếng Việt & tiếng Anh
        RenderPhoneScreenToTexture();

        // 2. Vẽ thân máy smartphone bo tròn kim loại
        float scale = 1.42f;
        int screenW = (int)(PhoneTexW * scale);
        int screenH = (int)(PhoneTexH * scale);
        int bezelX = 13;
        int bezelTop = 24;
        int bezelBottom = 22;
        int phoneW = screenW + bezelX * 2;
        int phoneH = screenH + bezelTop + bezelBottom;

        int baseX = ScreenWidth - phoneW - 44;
        int hiddenY = ScreenHeight + 35;
        int shownY = ScreenHeight - phoneH - 18;
        int phoneX = baseX;
        int phoneY = (int)(hiddenY + (shownY - hiddenY) * ch2PhoneSlide);

        // Bóng đổ mềm
        Raylib.DrawRectangleRounded(new Rectangle(phoneX + 10, phoneY + 14, phoneW, phoneH), 0.11f, 12, new Color(0, 0, 0, 150));

        // Nút cứng cạnh viền
        Raylib.DrawRectangle(phoneX + phoneW, phoneY + 95, 3, 42, new Color(95, 105, 125, 255));
        Raylib.DrawRectangle(phoneX - 3, phoneY + 85, 3, 30, new Color(95, 105, 125, 255));
        Raylib.DrawRectangle(phoneX - 3, phoneY + 124, 3, 30, new Color(95, 105, 125, 255));

        // Vỏ titanium & viền sáng
        Raylib.DrawRectangleRounded(new Rectangle(phoneX, phoneY, phoneW, phoneH), 0.11f, 12, new Color(18, 22, 30, 255));
        Raylib.DrawRectangleRoundedLinesEx(new Rectangle(phoneX, phoneY, phoneW, phoneH), 0.11f, 12, 2.5f, new Color(105, 118, 142, 255));
        Raylib.DrawRectangleRoundedLinesEx(new Rectangle(phoneX + 3, phoneY + 3, phoneW - 6, phoneH - 6), 0.10f, 12, 1.0f, new Color(45, 52, 68, 255));

        // Cụm Dynamic Island
        int islandW = 76;
        int islandH = 12;
        int islandX = phoneX + (phoneW - islandW) / 2;
        int islandY = phoneY + 7;
        Raylib.DrawRectangleRounded(new Rectangle(islandX, islandY, islandW, islandH), 0.5f, 8, new Color(8, 10, 14, 255));
        Raylib.DrawCircle(islandX + islandW - 14, islandY + 6, 3.2f, new Color(28, 56, 95, 255));
        Raylib.DrawCircle(islandX + islandW - 14, islandY + 6, 1.3f, new Color(95, 165, 235, 220));

        // Màn hình RenderTexture
        Rectangle srcRect = new(0, 0, PhoneTexW, -PhoneTexH);
        Rectangle dstRect = new(phoneX + bezelX, phoneY + bezelTop, screenW, screenH);
        Raylib.DrawRectangleLinesEx(new Rectangle(dstRect.X - 1, dstRect.Y - 1, dstRect.Width + 2, dstRect.Height + 2), 1f, new Color(50, 62, 82, 255));
        Raylib.DrawTexturePro(ch2PhoneScreenTarget.Texture, srcRect, dstRect, Vector2.Zero, 0f, Color.White);

        // Home Bar dưới cùng
        Raylib.DrawRectangleRounded(new Rectangle(phoneX + phoneW / 2 - 44, phoneY + phoneH - 12, 88, 4), 0.5f, 6, new Color(130, 145, 170, 210));

        // Vệt phản chiếu kính cường lực
        Raylib.DrawTriangle(
            new Vector2(dstRect.X, dstRect.Y),
            new Vector2(dstRect.X, dstRect.Y + screenH * 0.38f),
            new Vector2(dstRect.X + screenW * 0.48f, dstRect.Y),
            new Color(255, 255, 255, 11)
        );

        // Thanh hướng dẫn phím tắt phía trên điện thoại
        string navTip = ch2PhoneApp == 0
            ? HT("[W/S] Select  [Enter] Open  [TAB] Hide", "[W/S] Chọn  [Enter] Mở  [TAB] Cất máy")
            : (ch2PhoneApp == 1
                ? (ch2PhoneAwaitingReplyChoice
                    ? HT("[W/S] Choose Reply  [Enter] Send  [Q] Home", "[W/S] Chọn tin nhắn  [Enter] Gửi  [Q] Thoát")
                    : HT("[Q] Back to Home  [TAB] Put away", "[Q] Về màn hình chính  [TAB] Cất máy"))
                : HT("[A/D] Move  [Enter] Retry  [Q] Exit Game", "[A/D] Di chuyển  [Enter] Chơi lại  [Q] Thoát game"));

        float tipW = Raylib.MeasureTextEx(viFont, navTip, 16f, 1f).X;
        int tipBoxW = (int)tipW + 22;
        int tipX = phoneX + (phoneW - tipBoxW) / 2;
        int tipY = phoneY - 30;
        Raylib.DrawRectangleRounded(new Rectangle(tipX, tipY, tipBoxW, 24), 0.3f, 6, new Color(10, 14, 22, 215));
        DrawViText(navTip, tipX + 11, tipY + 4, 16, new Color(225, 235, 248, 255));
    }

    static void PlayPhoneBeep(float pitch)
    {
        Raylib.SetSoundPitch(voiceStaticSound, pitch);
        Raylib.SetSoundVolume(voiceStaticSound, 0.25f);
        Raylib.PlaySound(voiceStaticSound);
    }

    // Helper vẽ chữ dùng viFont chuẩn dấu bên trong RenderTexture điện thoại
    static void DrawPhoneText(string text, float x, float y, float size, Color col)
    {
        Raylib.DrawTextEx(viFont, text, new Vector2(x, y), size, 0.8f, col);
    }

    static float DrawPhoneWrappedText(string text, float x, float y, float maxWidth, float size, float lineSpacing, Color col)
    {
        string[] words = text.Split(' ');
        string line = "";
        float curY = y;

        foreach (string w in words)
        {
            string test = string.IsNullOrEmpty(line) ? w : $"{line} {w}";
            if (Raylib.MeasureTextEx(viFont, test, size, 0.8f).X > maxWidth && !string.IsNullOrEmpty(line))
            {
                DrawPhoneText(line, x, curY, size, col);
                curY += lineSpacing;
                line = w;
            }
            else
            {
                line = test;
            }
        }

        if (!string.IsNullOrEmpty(line))
        {
            DrawPhoneText(line, x, curY, size, col);
            curY += lineSpacing;
        }
        return curY;
    }

    // === LOGIC MINI-GAME 8-BIT: STAR DEFENDER (4 CẤP NÒNG + 4 POWER-UP) ===
    static void SpawnSdExplosion(float x, float y, Color col, int count = 10)
    {
        for (int c = 0; c < count; c++)
        {
            for (int i = 0; i < sdParticles.Length; i++)
            {
                if (!sdParticles[i].Active)
                {
                    float ang = (c / (float)count) * MathF.PI * 2f + (float)Raylib.GetRandomValue(0, 100) * 0.02f;
                    float spd = Raylib.GetRandomValue(30, 95);
                    sdParticles[i] = new SdParticle
                    {
                        Active = true,
                        X = x,
                        Y = y,
                        Vx = MathF.Cos(ang) * spd,
                        Vy = MathF.Sin(ang) * spd,
                        Life = 0.35f + Raylib.GetRandomValue(0, 20) * 0.01f,
                        Col = col
                    };
                    break;
                }
            }
        }
    }

    static void FireSdPlayerBullet(float x, float y, float vx, float vy, Color col)
    {
        for (int i = 0; i < sdBullets.Length; i++)
        {
            if (!sdBullets[i].Active)
            {
                sdBullets[i] = new SdBullet
                {
                    Active = true,
                    X = x,
                    Y = y,
                    Vx = vx,
                    Vy = vy,
                    IsEnemy = false,
                    Col = col
                };
                return;
            }
        }
    }

    static void FireSdEnemyBullet(float x, float y, float vx = 0f, float vy = 120f)
    {
        for (int i = 0; i < sdBullets.Length; i++)
        {
            if (!sdBullets[i].Active)
            {
                sdBullets[i] = new SdBullet
                {
                    Active = true,
                    X = x,
                    Y = y,
                    Vx = vx,
                    Vy = vy,
                    IsEnemy = true,
                    Col = Color.Red
                };
                return;
            }
        }
    }

    static void TriggerSdEmpBomb()
    {
        sdEmpFlashTimer = 0.35f;
        sdScreenShake = 6.0f;
        PlayPhoneBeep(0.65f);

        // Xóa toàn bộ đạn địch
        for (int b = 0; b < sdBullets.Length; b++)
        {
            if (sdBullets[b].Active && sdBullets[b].IsEnemy)
            {
                SpawnSdExplosion(sdBullets[b].X, sdBullets[b].Y, Color.SkyBlue, 4);
                sdBullets[b].Active = false;
            }
        }

        // Gây sát thương lớn lên toàn bộ tàu địch trên màn hình
        for (int i = 0; i < sdEnemies.Length; i++)
        {
            if (!sdEnemies[i].Active) continue;
            sdEnemies[i].Hp -= 3;
            SpawnSdExplosion(sdEnemies[i].X + 9, sdEnemies[i].Y + 8, Color.SkyBlue, 10);
            if (sdEnemies[i].Hp <= 0)
            {
                sdEnemies[i].Active = false;
                sdScore += 20;
                if (sdScore > sdHighScore) sdHighScore = sdScore;
            }
        }
    }

    static void UpdateStarDefenderGame(float dt)
    {
        for (int i = 0; i < sdStars.Length; i++)
        {
            float spd = (i % 3 == 0) ? 65f : 32f;
            sdStars[i].Y += spd * dt;
            if (sdStars[i].Y > PhoneTexH)
            {
                sdStars[i].Y = 24f;
                sdStars[i].X = Raylib.GetRandomValue(6, PhoneTexW - 6);
            }
        }

        if (sdScreenShake > 0f) sdScreenShake = MathF.Max(0f, sdScreenShake - dt * 18f);
        if (sdEmpFlashTimer > 0f) sdEmpFlashTimer = MathF.Max(0f, sdEmpFlashTimer - dt);
        if (sdPickupBannerTimer > 0f) sdPickupBannerTimer = MathF.Max(0f, sdPickupBannerTimer - dt);

        for (int i = 0; i < sdParticles.Length; i++)
        {
            if (!sdParticles[i].Active) continue;
            sdParticles[i].X += sdParticles[i].Vx * dt;
            sdParticles[i].Y += sdParticles[i].Vy * dt;
            sdParticles[i].Life -= dt;
            if (sdParticles[i].Life <= 0f) sdParticles[i].Active = false;
        }

        if (sdGameOver)
        {
            if (Raylib.IsKeyPressed(KeyboardKey.Enter) || Raylib.IsKeyPressed(KeyboardKey.Space))
            {
                ResetStarDefenderGame();
                PlayPhoneBeep(1.9f);
            }
            return;
        }

        if (sdOverdriveTimer > 0f) sdOverdriveTimer = MathF.Max(0f, sdOverdriveTimer - dt);

        // Di chuyển tàu chiến 8-bit
        float moveDir = 0f;
        if (Raylib.IsKeyDown(KeyboardKey.A) || Raylib.IsKeyDown(KeyboardKey.Left)) moveDir -= 1f;
        if (Raylib.IsKeyDown(KeyboardKey.D) || Raylib.IsKeyDown(KeyboardKey.Right)) moveDir += 1f;
        sdPlayerX = Math.Clamp(sdPlayerX + moveDir * 138f * dt, 12f, PhoneTexW - 32f);

        // Bắn đạn theo cấp độ nòng súng (1 -> 4 nòng) + Overdrive
        float baseRate = Raylib.IsKeyDown(KeyboardKey.Space) ? 0.16f : 0.23f;
        if (sdOverdriveTimer > 0f) baseRate *= 0.65f;

        sdFireCooldown -= dt;
        if (sdFireCooldown <= 0f)
        {
            sdFireCooldown = baseRate;
            float cx = sdPlayerX + 9f;
            float topY = PhoneTexH - 46f;
            Color bCol = sdOverdriveTimer > 0f ? Color.Gold : (sdWeaponLevel >= 3 ? Color.SkyBlue : Color.Lime);

            if (sdWeaponLevel == 1)
            {
                FireSdPlayerBullet(cx, topY, 0f, -240f, bCol);
            }
            else if (sdWeaponLevel == 2)
            {
                FireSdPlayerBullet(cx - 5f, topY + 2f, 0f, -245f, bCol);
                FireSdPlayerBullet(cx + 5f, topY + 2f, 0f, -245f, bCol);
            }
            else if (sdWeaponLevel == 3)
            {
                FireSdPlayerBullet(cx, topY - 2f, 0f, -255f, bCol);
                FireSdPlayerBullet(cx - 7f, topY + 4f, -32f, -245f, bCol);
                FireSdPlayerBullet(cx + 7f, topY + 4f, 32f, -245f, bCol);
            }
            else
            {
                // Cấp 4: 4 nòng siêu thanh (2 nòng chính + 2 cánh tỏa)
                FireSdPlayerBullet(cx - 4f, topY - 2f, 0f, -265f, bCol);
                FireSdPlayerBullet(cx + 4f, topY - 2f, 0f, -265f, bCol);
                FireSdPlayerBullet(cx - 10f, topY + 5f, -45f, -250f, Color.Orange);
                FireSdPlayerBullet(cx + 10f, topY + 5f, 45f, -250f, Color.Orange);
            }
        }

        // Sinh đợt tàu địch
        float difficulty = 1.0f + Math.Min(1.6f, sdScore / 1400f);
        sdSpawnTimer -= dt * difficulty;
        if (sdSpawnTimer <= 0f)
        {
            sdSpawnTimer = 0.88f;
            for (int i = 0; i < sdEnemies.Length; i++)
            {
                if (!sdEnemies[i].Active)
                {
                    int roll = Raylib.GetRandomValue(0, 9);
                    int type = roll < 5 ? 0 : (roll < 8 ? 1 : 2);
                    int hp = type == 2 ? 4 : (type == 1 ? 2 : 1);
                    sdEnemies[i] = new SdEnemy
                    {
                        Active = true,
                        Type = type,
                        X = Raylib.GetRandomValue(18, PhoneTexW - 40),
                        Y = 44f,
                        Vx = type == 1 ? (Raylib.GetRandomValue(0, 1) == 0 ? 50f : -50f) : 0f,
                        Vy = (type == 2 ? 28f : 48f) * difficulty,
                        Hp = hp,
                        MaxHp = hp,
                        ShootTimer = 1.1f + Raylib.GetRandomValue(0, 10) * 0.1f
                    };
                    break;
                }
            }
        }

        // Cập nhật đạn
        for (int i = 0; i < sdBullets.Length; i++)
        {
            if (!sdBullets[i].Active) continue;
            sdBullets[i].X += sdBullets[i].Vx * dt;
            sdBullets[i].Y += sdBullets[i].Vy * dt;
            if (sdBullets[i].Y < 38f || sdBullets[i].Y > PhoneTexH || sdBullets[i].X < 0f || sdBullets[i].X > PhoneTexW)
            {
                sdBullets[i].Active = false;
            }
        }

        // Cập nhật kẻ địch & va chạm
        Rectangle playerRect = new(sdPlayerX + 4, PhoneTexH - 42, 12, 14);
        for (int i = 0; i < sdEnemies.Length; i++)
        {
            if (!sdEnemies[i].Active) continue;

            sdEnemies[i].X += sdEnemies[i].Vx * dt;
            sdEnemies[i].Y += sdEnemies[i].Vy * dt;

            if (sdEnemies[i].X < 10f || sdEnemies[i].X > PhoneTexW - 30f)
            {
                sdEnemies[i].Vx = -sdEnemies[i].Vx;
            }

            if (sdEnemies[i].Type >= 1)
            {
                sdEnemies[i].ShootTimer -= dt;
                if (sdEnemies[i].ShootTimer <= 0f)
                {
                    sdEnemies[i].ShootTimer = sdEnemies[i].Type == 2 ? 1.45f : 1.75f;
                    FireSdEnemyBullet(sdEnemies[i].X + 9f, sdEnemies[i].Y + 16f, 0f, 125f);
                    if (sdEnemies[i].Type == 2)
                    {
                        FireSdEnemyBullet(sdEnemies[i].X + 4f, sdEnemies[i].Y + 14f, -28f, 118f);
                        FireSdEnemyBullet(sdEnemies[i].X + 14f, sdEnemies[i].Y + 14f, 28f, 118f);
                    }
                }
            }

            if (sdEnemies[i].Y > PhoneTexH)
            {
                sdEnemies[i].Active = false;
                sdCombo = 0;
                continue;
            }

            Rectangle enemyRect = new(sdEnemies[i].X, sdEnemies[i].Y, 20, 16);

            for (int b = 0; b < sdBullets.Length; b++)
            {
                if (!sdBullets[b].Active || sdBullets[b].IsEnemy) continue;
                Rectangle bRect = new(sdBullets[b].X, sdBullets[b].Y, 3, 7);
                if (Raylib.CheckCollisionRecs(bRect, enemyRect))
                {
                    sdBullets[b].Active = false;
                    sdEnemies[i].Hp--;
                    SpawnSdExplosion(sdBullets[b].X, sdBullets[b].Y, Color.Yellow, 4);

                    if (sdEnemies[i].Hp <= 0)
                    {
                        sdEnemies[i].Active = false;
                        sdCombo++;
                        int pts = (sdEnemies[i].Type == 2 ? 50 : (sdEnemies[i].Type == 1 ? 25 : 10)) + Math.Min(40, sdCombo * 2);
                        sdScore += pts;
                        if (sdScore > sdHighScore) sdHighScore = sdScore;
                        sdScreenShake = 2.8f;
                        SpawnSdExplosion(sdEnemies[i].X + 10, sdEnemies[i].Y + 8, sdEnemies[i].Type == 2 ? Color.Magenta : Color.Orange, 14);
                        PlayPhoneBeep(1.75f);

                        // Rơi vật phẩm sức mạnh (32% tỉ lệ)
                        if (Raylib.GetRandomValue(0, 99) < 32)
                        {
                            for (int p = 0; p < sdPowerUps.Length; p++)
                            {
                                if (!sdPowerUps[p].Active)
                                {
                                    int pRoll = Raylib.GetRandomValue(0, 99);
                                    int kind = pRoll < 45 ? 0 : (pRoll < 72 ? 1 : (pRoll < 88 ? 2 : 3));
                                    sdPowerUps[p] = new SdPowerUp
                                    {
                                        Active = true,
                                        Kind = kind,
                                        X = sdEnemies[i].X + 4,
                                        Y = sdEnemies[i].Y
                                    };
                                    break;
                                }
                            }
                        }
                    }
                    break;
                }
            }

            if (sdEnemies[i].Active && Raylib.CheckCollisionRecs(playerRect, enemyRect))
            {
                sdEnemies[i].Active = false;
                DamageSdPlayer();
            }
        }

        // Đạn địch trúng người chơi
        for (int b = 0; b < sdBullets.Length; b++)
        {
            if (!sdBullets[b].Active || !sdBullets[b].IsEnemy) continue;
            Rectangle ebRect = new(sdBullets[b].X, sdBullets[b].Y, 3, 6);
            if (Raylib.CheckCollisionRecs(ebRect, playerRect))
            {
                sdBullets[b].Active = false;
                DamageSdPlayer();
            }
        }

        // Ăn vật phẩm sức mạnh
        for (int p = 0; p < sdPowerUps.Length; p++)
        {
            if (!sdPowerUps[p].Active) continue;
            sdPowerUps[p].Y += 62f * dt;
            if (sdPowerUps[p].Y > PhoneTexH)
            {
                sdPowerUps[p].Active = false;
                continue;
            }
            Rectangle pRect = new(sdPowerUps[p].X, sdPowerUps[p].Y, 13, 13);
            if (Raylib.CheckCollisionRecs(pRect, playerRect))
            {
                int k = sdPowerUps[p].Kind;
                if (k == 0)
                {
                    if (sdWeaponLevel < 4)
                    {
                        sdWeaponLevel++;
                        sdPickupBannerEn = $"WEAPON LV.{sdWeaponLevel}!";
                        sdPickupBannerVi = $"NÂNG NÒNG CẤP {sdWeaponLevel}!";
                    }
                    else
                    {
                        sdOverdriveTimer = 7.0f;
                        sdPickupBannerEn = "HYPER OVERDRIVE!";
                        sdPickupBannerVi = "BẮN SIÊU THANH!";
                    }
                }
                else if (k == 1)
                {
                    sdHasShield = true;
                    sdPickupBannerEn = "ENERGY SHIELD!";
                    sdPickupBannerVi = "KHIÊN NĂNG LƯỢNG!";
                }
                else if (k == 2)
                {
                    TriggerSdEmpBomb();
                    sdPickupBannerEn = "EMP NOVA BLAST!";
                    sdPickupBannerVi = "BOM XUNG ĐIỆN EMP!";
                }
                else
                {
                    if (sdPlayerHp < SdMaxPlayerHp) sdPlayerHp++;
                    sdPickupBannerEn = "REPAIR +1 HP!";
                    sdPickupBannerVi = "HỒI +1 GIÁP!";
                }

                sdPickupBannerTimer = 2.0f;
                sdPowerUps[p].Active = false;
                sdScore += 20;
                if (sdScore > sdHighScore) sdHighScore = sdScore;
                PlayPhoneBeep(2.15f);
            }
        }
    }

    static void DamageSdPlayer()
    {
        sdCombo = 0;
        sdScreenShake = 5.5f;
        if (sdHasShield)
        {
            sdHasShield = false;
            SpawnSdExplosion(sdPlayerX + 10, PhoneTexH - 36, Color.SkyBlue, 12);
            PlayPhoneBeep(1.1f);
            return;
        }

        // Bị trúng đạn sẽ giảm 1 cấp nòng súng (tối thiểu cấp 1)
        if (sdWeaponLevel > 1) sdWeaponLevel--;
        sdPlayerHp--;
        SpawnSdExplosion(sdPlayerX + 10, PhoneTexH - 36, Color.Red, 16);
        PlayPhoneBeep(0.55f);
        if (sdPlayerHp <= 0)
        {
            sdGameOver = true;
        }
    }

    // === VẼ NỘI DUNG MÀN HÌNH ĐIỆN THOẠI 240x420 (DÙNG viFont CHUẨN DẤU) ===
    static void RenderPhoneScreenToTexture()
    {
        Raylib.BeginTextureMode(ch2PhoneScreenTarget);
        Raylib.ClearBackground(new Color(11, 16, 26, 255));

        // Thanh trạng thái trên cùng
        Raylib.DrawRectangle(0, 0, PhoneTexW, 22, new Color(6, 10, 18, 255));
        string clockText = ch2Stops[Math.Clamp(ch2StopIndex, 0, ch2Stops.Length - 1)].TimeText;
        DrawPhoneText(clockText, 8, 4, 13f, Color.RayWhite);

        // Cột sóng chập chờn
        bool signalFlicker = ((int)(Raylib.GetTime() * 3.0) % 5) != 0;
        Raylib.DrawRectangle(PhoneTexW - 52, 13, 3, 5, Color.Lime);
        Raylib.DrawRectangle(PhoneTexW - 47, 10, 3, 8, signalFlicker ? Color.Orange : new Color(50, 56, 68, 255));
        Raylib.DrawRectangle(PhoneTexW - 42, 6, 3, 12, new Color(50, 56, 68, 255));

        // Pin
        Raylib.DrawRectangleLines(PhoneTexW - 32, 6, 22, 11, Color.RayWhite);
        Raylib.DrawRectangle(PhoneTexW - 30, 8, 9, 7, Color.Green);

        if (ch2PhoneApp == 0)
        {
            // === MÀN HÌNH CHÍNH (HOME SCREEN) ===
            Raylib.DrawRectangleGradientV(0, 22, PhoneTexW, PhoneTexH - 22, new Color(16, 28, 48, 255), new Color(9, 13, 22, 255));
            for (int bx = 0; bx < PhoneTexW; bx += 26)
            {
                int bh = 36 + ((bx * 17) % 44);
                Raylib.DrawRectangle(bx, PhoneTexH - bh, 24, bh, new Color(18, 26, 42, 255));
                Raylib.DrawRectangle(bx + 5, PhoneTexH - bh + 8, 4, 4, new Color(240, 200, 110, 165));
                Raylib.DrawRectangle(bx + 14, PhoneTexH - bh + 18, 4, 4, new Color(120, 195, 255, 145));
            }

            // Đồng hồ lớn
            DrawPhoneText(clockText, 58, 44, 40f, Color.RayWhite);
            DrawPhoneText(HT("BUS ROUTE 09 • NIGHT", "TUYẾN 09 • CHUYẾN ĐÊM"), 44, 90, 13f, new Color(135, 185, 240, 255));

            // Thẻ App 1: Tin nhắn
            bool sel0 = ch2PhoneMenuCursor == 0;
            Raylib.DrawRectangle(14, 132, PhoneTexW - 28, 76, sel0 ? new Color(34, 68, 112, 245) : new Color(20, 30, 46, 230));
            Raylib.DrawRectangleLines(14, 132, PhoneTexW - 28, 76, sel0 ? Color.SkyBlue : new Color(55, 72, 96, 255));
            Raylib.DrawRectangleRounded(new Rectangle(24, 148, 42, 42), 0.25f, 6, new Color(40, 180, 95, 255));
            DrawPhoneText("SMS", 31, 161, 14f, Color.White);

            if (ch2PhoneUnreadCount > 0)
            {
                Raylib.DrawCircle(66, 148, 9f, Color.Red);
                DrawPhoneText($"{ch2PhoneUnreadCount}", 62, 141, 13f, Color.White);
            }

            DrawPhoneText(HT("Messages", "Tin nhắn"), 78, 146, 16f, Color.White);
            string msgPreview = ch2PhoneUnreadCount > 0
                ? HT("New message from Mom!", "Tin nhắn mới từ Mẹ!")
                : (ch2MomTextReplied ? HT("Replied to Mom", "Đã nhắn tin cho Mẹ") : HT("Mom (1)", "Mẹ (1)"));
            DrawPhoneText(msgPreview, 78, 170, 13f, ch2PhoneUnreadCount > 0 ? Color.Yellow : Color.LightGray);

            // Thẻ App 2: Game 8-bit Star Defender
            bool sel1 = ch2PhoneMenuCursor == 1;
            Raylib.DrawRectangle(14, 224, PhoneTexW - 28, 76, sel1 ? new Color(72, 42, 116, 245) : new Color(20, 30, 46, 230));
            Raylib.DrawRectangleLines(14, 224, PhoneTexW - 28, 76, sel1 ? Color.Violet : new Color(55, 72, 96, 255));
            Raylib.DrawRectangleRounded(new Rectangle(24, 240, 42, 42), 0.25f, 6, new Color(215, 65, 85, 255));
            Raylib.DrawRectangle(43, 248, 4, 20, Color.White);
            Raylib.DrawRectangle(35, 258, 20, 7, Color.SkyBlue);

            DrawPhoneText("Star Defender", 78, 238, 16f, Color.White);
            DrawPhoneText($"8-BIT • HI: {sdHighScore:D4}", 78, 262, 13f, Color.Gold);
        }
        else if (ch2PhoneApp == 1)
        {
            // === APP TIN NHẮN VỚI MẸ ===
            Raylib.DrawRectangle(0, 22, PhoneTexW, 30, new Color(22, 38, 62, 255));
            DrawPhoneText(HT("< Mom", "< Mẹ"), 10, 29, 15f, Color.SkyBlue);
            DrawPhoneText(HT("[Q] Home", "[Q] Thoát"), PhoneTexW - 68, 30, 13f, Color.Yellow);

            int startIdx = Math.Max(0, ch2PhoneMessages.Count - 3);
            float curY = 60f;
            for (int i = startIdx; i < ch2PhoneMessages.Count; i++)
            {
                var m = ch2PhoneMessages[i];
                string body = HT(m.TextEn, m.TextVi);
                float estLines = MathF.Ceiling(Raylib.MeasureTextEx(viFont, body, 13f, 0.8f).X / 162f);
                float boxH = 26f + MathF.Max(1f, estLines) * 16f;

                if (!m.FromTu)
                {
                    Raylib.DrawRectangleRounded(new Rectangle(10, curY, 184, boxH), 0.15f, 6, new Color(34, 46, 66, 255));
                    DrawPhoneText($"{HT("Mom", "Mẹ")} • {m.TimeText}", 18, curY + 5, 11f, Color.SkyBlue);
                    DrawPhoneWrappedText(body, 18, curY + 20, 168f, 13f, 15f, Color.RayWhite);
                }
                else
                {
                    Raylib.DrawRectangleRounded(new Rectangle(46, curY, 184, boxH), 0.15f, 6, new Color(28, 92, 64, 255));
                    DrawPhoneText($"{HT("Tu", "Tú")} • {m.TimeText}", 54, curY + 5, 11f, Color.Lime);
                    DrawPhoneWrappedText(body, 54, curY + 20, 168f, 13f, 15f, Color.White);
                }
                curY += boxH + 10f;
            }

            // Khung chọn câu trả lời ngay bên trong ứng dụng Tin nhắn
            if (ch2PhoneAwaitingReplyChoice && !ch2MomReplyDone && ch2PhoneReplyOptionsEn.Length > 0)
            {
                int panelY = PhoneTexH - 108;
                Raylib.DrawRectangle(0, panelY - 4, PhoneTexW, 112, new Color(10, 15, 24, 248));
                Raylib.DrawLine(0, panelY - 4, PhoneTexW, panelY - 4, Color.SkyBlue);
                DrawPhoneText(HT("Choose reply [W/S] • [Enter] Send:", "Chọn câu trả lời [W/S] • [Enter] Gửi:"), 10, panelY + 2, 12f, Color.Yellow);

                for (int opt = 0; opt < ch2PhoneReplyOptionsEn.Length; opt++)
                {
                    int oy = panelY + 20 + opt * 42;
                    bool isSel = ch2PhoneReplyCursor == opt;
                    Raylib.DrawRectangleRounded(new Rectangle(8, oy, PhoneTexW - 16, 36), 0.18f, 6,
                        isSel ? new Color(36, 86, 132, 255) : new Color(22, 30, 44, 255));
                    Raylib.DrawRectangleRoundedLinesEx(new Rectangle(8, oy, PhoneTexW - 16, 36), 0.18f, 6, 1.2f,
                        isSel ? Color.Yellow : new Color(60, 75, 95, 255));

                    string optTxt = HT(ch2PhoneReplyOptionsEn[opt], ch2PhoneReplyOptionsVi[opt]);
                    DrawPhoneWrappedText(optTxt, 14, oy + 4, PhoneTexW - 28, 12f, 14f, isSel ? Color.White : Color.LightGray);
                }
            }
            else if (!ch2MomTextReplied)
            {
                Raylib.DrawRectangleRounded(new Rectangle(14, PhoneTexH - 46, PhoneTexW - 28, 32), 0.2f, 6, new Color(28, 76, 118, 255));
                Raylib.DrawRectangleRoundedLinesEx(new Rectangle(14, PhoneTexH - 46, PhoneTexW - 28, 32), 0.2f, 6, 1.2f, Color.SkyBlue);
                DrawPhoneText(HT("[ENTER] Text Mom", "[ENTER] Nhắn tin cho Mẹ"), 38, PhoneTexH - 38, 13f, Color.Yellow);
            }
        }
        else if (ch2PhoneApp == 2)
        {
            // === VẼ MINI-GAME 8-BIT: STAR DEFENDER ===
            int shakeX = sdScreenShake > 0.1f ? Raylib.GetRandomValue(-(int)sdScreenShake, (int)sdScreenShake) : 0;

            Raylib.DrawRectangle(0, 22, PhoneTexW, PhoneTexH - 22, new Color(8, 10, 18, 255));

            // Sao nền pixel
            for (int i = 0; i < sdStars.Length; i++)
            {
                Color sc = (i % 3 == 0) ? new Color(180, 210, 255, 220) : new Color(90, 110, 150, 180);
                Raylib.DrawRectangle((int)sdStars[i].X + shakeX, (int)sdStars[i].Y, 2, 2, sc);
            }

            // Vật phẩm sức mạnh (W: Nâng nòng, S: Khiên, B: Bom EMP, H: Hồi máu)
            for (int p = 0; p < sdPowerUps.Length; p++)
            {
                if (!sdPowerUps[p].Active) continue;
                int px = (int)sdPowerUps[p].X + shakeX;
                int py = (int)sdPowerUps[p].Y;
                Color pCol = sdPowerUps[p].Kind switch
                {
                    0 => Color.Orange,
                    1 => Color.SkyBlue,
                    2 => Color.Magenta,
                    _ => Color.Lime
                };
                string pTag = sdPowerUps[p].Kind switch { 0 => "W", 1 => "S", 2 => "B", _ => "H" };
                Raylib.DrawRectangle(px, py, 14, 14, pCol);
                Raylib.DrawRectangleLines(px, py, 14, 14, Color.White);
                DrawPhoneText(pTag, px + 3, py + 1, 11f, Color.Black);
            }

            // Tàu địch 8-bit
            for (int i = 0; i < sdEnemies.Length; i++)
            {
                if (!sdEnemies[i].Active) continue;
                int ex = (int)sdEnemies[i].X + shakeX;
                int ey = (int)sdEnemies[i].Y;
                Color eCol = sdEnemies[i].Type == 2 ? Color.Magenta : (sdEnemies[i].Type == 1 ? Color.Orange : Color.Red);

                Raylib.DrawRectangle(ex + 3, ey, 14, 12, eCol);
                Raylib.DrawRectangle(ex, ey + 5, 20, 7, eCol);
                Raylib.DrawRectangle(ex + 4, ey + 5, 3, 3, Color.Yellow);
                Raylib.DrawRectangle(ex + 13, ey + 5, 3, 3, Color.Yellow);

                if (sdEnemies[i].MaxHp > 1)
                {
                    int hpW = (int)(20f * (sdEnemies[i].Hp / (float)sdEnemies[i].MaxHp));
                    Raylib.DrawRectangle(ex, ey - 4, hpW, 2, Color.Lime);
                }
            }

            // Đạn laser
            for (int b = 0; b < sdBullets.Length; b++)
            {
                if (!sdBullets[b].Active) continue;
                int bx = (int)sdBullets[b].X + shakeX;
                int by = (int)sdBullets[b].Y;
                if (sdBullets[b].IsEnemy)
                    Raylib.DrawRectangle(bx, by, 3, 6, Color.Red);
                else
                    Raylib.DrawRectangle(bx, by, 3, 8, sdBullets[b].Col);
            }

            // Hạt nổ pixel
            for (int i = 0; i < sdParticles.Length; i++)
            {
                if (!sdParticles[i].Active) continue;
                Raylib.DrawRectangle((int)sdParticles[i].X + shakeX, (int)sdParticles[i].Y, 2, 2, sdParticles[i].Col);
            }

            // Tàu người chơi 8-bit (hiển thị thêm nòng súng phụ khi nâng cấp)
            int shipX = (int)sdPlayerX + shakeX;
            int shipY = PhoneTexH - 44;
            Raylib.DrawRectangle(shipX + 8, shipY, 4, 16, Color.White);
            Raylib.DrawRectangle(shipX + 3, shipY + 7, 14, 9, Color.SkyBlue);
            Raylib.DrawRectangle(shipX, shipY + 12, 20, 5, new Color(45, 145, 235, 255));
            if (sdWeaponLevel >= 2)
            {
                Raylib.DrawRectangle(shipX + 2, shipY + 4, 2, 6, Color.Orange);
                Raylib.DrawRectangle(shipX + 16, shipY + 4, 2, 6, Color.Orange);
            }
            if (sdWeaponLevel >= 4)
            {
                Raylib.DrawRectangle(shipX - 2, shipY + 8, 2, 7, Color.Gold);
                Raylib.DrawRectangle(shipX + 20, shipY + 8, 2, 7, Color.Gold);
            }
            Raylib.DrawRectangle(shipX + 8, shipY + 17, 4, ((int)(Raylib.GetTime() * 20) % 2 == 0) ? 5 : 2, Color.Orange);

            if (sdHasShield)
            {
                Raylib.DrawRectangleLines(shipX - 4, shipY - 4, 28, 26, Color.SkyBlue);
            }

            // Hiệu ứng chớp EMP
            if (sdEmpFlashTimer > 0f)
            {
                int flashA = (int)(160 * (sdEmpFlashTimer / 0.35f));
                Raylib.DrawRectangle(0, 22, PhoneTexW, PhoneTexH - 22, new Color(120, 220, 255, flashA));
            }

            // Thông báo nhặt power-up ngắn
            if (sdPickupBannerTimer > 0f)
            {
                string pMsg = HT(sdPickupBannerEn, sdPickupBannerVi);
                float pw = Raylib.MeasureTextEx(viFont, pMsg, 13f, 0.8f).X;
                DrawPhoneText(pMsg, (PhoneTexW - pw) * 0.5f, 52, 13f, Color.Gold);
            }

            // HUD trên của game 8-bit
            Raylib.DrawRectangle(0, 22, PhoneTexW, 24, new Color(12, 18, 30, 238));
            DrawPhoneText($"SC:{sdScore:D4}  LV.{sdWeaponLevel}", 6, 27, 12f, Color.Lime);
            for (int h = 0; h < sdPlayerHp; h++)
            {
                Raylib.DrawRectangle(118 + h * 10, 30, 7, 7, Color.Red);
            }
            DrawPhoneText(HT("[Q]EXIT", "[Q]THOÁT"), PhoneTexW - 56, 28, 11f, Color.Yellow);

            if (sdGameOver)
            {
                Raylib.DrawRectangle(20, 148, PhoneTexW - 40, 122, new Color(8, 12, 20, 244));
                Raylib.DrawRectangleLines(20, 148, PhoneTexW - 40, 122, Color.Red);
                DrawPhoneText("GAME OVER", 68, 160, 18f, Color.Red);
                DrawPhoneText($"{HT("SCORE", "ĐIỂM")}: {sdScore:D4}", 74, 188, 14f, Color.White);
                DrawPhoneText(HT("[ENTER] Play Again", "[ENTER] Chơi lại"), 58, 216, 13f, Color.Yellow);
                DrawPhoneText(HT("[Q] Back to Phone", "[Q] Thoát ra điện thoại"), 46, 238, 13f, Color.SkyBlue);
            }
        }

        // === THANH THÔNG BÁO TIN NHẮN BÊN TRONG MÀN HÌNH ĐIỆN THOẠI ===
        if (ch2PhoneBannerTimer > 0f)
        {
            float slideIn = Math.Clamp((5.5f - ch2PhoneBannerTimer) / 0.25f, 0f, 1f);
            float slideOut = Math.Clamp(ch2PhoneBannerTimer / 0.35f, 0f, 1f);
            float alphaFactor = MathF.Min(slideIn, slideOut);
            int by = (int)(-48 + 74 * alphaFactor);

            Raylib.DrawRectangleRounded(new Rectangle(8, by, PhoneTexW - 16, 48), 0.2f, 6, new Color(20, 44, 34, 248));
            Raylib.DrawRectangleRoundedLinesEx(new Rectangle(8, by, PhoneTexW - 16, 48), 0.2f, 6, 1.3f, new Color(75, 235, 145, 255));

            string bTitle = HT(ch2PhoneBannerTitleEn, ch2PhoneBannerTitleVi);
            string bBody = HT(ch2PhoneBannerPreviewEn, ch2PhoneBannerPreviewVi);
            if (bBody.Length > 34) bBody = bBody[..33] + "...";

            DrawPhoneText(bTitle, 16, by + 5, 12f, new Color(110, 250, 165, 255));
            DrawPhoneText(bBody, 16, by + 23, 12f, Color.White);
        }

        Raylib.EndTextureMode();
    }
}