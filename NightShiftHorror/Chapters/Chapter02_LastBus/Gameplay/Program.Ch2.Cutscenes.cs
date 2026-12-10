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
        Color titleCol = ch2Ending == Ch2Ending.SurvivedToDepot
            ? new Color((byte)255, (byte)238, (byte)64, alpha)
            : new Color((byte)255, (byte)52, (byte)110, alpha);

        float titleW = Raylib.MeasureTextEx(viFont, title, 36f, 1.2f).X;
        Raylib.DrawTextEx(viFont, title, new Vector2((ScreenWidth - titleW) * 0.5f, ScreenHeight * 0.30f), 36f, 1.2f, titleCol);

        DrawCh2WrappedText(body, ScreenWidth * 0.22f, ScreenHeight * 0.42f, ScreenWidth * 0.56f, 24f, new Color((byte)230, (byte)235, (byte)242, alpha));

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
}