using System.Numerics;
using Raylib_cs;

partial class Props
{
    public static void DrawCh2NightEnvironment(float roadScroll, float time, bool cityArea)
    {
        // Mặt đường nhựa ướt tối màu
        Raylib.DrawPlane(new Vector3(0f, -0.35f, -5f), new Vector2(28f, 140f), new Color(11, 13, 17, 255));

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

        if (cityArea)
        {
            // Vỉa hè đô thị hai bên
            Raylib.DrawCube(new Vector3(-7.5f, -0.28f, -5f), 6.0f, 0.16f, 140f, new Color(22, 24, 28, 255));
            Raylib.DrawCube(new Vector3(7.5f, -0.28f, -5f), 6.0f, 0.16f, 140f, new Color(22, 24, 28, 255));

            // Dãy nhà phố, cửa tiệm đóng cửa đêm & cây xanh ven đường lướt qua cửa kính
            const float blockSpacing = 14.0f;
            float blockOffset = roadScroll % blockSpacing;
            int blockIdx = (int)(roadScroll / blockSpacing);

            for (float z = 52f - blockOffset; z > -64f; z -= blockSpacing)
            {
                blockIdx++;
                DrawRoadsideHouseAndTree(-8.4f, z, blockIdx, isLeftSide: false);
                DrawRoadsideHouseAndTree(8.4f, z + 4.5f, blockIdx + 7, isLeftSide: true);
            }
        }
        else
        {
            // Đoạn đường ven kênh & cầu vắng (tối om, hoang vắng)
            Raylib.DrawCube(new Vector3(-7.5f, -0.30f, -5f), 6.0f, 0.12f, 140f, new Color(13, 17, 15, 255));
            // Mặt nước kênh đen thẫm bên trái (+X)
            Raylib.DrawPlane(new Vector3(11.5f, -0.45f, -5f), new Vector2(12f, 140f), new Color(6, 11, 15, 255));

            const float railSpacing = 8.0f;
            float railOffset = roadScroll % railSpacing;
            int segIdx = (int)(roadScroll / railSpacing);

            for (float z = 50f - railOffset; z > -62f; z -= railSpacing)
            {
                segIdx++;
                // Lan can bê tông thấp sát mép kênh bên trái (+X = 5.0f)
                Raylib.DrawCube(new Vector3(5.0f, 0.12f, z), 0.22f, 0.72f, 7.6f, new Color(34, 38, 42, 255));
                Raylib.DrawCube(new Vector3(5.0f, 0.52f, z), 0.30f, 0.10f, 7.8f, new Color(46, 50, 56, 255));

                // Bụi rậm & cây dại bên lề phải (-X)
                if (segIdx % 2 == 0)
                {
                    DrawRoadsideTree(-6.2f, z, segIdx);
                }
            }
        }

        // Trụ đèn đường (phố sáng thì dày, đường ven kênh thì thưa và chập chờn)
        float poleSpacing = cityArea ? 18f : 38f;
        float poleOffset = roadScroll % poleSpacing;
        int poleIndex = (int)(roadScroll / poleSpacing);

        for (float z = 50f - poleOffset; z > -60f; z -= poleSpacing)
        {
            poleIndex++;
            Raylib.DrawCylinder(new Vector3(-4.8f, -0.30f, z), 0.09f, 0.12f, 5.4f, 8, new Color(26, 30, 34, 255));
            Raylib.DrawCube(new Vector3(-3.9f, 5.05f, z), 1.8f, 0.08f, 0.08f, new Color(26, 30, 34, 255));

            bool bulbLit = cityArea || (poleIndex % 3 != 0);
            if (bulbLit)
            {
                Raylib.DrawCube(new Vector3(-3.15f, 4.98f, z), 0.35f, 0.08f, 0.18f, new Color(255, 200, 110, 255));
                Raylib.DrawCylinder(new Vector3(-3.15f, -0.33f, z), 2.6f, 2.6f, 0.01f, 16, new Color(255, 190, 95, 22));
            }
        }

        // Hạt mưa rơi chéo bên ngoài cửa kính xe
        for (int i = 0; i < 95; i++)
        {
            float rx = ((i * 37) % 140 - 70) * 0.1f;
            if (MathF.Abs(rx) < 1.38f) rx += rx >= 0 ? 1.5f : -1.5f;

            float rz = 16f - ((i * 53 + roadScroll * 1.4f) % 48f);
            float ry = 4.2f - ((time * 9.5f + i * 0.37f) % 4.6f);

            Raylib.DrawLine3D(
                new Vector3(rx, ry, rz),
                new Vector3(rx - 0.06f, ry - 0.32f, rz - 0.25f),
                new Color(145, 165, 185, 95)
            );
        }
    }

    static void DrawRoadsideHouseAndTree(float x, float z, int seed, bool isLeftSide)
    {
        float h = 4.6f + (seed % 3) * 1.5f;
        float w = 4.4f;
        float d = 6.2f;
        Color wallCol = (seed % 2 == 0) ? new Color(24, 27, 34, 255) : new Color(30, 28, 32, 255);

        Raylib.DrawCube(new Vector3(x, h * 0.5f - 0.25f, z), w, h, d, wallCol);

        // Cửa cuốn đóng kín tầng trệt & bảng hiệu mờ ánh đèn
        float faceX = isLeftSide ? x - w * 0.5f - 0.03f : x + w * 0.5f + 0.03f;
        Raylib.DrawCube(new Vector3(faceX, 1.15f, z), 0.06f, 2.3f, 3.4f, new Color(18, 20, 24, 255));

        if (seed % 3 == 0)
        {
            // Cửa sổ tầng trên hắt ánh đèn ngủ vàng nhạt
            Raylib.DrawCube(new Vector3(faceX, 3.2f, z - 1.1f), 0.06f, 0.85f, 0.95f, new Color(235, 185, 95, 175));
            Raylib.DrawCube(new Vector3(faceX, 3.2f, z + 1.1f), 0.06f, 0.85f, 0.95f, new Color(40, 46, 56, 220));
        }

        // Cây xanh ven vỉa hè xen kẽ giữa các căn nhà
        float treeX = isLeftSide ? x - 3.1f : x + 3.1f;
        DrawRoadsideTree(treeX, z + 5.2f, seed);
    }

    static void DrawRoadsideTree(float x, float z, int seed)
    {
        float trunkH = 2.4f + (seed % 2) * 0.5f;
        Raylib.DrawCylinder(new Vector3(x, -0.25f, z), 0.14f, 0.20f, trunkH, 6, new Color(24, 20, 18, 255));
        Raylib.DrawSphere(new Vector3(x, trunkH + 0.35f, z), 1.35f, new Color(14, 26, 20, 255));
        Raylib.DrawSphere(new Vector3(x + 0.45f, trunkH + 0.05f, z - 0.35f), 1.05f, new Color(11, 22, 17, 255));
    }
}