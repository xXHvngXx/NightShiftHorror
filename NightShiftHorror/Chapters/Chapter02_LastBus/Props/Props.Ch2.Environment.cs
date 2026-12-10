using System.Numerics;
using Raylib_cs;

partial class Props
{
    public static void DrawCh2NightEnvironment(float roadScroll, float time, bool cityArea)
    {
        // Mặt đường nhựa ướt tối màu
        Raylib.DrawPlane(new Vector3(0f, -0.35f, -5f), new Vector2(28f, 140f), new Color(11, 13, 17, 255));

        // Lề đường & dải cỏ/bờ kênh tối hai bên
        Raylib.DrawCube(new Vector3(-7.5f, -0.30f, -5f), 6.0f, 0.12f, 140f, new Color(15, 18, 16, 255));
        Raylib.DrawCube(new Vector3(7.5f, -0.30f, -5f), 6.0f, 0.12f, 140f, new Color(15, 18, 16, 255));

        // Vạch kẻ đường đứt khúc trôi ngược về phía sau (-Z)
        const float dashSpacing = 6.0f;
        float dashOffset = roadScroll % dashSpacing;
        for (float z = 45f - dashOffset; z > -65f; z -= dashSpacing)
        {
            Raylib.DrawCube(new Vector3(-2.6f, -0.34f, z), 0.16f, 0.01f, 2.6f, new Color(150, 155, 160, 180));
            Raylib.DrawCube(new Vector3(2.6f, -0.34f, z), 0.16f, 0.01f, 2.6f, new Color(150, 155, 160, 180));
        }

        // Ánh đèn pha xe buýt chiếu loang mặt đường phía trước
        Raylib.DrawCube(new Vector3(-0.75f, -0.33f, 11.5f), 1.4f, 0.01f, 11f, new Color(220, 210, 165, 28));
        Raylib.DrawCube(new Vector3(0.75f, -0.33f, 11.5f), 1.4f, 0.01f, 11f, new Color(220, 210, 165, 28));

        // Trụ đèn đường (phố sáng thì dày, đường ven kênh thì thưa và tắt bớt)
        float poleSpacing = cityArea ? 18f : 38f;
        float poleOffset = roadScroll % poleSpacing;
        int poleIndex = (int)(roadScroll / poleSpacing);

        for (float z = 50f - poleOffset; z > -60f; z -= poleSpacing)
        {
            poleIndex++;
            // Cột đèn bên phải lề đường
            Raylib.DrawCylinder(new Vector3(4.8f, -0.30f, z), 0.09f, 0.12f, 5.4f, 8, new Color(26, 30, 34, 255));
            Raylib.DrawCube(new Vector3(3.9f, 5.05f, z), 1.8f, 0.08f, 0.08f, new Color(26, 30, 34, 255));

            bool bulbLit = cityArea || (poleIndex % 3 != 0);
            if (bulbLit)
            {
                Raylib.DrawCube(new Vector3(3.15f, 4.98f, z), 0.35f, 0.08f, 0.18f, new Color(255, 200, 110, 255));
                // Vầng sáng vàng hắt xuống mặt đường
                Raylib.DrawCylinder(new Vector3(3.15f, -0.33f, z), 2.6f, 2.6f, 0.01f, 16, new Color(255, 190, 95, 22));
            }
        }

        // Hạt mưa rơi chéo bên ngoài cửa kính xe
        for (int i = 0; i < 95; i++)
        {
            float rx = ((i * 37) % 140 - 70) * 0.1f;
            if (MathF.Abs(rx) < 1.38f) rx += rx >= 0 ? 1.5f : -1.5f; // Không rơi xuyên vào trong xe

            float rz = 16f - ((i * 53 + roadScroll * 1.4f) % 48f);
            float ry = 4.2f - ((time * 9.5f + i * 0.37f) % 4.6f);

            Raylib.DrawLine3D(
                new Vector3(rx, ry, rz),
                new Vector3(rx - 0.06f, ry - 0.32f, rz - 0.25f),
                new Color(145, 165, 185, 95)
            );
        }
    }
}