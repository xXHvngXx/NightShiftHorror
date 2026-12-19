using System.Numerics;
using Raylib_cs;

partial class Program
{
    static bool healthWarningActive = true;
    static float healthWarningTimer = 0f;
    static float healthWarningFadeAlpha = 0f;
    static bool healthWarningSkipping = false;

    const float HealthWarningFadeIn = 1.0f;
    const float HealthWarningHoldDuration = 6.5f;
    const float HealthWarningFadeOut = 1.1f;

    static void ResetHealthWarning()
    {
        healthWarningActive = true;
        healthWarningTimer = 0f;
        healthWarningFadeAlpha = 0f;
        healthWarningSkipping = false;
    }

    static bool UpdateAndDrawHealthWarning(float dt)
    {
        if (!healthWarningActive) return false;

        healthWarningTimer += dt;

        if (!healthWarningSkipping && healthWarningTimer >= 1.0f &&
            (Raylib.IsKeyPressed(KeyboardKey.Enter) ||
             Raylib.IsKeyPressed(KeyboardKey.Space) ||
             Raylib.IsKeyPressed(KeyboardKey.Escape) ||
             Raylib.IsMouseButtonPressed(MouseButton.Left)))
        {
            healthWarningSkipping = true;
            healthWarningTimer = MathF.Max(healthWarningTimer, HealthWarningFadeIn + HealthWarningHoldDuration);
        }

        float fadeOutStart = HealthWarningFadeIn + HealthWarningHoldDuration;
        float totalDuration = fadeOutStart + HealthWarningFadeOut;

        if (healthWarningTimer < HealthWarningFadeIn)
            healthWarningFadeAlpha = Math.Clamp(healthWarningTimer / HealthWarningFadeIn, 0f, 1f);
        else if (healthWarningTimer < fadeOutStart)
            healthWarningFadeAlpha = 1f;
        else if (healthWarningTimer < totalDuration)
            healthWarningFadeAlpha = Math.Clamp(1f - (healthWarningTimer - fadeOutStart) / HealthWarningFadeOut, 0f, 1f);
        else
        {
            healthWarningActive = false;
            return false;
        }

        // Luôn lấy kích thước cửa sổ thực tế hiện tại
        int sw = Raylib.GetScreenWidth();
        int sh = Raylib.GetScreenHeight();

        // Fallback an toàn nếu viFont chưa kịp load
        bool hasViFont = viFont.Texture.Id != 0 && viFont.BaseSize > 0;
        Font activeFont = hasViFont ? viFont : Raylib.GetFontDefault();
        float spacing = hasViFont ? 1.0f : 2.0f;

        Raylib.BeginDrawing();
        Raylib.ClearBackground(new Color(4, 5, 8, 255));

        int a = (int)(255 * healthWarningFadeAlpha);
        int aSoft = (int)(215 * healthWarningFadeAlpha);
        int aMuted = (int)(155 * healthWarningFadeAlpha);

        Color redTitle = new(235, 68, 68, a);
        Color whiteMain = new(242, 245, 250, a);
        Color grayBody = new(206, 212, 222, aSoft);
        Color amberWarn = new(248, 204, 120, aSoft);
        Color borderCol = new(190, 58, 58, (int)(175 * healthWarningFadeAlpha));

        float panelW = MathF.Min(900f, sw - 120f);
        float panelX = (sw - panelW) * 0.5f;
        float startY = MathF.Max(60f, sh * 0.13f);

        // Tiêu đề căn giữa
        string title = HT("HEALTH & CONTENT WARNING", "CẢNH BÁO SỨC KHỎE & NỘI DUNG");
        float titleSize = hasViFont ? 32f : 28f;
        float titleW = Raylib.MeasureTextEx(activeFont, title, titleSize, spacing).X;
        Raylib.DrawTextEx(activeFont, title, new Vector2((sw - titleW) * 0.5f, startY), titleSize, spacing, redTitle);

        float lineY = startY + 50f;
        Raylib.DrawLine((int)(panelX + 20), (int)lineY, (int)(panelX + panelW - 20), (int)lineY, borderCol);

        float curY = lineY + 34f;
        float headSize = hasViFont ? 21f : 19f;
        float bodySize = hasViFont ? 20f : 17f;
        float lineH = hasViFont ? 29f : 24f;

        // Đoạn 1
        string p1Title = HT("1. PHOTOSENSITIVE SEIZURE WARNING", "1. CẢNH BÁO ĐỘNG KINH NHẠY CẢM ÁNH SÁNG");
        string p1Body = HT(
            "A very small percentage of people may experience epileptic seizures or blackouts when exposed to certain flashing lights, flickering screens, or visual patterns present in this game. If you or anyone in your family has an epileptic condition, consult a physician before playing.",
            "Trò chơi này có chứa các hiệu ứng ánh sáng nhấp nháy, đèn chập chờn và biến đổi hình ảnh đột ngột có thể kích thích cơn co giật hoặc ngất xỉu ở những người nhạy cảm với ánh sáng. Nếu bạn hoặc người thân có tiền sử động kinh hoặc co giật, vui lòng tham khảo ý kiến bác sĩ trước khi chơi."
        );
        Raylib.DrawTextEx(activeFont, p1Title, new Vector2(panelX, curY), headSize, spacing, whiteMain);
        curY += 30f;
        curY = DrawWarningWrappedText(activeFont, p1Body, panelX, curY, panelW, bodySize, lineH, spacing, grayBody) + 26f;

        // Đoạn 2
        string p2Title = HT("2. MEDICAL & PSYCHOLOGICAL ADVISORY", "2. KHUYẾN CÁO Y TẾ & TÂM LÝ");
        string p2Body = HT(
            "This game contains intense psychological horror, sudden loud noises (jumpscares), dark claustrophobic environments, and distressing audio. It is not recommended for players with heart conditions, high blood pressure, severe anxiety, or those who are pregnant.",
            "Trò chơi mang yếu tố kinh dị tâm lý nặng, âm thanh lớn đột ngột (jumpscare), không gian tối ngột ngạt và hình ảnh gây ám ảnh. Không khuyến khích chơi đối với người có bệnh tim mạch, huyết áp cao, rối loạn lo âu, phụ nữ đang mang thai hoặc người dễ bị kích động mạnh."
        );
        Raylib.DrawTextEx(activeFont, p2Title, new Vector2(panelX, curY), headSize, spacing, whiteMain);
        curY += 30f;
        curY = DrawWarningWrappedText(activeFont, p2Body, panelX, curY, panelW, bodySize, lineH, spacing, grayBody) + 26f;

        // Đoạn 3
        string p3Body = HT(
            "IMMEDIATELY STOP PLAYING and consult a doctor if you experience dizziness, altered vision, eye or muscle twitching, loss of awareness, disorientation, chest pain, shortness of breath, or any involuntary movement while playing.",
            "HÃY LẬP TỨC NGỪNG CHƠI và gặp bác sĩ hoặc đến cơ sở y tế gần nhất nếu bạn có bất kỳ triệu chứng nào như: chóng mặt, hoa mắt, co giật cơ hoặc mí mắt, mất phương hướng, khó thở, tức ngực hoặc bất kỳ biểu hiện bất thường nào trong khi chơi."
        );
        DrawWarningWrappedText(activeFont, p3Body, panelX, curY, panelW, bodySize, lineH, spacing, amberWarn);

        // Khuyên đeo tai nghe & gợi ý bỏ qua (căn giữa chuẩn)
        string tip = HT(
            "Headphones and a dimly lit room are recommended for the best experience.",
            "Khuyến nghị sử dụng tai nghe và điều chỉnh độ sáng màn hình phù hợp để có trải nghiệm tốt nhất."
        );
        float tipSize = hasViFont ? 18f : 16f;
        float tipW = Raylib.MeasureTextEx(activeFont, tip, tipSize, spacing).X;
        Raylib.DrawTextEx(activeFont, tip, new Vector2((sw - tipW) * 0.5f, sh - 104f), tipSize, spacing, new Color(180, 188, 202, aMuted));

        if (healthWarningTimer >= 1.0f && healthWarningTimer < fadeOutStart)
        {
            float pulse = 0.55f + 0.45f * MathF.Sin(healthWarningTimer * 4.2f);
            string skipTxt = HT("Press [ENTER] / [SPACE] to continue", "Nhấn [ENTER] / [SPACE] để tiếp tục");
            float skipSize = hasViFont ? 18f : 16f;
            float skipW = Raylib.MeasureTextEx(activeFont, skipTxt, skipSize, spacing).X;
            Raylib.DrawTextEx(activeFont, skipTxt, new Vector2((sw - skipW) * 0.5f, sh - 58f), skipSize, spacing,
                new Color(230, 235, 244, (int)(210 * pulse * healthWarningFadeAlpha)));
        }

        // Thanh tiến trình mảnh sát mép dưới
        float progress = Math.Clamp(healthWarningTimer / fadeOutStart, 0f, 1f);
        Raylib.DrawRectangle(0, sh - 4, (int)(sw * progress), 4,
            new Color(210, 62, 62, (int)(190 * healthWarningFadeAlpha)));

        Raylib.EndDrawing();
        return true;
    }

    static float DrawWarningWrappedText(Font font, string text, float x, float y, float maxWidth, float fontSize, float lineHeight, float spacing, Color col)
    {
        string[] words = text.Split(' ');
        string line = "";
        float curY = y;

        foreach (string word in words)
        {
            string test = string.IsNullOrEmpty(line) ? word : $"{line} {word}";
            if (Raylib.MeasureTextEx(font, test, fontSize, spacing).X > maxWidth && !string.IsNullOrEmpty(line))
            {
                Raylib.DrawTextEx(font, line, new Vector2(x, curY), fontSize, spacing, col);
                curY += lineHeight;
                line = word;
            }
            else
            {
                line = test;
            }
        }

        if (!string.IsNullOrEmpty(line))
        {
            Raylib.DrawTextEx(font, line, new Vector2(x, curY), fontSize, spacing, col);
            curY += lineHeight;
        }
        return curY;
    }
}